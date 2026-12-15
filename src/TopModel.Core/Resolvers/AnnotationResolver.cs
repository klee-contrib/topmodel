using TopModel.Core.FileModel;
using TopModel.Core.Model;
using TopModel.Core.Utils;
using TopModel.Utils;

namespace TopModel.Core.Resolvers;

public class AnnotationResolver(
    IList<ModelFile> modelFiles,
    ModelConfig config,
    IDictionary<string, Annotation> referencedAnnotations
) : BaseResolver
{
    /// <summary>
    /// Résout les annotations.
    /// </summary>
    /// <returns>Annotations.</returns>
    public IEnumerable<ModelError> ResolveAnnotations()
    {
        foreach (var annotation in modelFiles.SelectMany(mf => mf.Annotations))
        {
            annotation.Variables.Clear();

            foreach (var varName in annotation.VariableReferences)
            {
                Variable? variable = null;

                if (
                    annotation.Target.Count == 0
                    || annotation.Target.Contains(Target.Property)
                    || annotation.Target.Contains(Target.AssociationProperty)
                    || annotation.Target.Contains(Target.CompositionProperty)
                    || annotation.Target.Contains(Target.RegularProperty)
                )
                {
                    varName.Value.TryGetPropertyVariable(config, annotation.TemplateParameters, out variable);
                }

                if (annotation.Target.Count == 0 || annotation.Target.Contains(Target.Class))
                {
                    varName.Value.TryGetClassVariable(config, annotation.TemplateParameters, out variable);
                }

                if (
                    annotation.Target.Count == 0
                    || annotation.Target.Contains(Target.Endpoint)
                    || annotation.Target.Contains(Target.ClientEndpoint)
                    || annotation.Target.Contains(Target.ServerEndpoint)
                )
                {
                    varName.Value.TryGetEndpointVariable(config, annotation.TemplateParameters, out variable);
                }

                if (variable != null)
                {
                    annotation.Variables.TryAdd(varName.Value, variable);
                }
                else
                {
                    yield return ModelError.Warning(ErrorType.TMD0011, [varName.Value], annotation, varName);
                }
            }

            foreach (var templateParam in annotation.TemplateParameters.GetDuplicates(p => p.Name))
            {
                yield return ModelError.Error(
                    ErrorType.TMD0001,
                    [templateParam.Name],
                    annotation,
                    templateParam.Declaration
                );
            }

            if (annotation.TemplateParameters.Any() && annotation.Global)
            {
                yield return ModelError.Error(ErrorType.TMD2005, [], annotation);
            }
        }

        foreach (
            var container in modelFiles
                .SelectMany<ModelFile, IAnnotationContainer>(mf =>
                    [.. mf.Domains, .. mf.Decorators, .. mf.Classes, .. mf.Endpoints, .. mf.OwnProperties]
                )
                .OrderBy(ac => ac is Domain or Decorator ? 0 : 1)
        )
        {
            var isError = false;

            var annotationsToResolve = container is AliasProperty alp ? alp.OwnAnnotations : container.Annotations;
            annotationsToResolve.Clear();
            foreach (
                var error in ResolveAnnotationReferences(
                    container,
                    container.AnnotationReferences,
                    annotationsToResolve
                )
            )
            {
                isError = true;
                yield return error;
            }

            container.ExcludedAnnotations.Clear();
            foreach (
                var error in ResolveAnnotationReferences(
                    container,
                    container.ExcludedAnnotationReferences,
                    container.ExcludedAnnotations
                )
            )
            {
                isError = true;
                yield return error;
            }

            var globalExclusions = container.ExcludedAnnotations.Select(a => a.Annotation).ToList();

            void AddDecoratorExclusions(Decorator decorator)
            {
                globalExclusions.AddRange(decorator.ExcludedAnnotations.Select(a => a.Annotation));
                foreach (var subD in decorator.Decorators)
                {
                    AddDecoratorExclusions(subD.Decorator);
                }
            }

            switch (container)
            {
                case IProperty { Domain.ExcludedAnnotations: var dea }:
                    globalExclusions.AddRange(dea.Select(a => a.Annotation));
                    break;
                case Class c:
                    foreach (var d in c.Decorators)
                    {
                        AddDecoratorExclusions(d.Decorator);
                    }
                    break;
                case Endpoint e:
                    foreach (var d in e.Decorators)
                    {
                        AddDecoratorExclusions(d.Decorator);
                    }
                    break;
            }

            foreach (var annotation in referencedAnnotations.Values.Where(a => a.Global))
            {
                if (
                    !globalExclusions.Contains(annotation)
                    && !annotationsToResolve.Any(a => a.Annotation == annotation)
                    && (
                        annotation.Target.Count == 0 && container is not Decorator and not Domain and not AliasProperty
                        || container is Class && annotation.Target.Contains(Target.Class)
                        || container is Endpoint
                            && (
                                annotation.Target.Contains(Target.Endpoint)
                                || annotation.Target.Contains(Target.ClientEndpoint)
                                || annotation.Target.Contains(Target.ServerEndpoint)
                            )
                        || container is AssociationProperty or ReverseAssociationDefinition
                            && (
                                annotation.Target.Contains(Target.Property)
                                || annotation.Target.Contains(Target.AssociationProperty)
                            )
                        || container is CompositionProperty
                            && (
                                annotation.Target.Contains(Target.Property)
                                || annotation.Target.Contains(Target.CompositionProperty)
                            )
                        || container is RegularProperty
                            && (
                                annotation.Target.Contains(Target.Property)
                                || annotation.Target.Contains(Target.RegularProperty)
                            )
                    )
                )
                {
                    annotationsToResolve.Add(new(annotation, new Dictionary<string, ParameterValue>()));
                }
            }

            if (container is IPropertyContainer pContainer)
            {
                pContainer.PropertyAnnotations.Clear();

                foreach (
                    var error in ResolveAnnotationReferences(
                        pContainer,
                        pContainer.PropertyAnnotationReferences,
                        pContainer.PropertyAnnotations,
                        isProperty: true
                    )
                )
                {
                    isError = true;
                    yield return error;
                }
            }

            if (isError)
            {
                continue;
            }
        }
    }

    private IEnumerable<ModelError> ResolveAnnotationReferences(
        IAnnotationContainer container,
        IEnumerable<AnnotationReference> annotationReferences,
        IList<AnnotationInstance> annotationsToResolve,
        bool isProperty = false
    )
    {
        var isError = false;

        foreach (var annotationRef in annotationReferences)
        {
            if (!referencedAnnotations.TryGetValue(annotationRef.Value, out var annotation))
            {
                isError = true;
                yield return ModelError.Error(ErrorType.TMD2001, [annotationRef.Value], container, annotationRef);
            }
            else
            {
                if (annotationsToResolve.Any(d => d.Annotation == annotation))
                {
                    isError = true;
                    yield return ModelError.Error(
                        ErrorType.TMD2002,
                        [annotationRef.Value, container.Name],
                        container,
                        annotationRef
                    );
                }
                else
                {
                    if (
                        annotation.Target.Any()
                        && (
                            container is Class or Decorator { Target: Target.Class }
                                && !annotation.Target.Contains(Target.Class)
                                && !isProperty
                            || container is Endpoint or Decorator { Target: Target.Endpoint }
                                && !annotation.Target.Contains(Target.Endpoint)
                                && !annotation.Target.Contains(Target.ClientEndpoint)
                                && !annotation.Target.Contains(Target.ServerEndpoint)
                                && !isProperty
                            || (container is Domain or IProperty or ReverseAssociationDefinition || isProperty)
                                && !annotation.Target.Contains(Target.Property)
                                && !annotation.Target.Contains(Target.AssociationProperty)
                                && !annotation.Target.Contains(Target.CompositionProperty)
                                && !annotation.Target.Contains(Target.RegularProperty)
                        )
                    )
                    {
                        isError = true;
                        yield return ModelError.Error(
                            ErrorType.TMD2004,
                            [annotationRef.Value, container.Name],
                            container,
                            annotationRef
                        );
                    }

                    foreach (var error in CheckParameters(container, annotationRef, annotation))
                    {
                        yield return error;
                    }

                    if (!isError)
                    {
                        annotationsToResolve.Add(
                            new(
                                annotation,
                                annotationRef.ParameterReferences.ToDictionary(
                                    pr => pr.Key.Value,
                                    pr => ParameterValue.FromLocation(pr.Value)
                                )
                            )
                        );
                    }
                }
            }
        }
    }
}
