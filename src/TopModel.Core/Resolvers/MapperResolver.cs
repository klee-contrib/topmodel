using TopModel.Core.FileModel;
using TopModel.Core.Model;
using TopModel.Core.Utils;
using TopModel.Utils;

namespace TopModel.Core.Resolvers;

internal class MapperResolver(
    IList<ModelFile> modelFiles,
    IDictionary<string, Class> referencedClasses,
    IEnumerable<Converter> converters
) : BaseResolver
{
    /// <summary>
    /// Résout les mappers.
    /// </summary>
    /// <returns>Erreurs.</returns>
    public IEnumerable<ModelError> ResolveMappers()
    {
        foreach (var classe in modelFiles.SelectMany(mf => mf.Classes))
        {
            foreach (var mappings in classe.FromMappers.SelectMany(m => m.ClassParams).Concat(classe.ToMappers))
            {
                if (!referencedClasses.TryGetValue(mappings.ClassReference.Value, out var mappedClass))
                {
                    yield return ModelError.Error(
                        ErrorType.TMD0002,
                        [mappings.ClassReference.Value],
                        classe,
                        mappings.ClassReference
                    );
                    continue;
                }

                mappings.Class = mappedClass;
            }
        }

        foreach (var classe in modelFiles.SelectMany(mf => mf.Classes))
        {
            foreach (
                var mappings in classe
                    .FromMappers.SelectMany(m => m.ClassParams)
                    .Concat(classe.ToMappers)
                    .Where(m => m.Class != null)
            )
            {
                mappings.Mappings.Clear();

                foreach (var mapping in mappings.MappingReferences)
                {
                    var currentProperty = classe.ExtendedProperties.FirstOrDefault(p => p.Name == mapping.Key.Value);
                    if (currentProperty == null)
                    {
                        yield return ModelError.Error(
                            ErrorType.TMD0004,
                            [mapping.Key.Value, classe.Name],
                            classe,
                            mapping.Key
                        );
                    }

                    if (mapping.Value.Value == "false")
                    {
                        continue;
                    }

                    var mappedProperty = mappings.Class.ExtendedProperties.FirstOrDefault(p =>
                        p.Name == mapping.Value.Value
                    );

                    if (mappedProperty == null)
                    {
                        yield return ModelError.Error(
                            ErrorType.TMD0004,
                            [mapping.Value.Value, mappings.Class.Name],
                            classe,
                            mapping.Value
                        );
                    }

                    if (currentProperty != null && mappedProperty != null)
                    {
                        mappings.Mappings.TryAdd(currentProperty, mappedProperty);

                        foreach (
                            var error in CheckValidMapping(
                                classe,
                                mappings.To ? currentProperty : mappedProperty,
                                mappings.To ? mappedProperty : currentProperty,
                                mapping.Value
                            )
                        )
                        {
                            yield return error;
                        }
                    }
                }
            }

            foreach (var mapping in classe.FromMappers.SelectMany(fm => fm.PropertyParams))
            {
                if (mapping.Property != null)
                {
                    if (mapping.TargetPropertyReference != null)
                    {
                        var currentProperty = classe.ExtendedProperties.FirstOrDefault(p =>
                            p.Name == mapping.TargetPropertyReference.Value
                        );
                        if (currentProperty == null)
                        {
                            yield return ModelError.Error(
                                ErrorType.TMD0004,
                                [mapping.TargetPropertyReference.Value, classe.Name],
                                classe,
                                mapping.TargetPropertyReference
                            );
                        }
                        else
                        {
                            mapping.TargetProperty = currentProperty;
                        }
                    }
                    else
                    {
                        var mappedProperty = classe.ExtendedProperties.FirstOrDefault(p =>
                            p.Name == mapping.Property.Name
                        );
                        if (mappedProperty == null)
                        {
                            yield return ModelError.Error(
                                ErrorType.TMD0004,
                                [mapping.Property.Name, classe.Name],
                                classe,
                                mapping.Property.Declaration
                            );
                        }
                        else
                        {
                            mapping.TargetProperty = mappedProperty;
                        }
                    }

                    if (mapping.TargetProperty != null)
                    {
                        foreach (
                            var error in CheckValidMapping(
                                classe,
                                mapping.Property,
                                mapping.TargetProperty,
                                mapping.Property.Declaration
                            )
                        )
                        {
                            yield return error;
                        }
                    }
                }
            }

            foreach (var mapper in classe.FromMappers)
            {
                foreach (var param in mapper.Params.GetDuplicates(p => p.Name))
                {
                    yield return ModelError.Error(ErrorType.TMD0001, [param.Name], classe, param.Declaration);
                }

                var mappedProperties = mapper.Params.SelectMany(p =>
                    p switch
                    {
                        ClassMappings pc => pc
                            .MappingReferences.Where(e => e.Value.Value != "false")
                            .Select(e => (e.Key.Value, Location: e.Key as Location)),
                        PropertyMapping pm => pm.TargetPropertyReference != null
                            ? [(pm.TargetPropertyReference.Value, pm.TargetPropertyReference)]
                            : [(pm.Property.Name, pm.Property.Declaration!)],
                    }
                );

                var hasDoublon = false;
                foreach (var mapping in mappedProperties.GetDuplicates(p => p.Value))
                {
                    hasDoublon = true;
                    yield return ModelError.Error(ErrorType.TMD8002, [mapping.Value], classe, mapping.Location);
                }

                if (!hasDoublon)
                {
                    var explicitMappings = mapper
                        .ClassParams.SelectMany(p => p.Mappings)
                        .Concat(
                            mapper.PropertyParams.Select(p => new KeyValuePair<IProperty, IProperty>(
                                p.TargetProperty,
                                p.Property
                            ))
                        )
                        .ToList();

                    foreach (var param in mapper.ClassParams.Where(p => p.Class != null))
                    {
                        var sourceProperties = param.Class.ExtendedProperties;
                        foreach (
                            var currentProperty in classe.ExtendedProperties.Where(property =>
                                (!property.Readonly || classe.Type != ClassType.Interface)
                                && !explicitMappings.Exists(m => m.Key == property)
                                && !param.MappingReferences.Any(m =>
                                    m.Key.Value == property.Name && m.Value.Value == "false"
                                )
                            )
                        )
                        {
                            var matchingProperties = sourceProperties.Where(p =>
                                IsSameAliasedProperty(currentProperty, p)
                            );
                            if (matchingProperties.Count() == 1)
                            {
                                var mappedProperty = matchingProperties.First();
                                if (CheckPossibleMapping(mappedProperty, currentProperty))
                                {
                                    param.Mappings.TryAdd(currentProperty, mappedProperty);
                                }
                            }
                        }
                    }

                    var explicitAndAliasMappings = mapper
                        .ClassParams.SelectMany(p => p.Mappings)
                        .Concat(
                            mapper.PropertyParams.Select(p => new KeyValuePair<IProperty, IProperty>(
                                p.TargetProperty,
                                p.Property
                            ))
                        )
                        .ToList();

                    foreach (var param in mapper.ClassParams.Where(p => p.Class != null))
                    {
                        foreach (
                            var currentProperty in classe.ExtendedProperties.Where(property =>
                                (!property.Readonly || classe.Type != ClassType.Interface)
                                && !explicitAndAliasMappings.Exists(m => m.Key == property)
                                && !param.MappingReferences.Any(m =>
                                    m.Key.Value == property.Name && m.Value.Value == "false"
                                )
                            )
                        )
                        {
                            foreach (var mappedProperty in param.Class.ExtendedProperties)
                            {
                                if (
                                    !param.Mappings.ContainsKey(currentProperty)
                                    && mappedProperty.Name == currentProperty.Name
                                    && CheckPossibleMapping(mappedProperty, currentProperty)
                                )
                                {
                                    param.Mappings.TryAdd(currentProperty, mappedProperty);
                                }
                            }
                        }
                    }

                    var finalMappings = mapper
                        .ClassParams.SelectMany(p => p.Mappings)
                        .Concat(
                            mapper.PropertyParams.Select(p => new KeyValuePair<IProperty, IProperty>(
                                p.TargetProperty,
                                p.Property
                            ))
                        )
                        .ToList();

                    if (finalMappings.TrueForAll(mapping => mapping.Key != null))
                    {
                        foreach (var mapping in finalMappings.GetDuplicates(p => p.Key))
                        {
                            yield return ModelError.Error(
                                ErrorType.TMD8003,
                                [
                                    mapping.Key.Name,
                                    string.Join(
                                        ", ",
                                        mapper.ClassParams.SelectMany(p =>
                                            p.Mappings.Where(m => m.Key == mapping.Key)
                                                .Select(m => $"'{p.Name}.{m.Value}'")
                                        )
                                    ),
                                ],
                                classe,
                                mapper.Declaration
                            );
                        }

                        foreach (
                            var param in mapper.Params.Where(
                                (p, i) => p.Required && mapper.Params.Where((q, j) => !q.Required && j < i).Any()
                            )
                        )
                        {
                            var previousRequired = mapper
                                .Params.Where((q, j) => !q.Required && j < mapper.Params.IndexOf(param))
                                .Select(p => p.Name);
                            yield return ModelError.Error(
                                ErrorType.TMD8012,
                                [param.Name, string.Join(", ", previousRequired)],
                                classe,
                                param.Declaration
                            );
                        }
                    }
                }
            }

            foreach (var mapper in classe.ToMappers.GetDuplicates(p => p.Name))
            {
                yield return ModelError.Error(ErrorType.TMD0001, [mapper.Name], classe, mapper.Declaration);
            }

            foreach (var mapper in classe.ToMappers.Where(m => m.Class != null))
            {
                var explicitMappings = mapper.Mappings.ToDictionary(p => p.Key, p => p.Value);
                var targetProperties = mapper.Class.ExtendedProperties;

                foreach (
                    var currentProperty in classe.ExtendedProperties.Where(property =>
                        !explicitMappings.ContainsKey(property)
                        && !mapper.MappingReferences.Any(m => m.Key.Value == property.Name && m.Value.Value == "false")
                    )
                )
                {
                    var matchingProperties = targetProperties.Where(p => IsSameAliasedProperty(currentProperty, p));
                    if (matchingProperties.Count() == 1)
                    {
                        var mappedProperty = matchingProperties.Single();
                        if (
                            (!mappedProperty.Readonly || mappedProperty.Class.Type != ClassType.Interface)
                            && CheckPossibleMapping(currentProperty, mappedProperty)
                        )
                        {
                            mapper.Mappings.TryAdd(currentProperty, mappedProperty);
                        }
                    }
                }

                var explicitAndAliasMappings = mapper.Mappings.ToDictionary(p => p.Key, p => p.Value);

                foreach (
                    var currentProperty in classe.ExtendedProperties.Where(property =>
                        !explicitAndAliasMappings.ContainsKey(property)
                        && !mapper.MappingReferences.Any(m => m.Key.Value == property.Name && m.Value.Value == "false")
                    )
                )
                {
                    foreach (var mappedProperty in mapper.Class.ExtendedProperties)
                    {
                        if (
                            (!mappedProperty.Readonly || mappedProperty.Class.Type != ClassType.Interface)
                            && mappedProperty.Name == currentProperty.Name
                            && CheckPossibleMapping(currentProperty, mappedProperty)
                        )
                        {
                            mapper.Mappings.TryAdd(currentProperty, mappedProperty);
                        }
                    }
                }

                foreach (var mapping in mapper.Mappings.GetDuplicates(p => p.Value))
                {
                    yield return ModelError.Error(
                        ErrorType.TMD8003,
                        [
                            $"{mapper.Class}.{mapping.Value?.Name}",
                            string.Join(
                                ", ",
                                mapper.Mappings.Where(p => p.Value == mapping.Value).Select(p => $"'{p.Key.Name}'")
                            ),
                        ],
                        classe,
                        mapper.Declaration
                    );
                }
            }
        }

        // Vérification qu'aucun mapper n'est vide
        foreach (var classe in modelFiles.SelectMany(mf => mf.Classes))
        {
            foreach (var mapper in classe.FromMappers)
            {
                if (!mapper.ClassParams.SelectMany(p => p.Mappings).Any() && !mapper.PropertyParams.Any())
                {
                    yield return ModelError.Error(ErrorType.TMD8009, [], classe, mapper.Declaration);
                }
            }

            foreach (var mapper in classe.ToMappers)
            {
                if (mapper.Mappings.Count == 0)
                {
                    yield return ModelError.Error(ErrorType.TMD8009, [], classe, mapper.Declaration);
                }
            }
        }
    }

    private static bool IsSameAliasedProperty(IProperty a, IProperty b)
    {
        static IProperty GetRootProperty(IProperty property)
        {
            return property switch
            {
                AliasProperty { Property: IProperty p } => p,
                InheritedProperty { Property: AliasProperty { Property: IProperty p } } => p,
                InheritedProperty { Property: IProperty p } => p,
                var p => p,
            };
        }

        return GetRootProperty(a) == GetRootProperty(b);
    }

    private bool CheckDomains(Domain? sourceDomain, Domain? targetDomain)
    {
        return sourceDomain == targetDomain
            || converters.Any(c => c.From.Any(cf => cf == sourceDomain) && c.To.Any(ct => ct == targetDomain));
    }

    private bool CheckPossibleMapping(IProperty sourceProperty, IProperty targetProperty)
    {
        // Pas de mapping sur un discriminateur.
        if (targetProperty == targetProperty.Class.DiscriminatorProperty)
        {
            return false;
        }

        // Mapping primitif => primitif
        if (
            sourceProperty.MappingType is PropertyMappingType
            && targetProperty.MappingType is PropertyMappingType
            && CheckDomains(sourceProperty.Domain?.Domain, targetProperty.Domain?.Domain)
        )
        {
            return true;
        }

        // Mapping classe => classe
        if (
            sourceProperty.MappingType is ClassMappingType st1
            && targetProperty.MappingType is ClassMappingType tt1
            && (st1.Class == tt1.Class || st1.Class.GetMapperTo(tt1.Class) != null)
            && (CheckDomains(st1.Domain, tt1.Domain) || st1.Domain?.Generic != true && tt1.Domain?.Generic != true)
        )
        {
            return true;
        }

        // Mapping collection classe => collection classe
        if (
            sourceProperty.MappingType is ClassCollectionMappingType st2
            && targetProperty.MappingType is ClassCollectionMappingType tt2
            && (st2.Class == tt2.Class || st2.Class.GetMapperTo(tt2.Class) != null)
            && (CheckDomains(st2.Domain, tt2.Domain) || st2.Domain?.Generic != true && tt2.Domain?.Generic != true)
        )
        {
            return true;
        }

        // Mapping classe => propriété
        if (
            targetProperty.MappingType is PropertyMappingType tt0cp
            && (
                sourceProperty.MappingType is ClassMappingType st1cp
                    && CheckDomains(st1cp.Property?.Domain?.Domain, tt0cp.Domain)
                || sourceProperty.MappingType is ClassCollectionMappingType st2cp
                    && tt0cp.ItemDomain != null
                    && CheckDomains(st2cp.Property?.Domain?.Domain, tt0cp.ItemDomain)
            )
        )
        {
            return true;
        }

        // Mapping propriété => classe enum readonly
        if (
            sourceProperty.MappingType is PropertyMappingType
            && targetProperty.MappingType is ClassMappingType tt1pc
            && tt1pc.Class.Enum == EnumMode.Class
            && tt1pc.Class.Readonly
            && tt1pc.Class.EnumKey != null
            && sourceProperty.UniqueValuedProperty == tt1pc.Class.EnumKey
            && CheckDomains(sourceProperty.Domain?.Domain, tt1pc.Class.EnumKey.Domain?.Domain)
        )
        {
            return true;
        }

        // Mapping collection propriété => collection classe enum readonly
        if (
            sourceProperty.MappingType is PropertyMappingType st1pc
            && st1pc.ItemDomain != null
            && targetProperty.MappingType is ClassCollectionMappingType tt2pc
            && tt2pc.Class.Enum == EnumMode.Class
            && tt2pc.Class.Readonly
            && tt2pc.Class.EnumKey != null
            && sourceProperty.UniqueValuedProperty == tt2pc.Class.EnumKey
            && CheckDomains(st1pc.ItemDomain, tt2pc.Class.EnumKey.Domain?.Domain)
        )
        {
            return true;
        }

        return false;
    }

    private IEnumerable<ModelError> CheckValidMapping(
        Class classe,
        IProperty sourceProperty,
        IProperty targetProperty,
        Location? propLocation
    )
    {
        if (targetProperty.Class.Type == ClassType.Interface && targetProperty.Readonly)
        {
            yield return ModelError.Error(ErrorType.TMD8008, [targetProperty.Name], classe, propLocation);
        }

        if (!CheckPossibleMapping(sourceProperty, targetProperty))
        {
            yield return ModelError.Error(
                ErrorType.TMD8001,
                [sourceProperty.Name, targetProperty.Name],
                classe,
                propLocation
            );
        }
    }
}
