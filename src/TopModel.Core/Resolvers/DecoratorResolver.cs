using TopModel.Core.FileModel;
using TopModel.Core.Model;
using TopModel.Core.Model.Implementation;
using TopModel.Core.Utils;
using TopModel.Utils;

namespace TopModel.Core.Resolvers;

internal class DecoratorResolver(
    IList<ModelFile> modelFiles,
    ModelConfig config,
    IDictionary<string, Decorator> referencedDecorators
) : BaseResolver
{
    /// <summary>
    /// Résout les décorateurs sur les classes, les endpoints et les autres décorateurs.
    /// </summary>
    /// <returns>Erreurs.</returns>
    public IEnumerable<ModelError> ResolveDecorators()
    {
        var propertyContainers = modelFiles.SelectMany(mf => mf.PropertyContainers);
        var sortedPropertyContainers = CoreUtils
            .Sort(propertyContainers, g =>
                g.DecoratorReferences.Concat(g.ExcludedDecoratorReferences)
                    .Select(c => propertyContainers.FirstOrDefault(d => d.Name == c.Value)!)
                    .Concat(g is Class or Endpoint ? propertyContainers.OfType<Decorator>().Where(d => d.Global) : [])
                    .Where(d => d != null)
                    .Distinct()
            )
            .Where(c => c != null);

        foreach (var container in sortedPropertyContainers)
        {
            if (container is Decorator decorator)
            {
                decorator.Variables.Clear();

                foreach (var varName in decorator.VariableReferences)
                {
                    Variable? variable = null;

                    if (decorator.Target.Count == 0 || decorator.Target.Any(t => t.IsClass))
                    {
                        varName.Value.TryGetClassVariable(config, decorator.TemplateParameters, out variable);
                    }

                    if (variable == null && (decorator.Target.Count == 0 || decorator.Target.Contains(Target.Endpoint)))
                    {
                        varName.Value.TryGetEndpointVariable(config, decorator.TemplateParameters, out variable);
                    }

                    if (variable != null)
                    {
                        decorator.Variables.TryAdd(varName.Value, variable);
                    }
                    else
                    {
                        yield return ModelError.Warning(ErrorType.TMD0011, [varName.Value], decorator, varName);
                    }
                }

                foreach (var templateParam in decorator.TemplateParameters.GetDuplicates(p => p.Name))
                {
                    yield return ModelError.Error(
                        ErrorType.TMD0001,
                        [templateParam.Name],
                        decorator,
                        templateParam.Declaration
                    );
                }

                if (decorator.TemplateParameters.Any() && decorator.Global)
                {
                    yield return ModelError.Error(ErrorType.TMD5004, [], decorator);
                }
            }

            var isError = false;
            container.ExcludedDecorators.Clear();

            foreach (
                var error in ResolveDecoratorReferences(
                    container,
                    container.ExcludedDecoratorReferences,
                    container.ExcludedDecorators
                )
            )
            {
                isError = true;
                yield return error;
            }

            var ownDecorators = new List<DecoratorInstance>();
            foreach (var error in ResolveDecoratorReferences(container, container.DecoratorReferences, ownDecorators))
            {
                isError = true;
                yield return error;
            }

            if (
                container is Decorator { Global: true }
                && (
                    container.ExcludedDecorators.Any()
                    || IPropertyContainer.GetAllDecorators(ownDecorators).Any(d => d.ExcludedDecorators.Any())
                )
            )
            {
                isError = true;
                yield return ModelError.Error(
                    ErrorType.TMD5005,
                    [],
                    container,
                    container.ExcludedDecoratorReferences.FirstOrDefault()
                );
            }

            if (isError)
            {
                continue;
            }

            var globalExclusions = container.ExcludedDecorators.Select(a => a.Decorator).ToList();

            void AddDecoratorExclusions(Decorator decorator)
            {
                globalExclusions.AddRange(decorator.ExcludedDecorators.Select(a => a.Decorator));
                foreach (var subD in decorator.Decorators)
                {
                    AddDecoratorExclusions(subD.Decorator);
                }
            }

            foreach (var d in ownDecorators)
            {
                AddDecoratorExclusions(d.Decorator);
            }

            container.Decorators.Clear();

            if (container is not Decorator)
            {
                foreach (
                    var d in CoreUtils
                        .Sort(referencedDecorators.Values.Where(a => a.Global), g =>
                            g.AllDecorators.Where(a => a != g && a.Global)
                        )
                        .Reverse()
                )
                {
                    if (
                        !globalExclusions.Contains(d)
                        && !container.AllDecorators.Contains(d)
                        && !IPropertyContainer.GetAllDecorators(ownDecorators, excludeSelf: true).Contains(d)
                        && (
                            d.Target.Count == 0
                            || container is Class classe && d.Target.Any(t => t.Matches(classe))
                            || container is Endpoint && d.Target.Contains(Target.Endpoint)
                        )
                        && !(
                            container is Class { Extends: not null }
                            && d.AllDecorators.Any(ad =>
                                ad.Implementations.Values.SelectMany(i => i).Any(i => i.Extends != null)
                            )
                        )
                    )
                    {
                        container.Decorators.Add(new(d, new Dictionary<string, ParameterValue>()));
                    }
                }
            }

            var nonExplicitDecorators = container
                .AllDecorators.Concat(IPropertyContainer.GetAllDecorators(ownDecorators, excludeSelf: true))
                .ToHashSet();

            foreach (var d in ownDecorators)
            {
                if (nonExplicitDecorators.Contains(d.Decorator))
                {
                    yield return ModelError.Error(
                        ErrorType.TMD5001,
                        [d.Decorator.Name, container.Name],
                        container,
                        container.DecoratorReferences.FirstOrDefault(dr => dr.Value == d.Decorator.Name)
                    );
                }
                else
                {
                    container.Decorators.Add(d);
                }
            }

            foreach (var duplicate in GetDecoratorsWithParametersConflict(container.Decorators))
            {
                yield return ModelError.Error(
                    ErrorType.TMD5006,
                    [duplicate.Name, container.Name],
                    container,
                    container.DecoratorReferences.FirstOrDefault(dr => dr.Value == duplicate.Name)
                );
            }

            var extendsByImplementation = new Dictionary<string, List<DecoratorImplementation>>();
            foreach (var d in container.AllDecorators.Distinct())
            {
                var hasConflict = false;
                foreach (var (language, implementations) in d.Implementations)
                {
                    if (!extendsByImplementation.TryGetValue(language, out var previous))
                    {
                        previous = [];
                        extendsByImplementation.Add(language, previous);
                    }

                    foreach (var impl in implementations.Where(i => i.Extends != null))
                    {
                        if (
                            CanOverlap(impl.When, [], container)
                            && (
                                container is Class { Extends: not null }
                                || previous.Exists(p => CanOverlap(p.When, impl.When, container))
                            )
                        )
                        {
                            hasConflict = true;
                        }

                        previous.Add(impl);
                    }
                }

                if (hasConflict)
                {
                    yield return ModelError.Error(
                        ErrorType.TMD5002,
                        [d.Name, container.Name],
                        container,
                        container.DecoratorReferences.FirstOrDefault(dr => dr.Value == d.Name)
                    );
                }
            }
        }
    }

    private static bool CanOverlap(
        IEnumerable<AnnotationConstraint> first,
        IEnumerable<AnnotationConstraint> second,
        IPropertyContainer container
    )
    {
        var conditions = first.Concat(second).ToHashSet();
        return !(
                conditions.Contains(AnnotationConstraint.Persisted)
                && conditions.Contains(AnnotationConstraint.NonPersisted)
            )
            && !(
                conditions.Contains(AnnotationConstraint.ClientEndpoint)
                && conditions.Contains(AnnotationConstraint.ServerEndpoint)
            )
            && !(
                conditions.Contains(AnnotationConstraint.Persisted)
                && conditions.Overlaps([AnnotationConstraint.ClientEndpoint, AnnotationConstraint.ServerEndpoint])
            )
            && !(
                container is Class
                && conditions.Overlaps([AnnotationConstraint.ClientEndpoint, AnnotationConstraint.ServerEndpoint])
            )
            && !(container is Endpoint && conditions.Contains(AnnotationConstraint.Persisted));
    }

    private static HashSet<Decorator> GetDecoratorsWithParametersConflict(IEnumerable<DecoratorInstance> roots)
    {
        var seen = new Dictionary<Decorator, Dictionary<string, ParameterValue>>();
        var conflicts = new HashSet<Decorator>();

        static bool EqualValues(ParameterValue left, ParameterValue right)
        {
            return left switch
            {
                string text => right is string other && !text.HasVariable && !other.HasVariable && text == other,
                IList<string> items => right is IList<string> others
                    && !items.Any(item => item.HasVariable)
                    && !others.Any(item => item.HasVariable)
                    && items.SequenceEqual(others),
            };
        }

        void Visit(DecoratorInstance instance)
        {
            var values = instance
                .Decorator.TemplateParameters.DistinctBy(p => p.Name.Value)
                .ToDictionary(
                    p => p.Name.Value,
                    p =>
                        instance.Parameters.TryGetValue(p.Name.Value, out var value)
                            ? value
                            : new ParameterValue(p.DefaultValue)
                );

            if (seen.TryGetValue(instance.Decorator, out var previous))
            {
                if (values.Any(p => !previous.TryGetValue(p.Key, out var value) || !EqualValues(p.Value, value)))
                {
                    conflicts.Add(instance.Decorator);
                }
            }
            else
            {
                seen.Add(instance.Decorator, values);
            }

            foreach (var child in instance.Decorator.Decorators)
            {
                Visit(child);
            }
        }

        foreach (var root in roots)
        {
            Visit(root);
        }

        return conflicts;
    }

    private IEnumerable<ModelError> ResolveDecoratorReferences(
        IPropertyContainer container,
        IEnumerable<DecoratorReference> decoratorReferences,
        IList<DecoratorInstance> decoratorsToResolve
    )
    {
        var isError = false;

        foreach (var decoratorRef in decoratorReferences)
        {
            if (!referencedDecorators.TryGetValue(decoratorRef.Value, out var targetDecorator))
            {
                isError = true;
                yield return ModelError.Error(ErrorType.TMD0005, [decoratorRef.Value], container, decoratorRef);
            }
            else
            {
                var duplicate = decoratorsToResolve.Select(d => d.Decorator).FirstOrDefault(d => d == targetDecorator);

                if (duplicate != null)
                {
                    isError = true;
                    yield return ModelError.Error(
                        ErrorType.TMD5001,
                        [duplicate.Name, container.Name],
                        container,
                        decoratorRef
                    );
                }
                else
                {
                    if (
                        targetDecorator.Target.Count > 0
                        && (
                            container is Class classe && !targetDecorator.Target.Any(t => t.Matches(classe))
                            || container is Endpoint && !targetDecorator.Target.Contains(Target.Endpoint)
                            || container is Decorator d && !targetDecorator.Target.Matches(d)
                        )
                    )
                    {
                        isError = true;
                        yield return ModelError.Error(
                            ErrorType.TMD5003,
                            [decoratorRef.Value, container.Name],
                            container,
                            decoratorRef
                        );
                    }

                    foreach (var error in CheckParameters(container, decoratorRef, targetDecorator))
                    {
                        yield return error;
                    }

                    if (!isError)
                    {
                        decoratorsToResolve.Add(
                            new(
                                targetDecorator,
                                decoratorRef.ParameterReferences.ToDictionary(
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
