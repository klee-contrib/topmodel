using TopModel.Core.FileModel;
using TopModel.Core.Model;
using TopModel.Core.Utils;
using TopModel.Utils;

namespace TopModel.Core.Resolvers;

internal class PropertyResolver(
    IList<ModelFile> modelFiles,
    IDictionary<string, Domain> domains,
    IDictionary<string, Class> referencedClasses,
    IDictionary<string, Endpoint> referencedEndpoints,
    IDictionary<string, Decorator> referencedDecorators
) : BaseResolver
{
    /// <summary>
    /// Résolutions des références sur les propriétés propres de chaque container, à l'exception de celles qui sont sur d'autres propriétés.
    /// </summary>
    /// <returns>Erreurs.</returns>
    public IEnumerable<ModelError> ResolveOwnProperties()
    {
        foreach (var prop in modelFiles.SelectMany(mf => mf.OwnProperties))
        {
            switch (prop)
            {
                case RegularProperty rp:
                    if (rp.DomainReference == null || !domains.TryGetValue(rp.DomainReference.Value, out var domain))
                    {
                        yield return ModelError.Error(
                            ErrorType.TMD0003,
                            [rp.DomainReference?.Value ?? string.Empty],
                            rp,
                            rp.DomainReference
                        );
                        break;
                    }

                    foreach (var error in CheckParameters(rp, rp.DomainReference, domain))
                    {
                        yield return error;
                    }

                    rp.Domain = new(
                        domain,
                        rp.DomainReference.ParameterReferences.ToDictionary(
                            pr => pr.Key.Value,
                            pr => ParameterValue.FromLocation(pr.Value)
                        )
                    );
                    break;

                case AssociationProperty ap:
                    if (!referencedClasses.TryGetValue(ap.Reference.Value, out var association))
                    {
                        yield return ModelError.Error(ErrorType.TMD0002, [ap.Reference.Value], ap, ap.Reference);
                        break;
                    }

                    ap.Association = association;

                    if (ap.WithReverse != null && ap.Class != null)
                    {
                        if (!modelFiles.SelectMany(mf => mf.Classes).Contains(association))
                        {
                            yield return ModelError.Error(ErrorType.TMD9008, [], ap, ap.Reference);
                            break;
                        }
                        ap.ReverseProperty = new ReverseAssociationProperty(ap.WithReverse.Declaration)
                        {
                            Class = association,
                            ReverseProperty = ap,
                        };
                    }

                    break;

                case CompositionProperty cp:
                    if (!referencedClasses.TryGetValue(cp.Reference.Value, out var composition))
                    {
                        yield return ModelError.Error(ErrorType.TMD0002, [cp.Reference.Value], cp, cp.Reference);
                        break;
                    }

                    if (composition.Enum == EnumMode.Enum)
                    {
                        yield return ModelError.Error(ErrorType.TMD9010, [cp.Reference.Value], cp, cp.Reference);
                        break;
                    }

                    cp.Composition = composition;

                    if (cp.DomainReference != null)
                    {
                        if (!domains.TryGetValue(cp.DomainReference.Value, out var cpDomain))
                        {
                            yield return ModelError.Error(
                                ErrorType.TMD0003,
                                [cp.DomainReference.Value],
                                cp,
                                cp.DomainReference
                            );
                            break;
                        }

                        foreach (var error in CheckParameters(cp, cp.DomainReference, cpDomain))
                        {
                            yield return error;
                        }

                        cp.Domain = new(
                            cpDomain,
                            cp.DomainReference.ParameterReferences.ToDictionary(
                                pr => pr.Key.Value,
                                pr => ParameterValue.FromLocation(pr.Value)
                            )
                        );
                    }

                    break;

                case AliasProperty alp:
                    if (alp.DomainReference != null)
                    {
                        if (!domains.TryGetValue(alp.DomainReference.Value, out var aliasDomain))
                        {
                            yield return ModelError.Error(
                                ErrorType.TMD0003,
                                [alp.DomainReference.Value],
                                alp,
                                alp.DomainReference
                            );
                            break;
                        }

                        foreach (var error in CheckParameters(alp, alp.DomainReference, aliasDomain))
                        {
                            yield return error;
                        }

                        alp.Domain = new(
                            aliasDomain,
                            alp.DomainReference.ParameterReferences.ToDictionary(
                                pr => pr.Key.Value,
                                pr => ParameterValue.FromLocation(pr.Value)
                            )
                        );
                    }

                    if (alp.CompositionReference != null)
                    {
                        if (!referencedClasses.TryGetValue(alp.CompositionReference.Value, out var aliasComposition))
                        {
                            yield return ModelError.Error(
                                ErrorType.TMD0002,
                                [alp.CompositionReference.Value],
                                alp,
                                alp.CompositionReference
                            );
                            break;
                        }

                        alp.Composition = aliasComposition;
                    }

                    break;
            }
        }
    }

    /// <summary>
    /// Construit la liste finale des propriétés des containers, pour prendre en compte les propriétés recopiées et les alias.
    /// </summary>
    /// <returns>Erreurs.</returns>
    public IEnumerable<ModelError> ResolveProperties()
    {
        var containers = modelFiles.SelectMany(mf => mf.PropertyContainers);
        var sortedContainers = CoreUtils.Sort(containers, container =>
            container
                .DecoratorReferences.Select(c => containers.FirstOrDefault(d => d.Name == c.Value)!)
                .Concat(container is Class or Endpoint ? containers.OfType<Decorator>().Where(d => d.Global) : [])
                .Concat(
                    (container as Class)?.ImplementReferences.Select(c =>
                        containers.FirstOrDefault(d => d.Name == c.Value)!
                    )
                        ?? []
                )
                .Concat(
                    container
                        .OwnProperties.Concat(container is Class cl ? cl.FromMapperOwnProperties : [])
                        .OfType<AliasProperty>()
                        .Select(a =>
                            containers.FirstOrDefault(c =>
                                c != container
                                && (
                                    c.Name == a.Reference?.ClassReference?.Value
                                    || c.Name == a.Reference?.EndpointReference?.Value
                                    || c.Name == a.Reference?.DecoratorReference?.Value
                                )
                            )!
                        )
                )
                .Where(c => c != null)
        );

        foreach (var container in sortedContainers)
        {
            var propertySourceOrder = GetPropertySourceOrder(container);

            if (container is Endpoint endpoint)
            {
                endpoint.Params.Clear();
                endpoint.Returns = endpoint.OwnReturns;

                foreach (var propertySource in propertySourceOrder)
                {
                    if (propertySource is PropertySource.Params or PropertySource.Properties)
                    {
                        endpoint.Params.AddRange(endpoint.OwnParams);
                    }
                    else if (propertySource == PropertySource.Decorators)
                    {
                        foreach (
                            var prop in endpoint
                                .Decorators.SelectMany(d => d.Decorator.Properties)
                                .DistinctBy(p => p.SourceProperty ?? p)
                        )
                        {
                            endpoint.Params.Add(prop.CloneForContainer(endpoint));
                        }
                    }
                }
            }
            else
            {
                container.Properties.Clear();

                var classe = container as Class;

                if (classe != null)
                {
                    if (
                        classe.Implements.SelectMany(i => i.Properties).Any()
                        && !propertySourceOrder.Contains(PropertySource.Implements)
                    )
                    {
                        yield return ModelError.Error(ErrorType.TMD3023, [classe.Name, "implements"], classe);
                    }

                    if (
                        classe.Decorators.SelectMany(i => i.Decorator.Properties).Any()
                        && !propertySourceOrder.Contains(PropertySource.Decorators)
                    )
                    {
                        yield return ModelError.Error(ErrorType.TMD3023, [classe.Name, "decorators"], classe);
                    }
                }

                foreach (var propertySource in propertySourceOrder)
                {
                    if (propertySource == PropertySource.Properties)
                    {
                        container.Properties.AddRange(container.OwnProperties);

                        if (classe != null)
                        {
                            foreach (
                                var ap in sortedContainers
                                    .OfType<Class>()
                                    .SelectMany(c => c.OwnProperties)
                                    .OfType<AssociationProperty>()
                                    .Where(ap => ap.ReverseProperty?.Class == container)
                            )
                            {
                                container.Properties.Add(ap.ReverseProperty!);
                            }
                        }
                    }

                    if (classe != null)
                    {
                        foreach (var fromMapper in classe.FromMappers)
                        {
                            fromMapper.Params.Clear();
                            fromMapper.Params.AddRange(fromMapper.OwnParams);
                        }

                        if (propertySource == PropertySource.Implements)
                        {
                            foreach (var prop in classe.Implements.SelectMany(d => d.ExtendedProperties))
                            {
                                if (
                                    !classe.ExtendedProperties.Any(p =>
                                        p.SourceProperty == (prop is InheritedProperty ip ? ip.Property : prop)
                                    )
                                )
                                {
                                    classe.Properties.Add(prop.CloneForContainer(classe));
                                }
                            }
                        }
                    }

                    if (propertySource == PropertySource.Decorators)
                    {
                        foreach (
                            var prop in container
                                .Decorators.SelectMany(d => d.Decorator.Properties)
                                .DistinctBy(p => p.SourceProperty ?? p)
                        )
                        {
                            container.Properties.Add(prop.CloneForContainer(container));
                        }
                    }
                }
            }

            foreach (var error in ResolveAliases(container))
            {
                yield return error;
            }
        }

        foreach (var modelFile in modelFiles)
        {
            modelFile.ResetPropertyList();
        }
    }

    /// <summary>
    /// Résout les références vers d'autres propriétés.
    /// </summary>
    /// <returns>Erreurs.</returns>
    public IEnumerable<ModelError> ResolvePropertyReferences()
    {
        foreach (
            var ap in modelFiles
                .SelectMany(mf => mf.Properties.OfType<AssociationProperty>())
                .Where(ap => ap.Association != null)
        )
        {
            if (ap.PropertyReference == null && !ap.Association.ExtendedProperties.Any(p => p.PrimaryKey))
            {
                yield return ModelError.Error(ErrorType.TMD9002, [ap.Reference.Value], ap, ap.Reference);
                continue;
            }

            if (
                ap.PropertyReference == null
                && ap.Association.Properties.Count(p => p.PrimaryKey) > 1
                && ap.PropertyReference == null
            )
            {
                yield return ModelError.Error(ErrorType.TMD9002, [ap.Reference.Value], ap, ap.Reference);
                continue;
            }

            if (
                (
                    ap.Class == null
                    || (ap.Class.Extends == null || !ap.Class.IsPersistent) && ap.Class.PrimaryKey.Count() != 1
                ) && ap.Multiple
            )
            {
                yield return ModelError.Error(ErrorType.TMD9006, [], ap, ap.Reference);

                if (ap.WithReverse != null)
                {
                    yield return ModelError.Error(ErrorType.TMD9007, [], ap, ap.Reference);
                }
            }

            if (ap.Multiple && ap.Property?.Domain != null && !ap.Property.Domain.AsDomains.ContainsKey(ap.As))
            {
                yield return ModelError.Error(
                    ErrorType.TMD9003,
                    [ap.Property.Domain.Name ?? string.Empty, ap.As],
                    ap,
                    ap.Reference
                );
            }

            if (
                ap.WithReverse != null
                && !ap.Multiple
                && !ap.Unique
                && !(ap.Class?.PrimaryKey.FirstOrDefault()?.Domain?.AsDomains.ContainsKey(ap.As) ?? false)
            )
            {
                yield return ModelError.Error(
                    ErrorType.TMD9004,
                    [ap.Class?.PrimaryKey.FirstOrDefault()?.Domain?.Name ?? string.Empty, ap.As],
                    ap,
                    ap.Reference
                );
            }

            if (ap.PropertyReference != null)
            {
                var referencedProperty = ap.Association.ExtendedProperties.FirstOrDefault(p =>
                    p.Name == ap.PropertyReference.Value
                );
                if (referencedProperty == null)
                {
                    yield return ModelError.Error(
                        ErrorType.TMD0004,
                        [ap.PropertyReference.Value, ap.Association.Name],
                        ap,
                        ap.PropertyReference
                    );
                }
                else
                {
                    ap.Property = referencedProperty;
                }
            }
        }

        foreach (var alp in modelFiles.SelectMany(mf => mf.Properties.OfType<AliasProperty>()))
        {
            if (alp.Composition != null && alp.Property is not CompositionProperty and not AssociationProperty)
            {
                yield return ModelError.Error(ErrorType.TMD9009, [], alp, alp.CompositionReference);
            }

            if (alp.AssociationMultiple && alp.Class?.IsPersistent == true)
            {
                yield return ModelError.Error(
                    ErrorType.TMD9012,
                    [alp.OriginalProperty?.Name ?? string.Empty, alp.OriginalProperty?.Class.Name ?? string.Empty],
                    alp,
                    alp.PropertyReference ?? alp.Reference?.ContainerReference
                );
            }
        }

        foreach (
            var cp in modelFiles.SelectMany(mf =>
                mf.Properties.Where(p =>
                    p.Composition == null
                    && p.Domain != null
                    && !(p.DomainChain.LastOrDefault().Domain?.NonGeneric ?? false)
                )
            )
        )
        {
            yield return ModelError.Error(
                ErrorType.TMD9011,
                [cp.DomainChain.LastOrDefault().Domain?.Name ?? string.Empty, cp.Name],
                cp,
                cp.DomainReference
            );
        }
    }

    private static IList<PropertySource> GetPropertySourceOrder(IPropertyContainer container)
    {
        var sourceOrders = container
            .AllDecorators.OfType<IPropertyContainer>()
            .Concat(container is Class c ? c.Implements : [])
            .Where(source => source.PropertySourceOrder != null)
            .Select(source => source.PropertySourceOrder!)
            .ToList();

        return container.PropertySourceOrder
            ?? (
                sourceOrders.Count > 0 && sourceOrders.TrueForAll(order => order.SequenceEqual(sourceOrders[0]))
                    ? sourceOrders[0]
                : container is Endpoint ? [PropertySource.Params, PropertySource.Decorators]
                : [PropertySource.Properties, PropertySource.Implements, PropertySource.Decorators]
            );
    }

    private IEnumerable<ModelError> ResolveAliases(IPropertyContainer container)
    {
        foreach (
            var alp in container
                .OwnProperties.Concat(container is Class cl ? cl.FromMapperOwnProperties : [])
                .OfType<AliasProperty>()
        )
        {
            IPropertyContainer propertyContainer;

            if (alp.Reference?.ClassReference != null)
            {
                if (!referencedClasses.TryGetValue(alp.Reference.ClassReference.Value, out var aliasedClass))
                {
                    yield return ModelError.Error(
                        ErrorType.TMD0002,
                        [alp.Reference.ClassReference.Value],
                        alp,
                        alp.Reference.ClassReference
                    );
                    continue;
                }

                propertyContainer = aliasedClass;
            }
            else if (alp.Reference?.EndpointReference != null)
            {
                if (!referencedEndpoints.TryGetValue(alp.Reference.EndpointReference.Value, out var aliasedEndpoint))
                {
                    yield return ModelError.Error(
                        ErrorType.TMD0006,
                        [alp.Reference.EndpointReference.Value],
                        alp,
                        alp.Reference.EndpointReference
                    );
                    continue;
                }

                propertyContainer = aliasedEndpoint;
            }
            else if (alp.Reference?.DecoratorReference != null)
            {
                if (!referencedDecorators.TryGetValue(alp.Reference.DecoratorReference.Value, out var aliasedDecorator))
                {
                    yield return ModelError.Error(
                        ErrorType.TMD0005,
                        [alp.Reference.DecoratorReference.Value],
                        alp,
                        alp.Reference.DecoratorReference
                    );
                    continue;
                }

                propertyContainer = aliasedDecorator;
            }
            else
            {
                // Impossible
                continue;
            }

            var shouldBreak = false;
            foreach (var propReference in alp.Reference.IncludeReferences.Concat(alp.Reference.ExcludeReferences))
            {
                var aliasedProperty = propertyContainer.Properties.FirstOrDefault(p => p.Name == propReference.Value);
                if (aliasedProperty == null)
                {
                    yield return ModelError.Error(
                        ErrorType.TMD0004,
                        [propReference.Value, propertyContainer.Name],
                        alp,
                        propReference
                    );
                    shouldBreak = true;
                }
            }

            foreach (var include in alp.Reference.IncludeReferences.GetDuplicates(p => p.Value))
            {
                yield return ModelError.Error(ErrorType.TMD9001, [include.Value], alp, include);
                shouldBreak = true;
            }

            foreach (var exclude in alp.Reference.ExcludeReferences.GetDuplicates(p => p.Value))
            {
                yield return ModelError.Error(ErrorType.TMD9001, [exclude.Value], alp, exclude);
                shouldBreak = true;
            }

            if (shouldBreak)
            {
                continue;
            }

            var propertiesToAlias = (
                alp.Reference.IncludeReferences.Count > 0
                    ? alp.Reference.IncludeReferences.Select(p =>
                        propertyContainer.Properties.First(prop => prop.Name == p.Value)
                    )
                    : propertyContainer.Properties.Where(prop =>
                        !alp.Reference.ExcludeReferences.Select(p => p.Value).Contains(prop.Name)
                    )
            ).Reverse();

            foreach (var property in propertiesToAlias)
            {
                var prop = alp.Clone(
                    property,
                    alp.Reference.IncludeReferences.FirstOrDefault(ir => ir.Value == property.Name)
                );

                if (prop.As != null && prop.Domain == null)
                {
                    yield return ModelError.Error(
                        ErrorType.TMD9005,
                        [
                            (prop.DomainOverride ?? prop.OriginalProperty?.Domain)?.Domain.Name ?? string.Empty,
                            prop.As,
                            prop.OriginalProperty?.Name ?? string.Empty,
                            prop.OriginalProperty?.Class.Name ?? string.Empty,
                        ],
                        alp,
                        prop.PropertyReference ?? prop.Reference?.ContainerReference
                    );
                }

                if (alp.Class != null)
                {
                    var index = alp.Class.Properties.IndexOf(alp);
                    if (index >= 0)
                    {
                        alp.Class.Properties.Insert(index + 1, prop);
                    }
                }
                else if (alp.Endpoint?.Params.Contains(alp) ?? false)
                {
                    var index = alp.Endpoint.Params.IndexOf(alp);
                    if (index >= 0)
                    {
                        alp.Endpoint.Params.Insert(index + 1, prop);
                    }
                }
                else if (alp.Endpoint?.Returns == alp)
                {
                    alp.Endpoint.Returns = prop;
                }
                else if (alp.Decorator != null)
                {
                    var index = alp.Decorator.Properties.IndexOf(alp);
                    if (index >= 0)
                    {
                        alp.Decorator.Properties.Insert(index + 1, prop);
                    }
                }
                else if (alp.PropertyMapping != null)
                {
                    var index = alp
                        .PropertyMapping.FromMapper.Params.ToList()
                        .FindIndex(param => param is PropertyMapping mp && mp.Property == alp);
                    if (index >= 0)
                    {
                        var mapping = new PropertyMapping
                        {
                            FromMapper = alp.PropertyMapping.FromMapper,
                            Property = prop,
                            TargetProperty = alp.PropertyMapping.TargetProperty,
                            TargetPropertyReference = alp.PropertyMapping.TargetPropertyReference,
                        };
                        prop.PropertyMapping = mapping;
                        alp.PropertyMapping.FromMapper.Params.Insert(index + 1, mapping);
                    }
                }
            }

            if (alp.Class != null)
            {
                alp.Class.Properties.Remove(alp);
            }
            else if (alp.Endpoint?.Params.Contains(alp) ?? false)
            {
                alp.Endpoint.Params.Remove(alp);
            }
            else if (alp.PropertyMapping != null)
            {
                foreach (
                    var param in alp
                        .PropertyMapping.FromMapper.Params.Where(param =>
                            param is PropertyMapping mp && mp.Property == alp
                        )
                        .ToList()
                )
                {
                    alp.PropertyMapping.FromMapper.Params.Remove(param);
                }
            }
            else
            {
                alp.Decorator?.Properties.Remove(alp);
            }
        }
    }
}
