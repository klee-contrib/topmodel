using System.Diagnostics.CodeAnalysis;
using System.Text;
using TopModel.Core;
using TopModel.Core.FileModel;
using TopModel.Core.Model;
using TopModel.Core.Model.Implementation;
using TopModel.Core.Utils;
using TopModel.Utils;
using YamlDotNet.Serialization;

namespace TopModel.Generator.Core;

public abstract class GeneratorConfigBase : WatcherConfigBase
{
    /// <summary>
    /// Racine du répertoire de génération.
    /// </summary>
    public virtual required string OutputDirectory { get; set; }

    /// <summary>
    /// Désactive la génération des valeurs par défaut des propriétés dans les classes et endpoints générés avec cette configuration.
    /// </summary>
    public virtual bool IgnoreDefaultValues { get; set; }

    /// <summary>
    /// Si les libellés des listes de références doivent être traduits dans cette configuration.
    /// </summary>
    public virtual bool? TranslateReferences { get; set; }

    /// <summary>
    /// Si les libellés des propriétés doivent être traduits dans cette configuration.
    /// </summary>
    public virtual bool? TranslateProperties { get; set; }

    /// <summary>
    /// Générateurs à désactiver pour cette configuration.
    /// </summary>
    public virtual IList<string>? Disable { get; set; }

    /// <summary>
    /// Utilise des noms de tables et de colonnes en minuscules.
    /// </summary>
    [YamlMember(Alias = "useLowerCaseSqlNames")]
    public virtual string? UseLowerCaseSqlNamesParam { get; set; }

    /// <summary>
    /// Si le langage cible de la configuration supporte les enums.
    /// </summary>
    public virtual bool HasEnumSupport => true;

    /// <summary>
    /// Mode de génération des valeurs de propriétés avec clé d'unicité.
    /// </summary>
    public virtual UniqueValueGenerationMode UniqueValueGeneration { get; set; } =
        UniqueValueGenerationMode.EnumOrConst;

    /// <summary>
    /// Mode de génération de l'API (<c>Client</c> ou <c>Server</c>).
    /// </summary>
    public virtual string? ApiGeneration { get; set; }

    /// <summary>
    /// Indique la limite de longueur d'un identifiant.
    /// </summary>
    public virtual int SqlIdentifierLengthLimit => 128;

    public override string[] PropertiesWithTagVariableSupport =>
        [.. base.PropertiesWithTagVariableSupport, nameof(UseLowerCaseSqlNamesParam)];

    /// <summary>
    /// Language de la config globale, pour choisir la langue des libellés techniques dans le code généré.
    /// </summary>
    public virtual string? ConfigLanguage { get; set; }

    /// <summary>
    /// Utilise le nom de l'enum ou de la constante pour référencer une valeur.
    /// </summary>
    protected virtual bool UseValueNameForValues => true;

    protected virtual string NullValue => ClassValue.Null;

    /// <summary>
    /// Formatte une valeur de propriété.
    /// </summary>
    /// <param name="property">Propriété.</param>
    /// <param name="value">Valeur.</param>
    /// <param name="tag">Tag.</param>
    /// <returns>La valeur de la propriété.</returns>
    public string FormatValue(IProperty property, string value, string tag)
    {
        var template = GetImplementation(property.Domain, tag)?.GetValueTemplate(value);
        if (template != null)
        {
            return template.Value.Replace("{value}", value).ParseTemplate(property, this, tag);
        }

        if (ShouldQuoteValue(property, tag))
        {
            return QuoteValue(value);
        }

        return value;
    }

    public virtual IEnumerable<ClassValue> GetAllValues(Class classe)
    {
        foreach (var value in classe.Values)
        {
            yield return value;
        }

        if (classe.InheritanceStrategy != InheritanceStrategy.DistinctTables)
        {
            foreach (var child in AvailableClasses.Where(c => c.Extends == classe))
            {
                foreach (var value in GetAllValues(child))
                {
                    yield return value;
                }
            }
        }
    }

    public virtual IEnumerable<(string Annotation, IEnumerable<string> Imports)> GetAnnotations(
        IAnnotationContainer container,
        string tag
    )
    {
        IList<AnnotationInstance> annotations = [.. container.Annotations];

        if (container is IProperty prop)
        {
            foreach (var parentAnnotation in prop.Parent.PropertyAnnotations)
            {
                if (!annotations.Any(a => a.Annotation == parentAnnotation.Annotation))
                {
                    annotations.Add(parentAnnotation);
                }
            }

            foreach (var containerAnnotation in prop.SourceContainer?.PropertyAnnotations ?? [])
            {
                if (!annotations.Any(a => a.Annotation == containerAnnotation.Annotation))
                {
                    annotations.Add(containerAnnotation);
                }
            }
        }

        foreach (var excludedAnnotation in container.ExcludedAnnotations)
        {
            var annotationsToRemove = annotations.Where(a => a.Annotation == excludedAnnotation.Annotation).ToList();
            foreach (var annotation in annotationsToRemove)
            {
                annotations.Remove(annotation);
            }
        }

        foreach (
            var (implementation, annotation, parameters) in annotations.SelectMany(a =>
                GetImplementation(a.Annotation, tag)
                    .Select(i => (Implementation: i, a.Annotation, a.Parameters))
                    .Where(a => FilterAnnotations(a.Implementation, a.Annotation, container, tag))
            )
        )
        {
            if (container is IProperty p)
            {
                yield return (
                    Annotation: implementation.Text.Value.ParseTemplate(
                        p,
                        annotation.TemplateParameters,
                        parameters,
                        this,
                        tag
                    ),
                    Imports: implementation.Imports.Select(i =>
                        i.Value.ParseTemplate(p, annotation.TemplateParameters, parameters, this, tag)
                    )
                );
            }
            else if (container is IPropertyContainer c)
            {
                yield return (
                    Annotation: implementation.Text.Value.ParseTemplate(
                        c,
                        annotation.TemplateParameters,
                        parameters,
                        this,
                        tag
                    ),
                    Imports: implementation.Imports.Select(i =>
                        i.Value.ParseTemplate(c, annotation.TemplateParameters, parameters, this, tag)
                    )
                );
            }
        }

        if (container is IPropertyContainer pc)
        {
            var excludedAnnotations = container.ExcludedAnnotations.Select(e => e.Annotation).ToHashSet();

            void AddDecoratorExclusions(Decorator decorator)
            {
                excludedAnnotations.UnionWith(decorator.ExcludedAnnotations.Select(a => a.Annotation));
                foreach (var subD in decorator.Decorators)
                {
                    AddDecoratorExclusions(subD.Decorator);
                }
            }

            foreach (var decorator in pc.Decorators)
            {
                AddDecoratorExclusions(decorator.Decorator);
            }

            var visited = new HashSet<Decorator>();
            foreach (
                var annotation in pc
                    .Decorators.SelectMany(d =>
                        GetDecoratorAnnotations(pc, d.Decorator, d.Parameters, excludedAnnotations, tag, visited)
                    )
                    .Distinct()
            )
            {
                yield return annotation;
            }
        }

        if (container is IProperty { Domain: not null } property)
        {
            foreach (
                var (implementation, annotation, parameters) in property.Domain.Annotations.SelectMany(a =>
                    GetImplementation(a.Annotation, tag)
                        .Select(i => (Implementation: i, a.Annotation, a.Parameters))
                        .Where(a => FilterAnnotations(a.Implementation, a.Annotation, property, tag))
                )
            )
            {
                if (
                    !annotations.Any(a => a.Annotation == annotation)
                    && !container.ExcludedAnnotations.Any(e => e.Annotation == annotation)
                )
                {
                    var resolvedParameters = parameters.ToDictionary(
                        p => p.Key,
                        p => p.Value.ParseTemplate(property, this, tag)
                    );
                    yield return (
                        Annotation: implementation.Text.Value.ParseTemplate(
                            property,
                            annotation.TemplateParameters,
                            resolvedParameters,
                            this,
                            tag
                        ),
                        Imports: implementation.Imports.Select(i =>
                            i.Value.ParseTemplate(
                                property,
                                annotation.TemplateParameters,
                                resolvedParameters,
                                this,
                                tag
                            )
                        )
                    );
                }
            }
        }
    }

    /// <summary>
    /// Récupère le mode de génération des endpoints pour un tag donné.
    /// </summary>
    /// <param name="tag">Le tag.</param>
    /// <returns>Le mode de génération.</returns>
    public ApiGenerationMode GetApiGenerationMode(string tag)
    {
        if (ApiGeneration == null)
        {
            return ApiGenerationMode.None;
        }

        return ResolveVariables(ApiGeneration, tag) switch
        {
            nameof(ApiGenerationMode.Client) => ApiGenerationMode.Client,
            nameof(ApiGenerationMode.Server) => ApiGenerationMode.Server,
            _ => ApiGenerationMode.None,
        };
    }

    public virtual string GetBestClassTag(Class classe, string tag)
    {
        return classe.Tags.Contains(tag)
            ? tag
            : classe.Tags.Intersect(Tags).FirstOrDefault()
                ?? classe.Tags.Intersect(ReferencedTagConfigs.Keys).FirstOrDefault()
                ?? tag;
    }

    public virtual string? GetClassExtends(Class classe, string tag)
    {
        var visited = new HashSet<Decorator>();
        return GetTypeName(classe.Extends)
            ?? classe
                .Decorators.SelectMany(d =>
                    GetDecoratorImplementationValues(i => i.Extends, classe, d.Decorator, d.Parameters, tag, visited)
                )
                .SingleOrDefault(e => e != null);
    }

    public virtual IEnumerable<string> GetClassImplements(Class classe, string tag)
    {
        var visited = new HashSet<Decorator>();
        foreach (
            var name in classe
                .Implements.Select(i => GetTypeName(i))
                .Concat(
                    classe.Decorators.SelectMany(d =>
                        GetDecoratorImplementationValues(
                            i => i.Implements,
                            classe,
                            d.Decorator,
                            d.Parameters,
                            tag,
                            visited
                        )
                    )
                )
                .Distinct()
        )
        {
            yield return name;
        }
    }

    public virtual string GetConvertedValue(
        string value,
        DomainInstance? fromDomain,
        DomainInstance? toDomain,
        string tag
    )
    {
        var converter = fromDomain?.GetConverter(toDomain);
        if (converter != null && fromDomain != null && toDomain != null)
        {
            var text = GetImplementation(converter, tag)?.Text;
            if (text != null)
            {
                value = GetImplementation(converter, tag)!
                    .Text.Replace("{value}", value)
                    .ParseTemplate(fromDomain.Domain, toDomain.Domain, this, tag);
            }
        }

        return value;
    }

    public virtual IEnumerable<string> GetConverterImports(
        DomainInstance? fromDomain,
        DomainInstance? toDomain,
        string tag
    )
    {
        if (fromDomain != null && toDomain != null && fromDomain != toDomain)
        {
            var converter = fromDomain.GetConverter(toDomain);
            if (converter != null)
            {
                var imports = GetImplementation(converter, tag)?.Imports;
                if (imports != null)
                {
                    foreach (var import in imports)
                    {
                        yield return import;
                    }
                }
            }
        }
    }

    public virtual IEnumerable<string> GetDecoratorImports(Class classe, string tag)
    {
        var visited = new HashSet<Decorator>();
        foreach (
            var import in classe
                .Decorators.SelectMany(d =>
                    GetDecoratorImplementationValues(i => i.Imports, classe, d.Decorator, d.Parameters, tag, visited)
                )
                .Distinct()
        )
        {
            yield return import;
        }
    }

    public virtual IEnumerable<string> GetDecoratorImports(Endpoint endpoint, string tag)
    {
        var visited = new HashSet<Decorator>();
        foreach (
            var import in endpoint
                .Decorators.SelectMany(d =>
                    GetDecoratorImplementationValues(i => i.Imports, endpoint, d.Decorator, d.Parameters, tag, visited)
                )
                .Distinct()
        )
        {
            yield return import;
        }
    }

    public virtual IEnumerable<string> GetDomainImports(IProperty property, string tag)
    {
        foreach (var (domain, generic) in property.DomainChain)
        {
            foreach (
                var import in GetImplementation(domain, tag)!
                    .Imports.Select(u => u.Value.ParseTemplate(property, this, tag))
            )
            {
                yield return import;
            }

            if (!generic)
            {
                break;
            }
        }
    }

    /// <summary>
    /// Récupère le nom du type d'enum associé à la propriété demandée.
    /// </summary>
    /// <param name="prop">La propriété.</param>
    /// <param name="internalReference">S'il s'agit d'une référence à la propriété depuis sa classe.</param>
    /// <returns>Le nom du type.</returns>
    public virtual string GetEnumType(IProperty prop, bool internalReference = false)
    {
        if (prop.UniqueValuedProperty == null)
        {
            return string.Empty;
        }

        var className = prop.UniqueValuedProperty?.Class?.NamePascal ?? string.Empty;
        var propName = prop.UniqueValuedProperty?.NamePascal ?? string.Empty;

        if (prop.UniqueValuedProperty?.Class?.Enum == EnumMode.Enum)
        {
            return className;
        }

        return GetEnumInEnumClassType(className, propName, internalReference);
    }

    public string GetMessage<T>(T message, params object[] args)
        where T : struct, Enum
    {
        return message.GetLocalizedMessage(ConfigLanguage, args);
    }

    public virtual string GetReadonlyEnumClassInstanceName(Class classe, string refName, bool internalReference = false)
    {
        var sb = new StringBuilder();

        if (!internalReference)
        {
            sb.Append($"{classe.NamePascal}.");
        }

        sb.Append(refName.ToPascalCase(strictIfUppercase: true));
        return sb.ToString();
    }

    /// <summary>
    /// Récupère le module racine pour un namespace.
    /// </summary>
    /// <param name="ns">Namespace.</param>
    /// <returns>Module racine.</returns>
    public virtual string GetRootModule(Namespace ns)
    {
        return ResolveVariables(RootModule, module: ns.Module);
    }

    /// <summary>
    /// Récupère le nom de la séquence associée à une propriété, si elle existe.
    /// </summary>
    /// <param name="property">Propriété.</param>
    /// <param name="tag">Tag.</param>
    /// <returns>Nom de la séquence.</returns>
    public virtual string? GetSequenceName(IProperty property, string tag)
    {
        return property.Domain?.GeneratedValue?.SequenceName?.Value.ParseTemplate(property, this, tag);
    }

    /// <summary>
    /// Récupère le nom SQL d'une clé étrangère, selon la configuration de génération.
    /// </summary>
    /// <param name="property">La propriété.</param>
    /// <param name="noQuote">Ne quote pas le nom, même s'il aurait fallu.</param>
    /// <returns>Le nom SQL de la clé étrangère.</returns>
    public virtual string? GetSqlForeignKeyName(IProperty property, string tag, bool noQuote = false)
    {
        var name = UseLowerCaseSqlNames(tag) ? property.ForeignKeyName?.ToLower() : property.ForeignKeyName;
        return name == null ? null : FixSqlIdentifier(name, noQuote);
    }

    /// <summary>
    /// Récupère le nom SQL d'un index de clé étrangère, selon la configuration de génération.
    /// </summary>
    /// <param name="property">La propriété.</param>
    /// <param name="noQuote">Ne quote pas le nom, même s'il aurait fallu.</param>
    /// <returns>Le nom SQL de l'index de la clé étrangère.</returns>
    public virtual string? GetSqlIndexForeignKeyName(IProperty property, string tag, bool noQuote = false)
    {
        var name = UseLowerCaseSqlNames(tag) ? property.IndexForeignKeyName?.ToLower() : property.IndexForeignKeyName;
        return name == null ? null : FixSqlIdentifier(name, noQuote);
    }

    /// <summary>
    /// Récupère le nom SQL d'une classe, selon la configuration de génération.
    /// </summary>
    /// <param name="classe">La classe.</param>
    /// <param name="noQuote">Ne quote pas le nom, même s'il aurait fallu.</param>
    /// <returns>Le nom SQL de la classe.</returns>
    public virtual string GetSqlName(Class classe, string tag, bool noQuote = false)
    {
        return FixSqlIdentifier(UseLowerCaseSqlNames(tag) ? classe.SqlName.ToLower() : classe.SqlName, noQuote);
    }

    /// <summary>
    /// Récupère le nom SQL d'une propriété, selon la configuration de génération.
    /// </summary>
    /// <param name="property">La propriété.</param>
    /// <param name="noQuote">Ne quote pas le nom, même s'il aurait fallu.</param>
    /// <returns>Le nom SQL de la propriété.</returns>
    public virtual string GetSqlName(IProperty property, string tag, bool noQuote = false)
    {
        return FixSqlIdentifier(UseLowerCaseSqlNames(tag) ? property.SqlName.ToLower() : property.SqlName, noQuote);
    }

    /// <summary>
    /// Récupère le nom SQL d'un index, selon la configuration de génération.
    /// </summary>
    /// <param name="index">L'index.</param>
    /// <param name="noQuote">Ne quote pas le nom, même s'il aurait fallu.</param>
    /// <returns>Le nom SQL de l'index.</returns>
    public virtual string GetSqlName(IndexDefinition index, string tag, bool noQuote = false)
    {
        return FixSqlIdentifier(UseLowerCaseSqlNames(tag) ? index.SqlName.ToLower() : index.SqlName, noQuote);
    }

    /// <summary>
    /// Récupère le type d'une propriété.
    /// </summary>
    /// <param name="property">Domaine.</param>
    /// <param name="tag">Tag.</param>
    /// <param name="forceAssociationPropertyType">Pour une association, retourne toujours le type de la propriété cible.</param>
    /// <param name="skipChain">Récupère le type à l'index demandé dans la hiérarchie de domaine.</param>
    /// <returns>Le type.</returns>
    public virtual string GetType(
        IProperty property,
        string tag,
        bool forceAssociationPropertyType = false,
        int skipChain = 0
    )
    {
        string GetType(IEnumerable<(Domain Domain, bool Generic)> domainChain)
        {
            var queue = new Queue<(Domain Domain, bool As)>(domainChain);

            var (domain, generic) = queue.Dequeue();

            if (queue.Count == 0)
            {
                if (
                    property.Association != null
                    && property.UseClassForAssociation
                    && !forceAssociationPropertyType
                    && AvailableClasses.Contains(property.Association)
                )
                {
                    return GetTypeName(property.Association!);
                }
                else if (
                    HasEnumSupport
                    && property is { EnumLikeProperty: IProperty elp }
                    && AvailableClasses.Contains(elp.Class)
                    && (UniqueValueGeneration.CanEnum || elp.Class.Enum == EnumMode.Enum)
                    && (!UseValueNameForValues || elp == property.EnumProperty)
                )
                {
                    return (GetImplementation(elp.Domain, tag)?.GenericType ?? "{T}")
                        .Replace("{T}", GetEnumType(elp, elp.Class == property.Class))
                        .ParseTemplate(property, this, tag);
                }
            }

            var impl = GetImplementation(domain, tag);

            if (generic && queue.Count > 0 && impl?.GenericType != null)
            {
                return impl.GenericType.Replace("{T}", GetType(queue)).ParseTemplate(property, this, tag);
            }

            return (GetImplementation(domain, tag)?.Type ?? string.Empty).ParseTemplate(property, this, tag);
        }

        return property switch
        {
            { Composition: Class c, Domain.Domain: Domain domain } => (
                GetImplementation(domain, tag)?.GenericType ?? "{T}"
            )
                .Replace("{T}", GetTypeName(c))
                .ParseTemplate(property, this, tag),
            { Composition: Class c } => GetTypeName(c),
            _ => GetType(property.DomainChain.Skip(skipChain)),
        };
    }

    /// <summary>
    /// Récupère le nom du type pour une classe.
    /// </summary>
    /// <param name="classe">Classe.</param>
    /// <returns>Le nom du type.</returns>
    [return: NotNullIfNotNull(nameof(classe))]
    public virtual string? GetTypeName(Class? classe)
    {
        return classe?.NamePascal;
    }

    public virtual string GetUniqueValuedName(IProperty property, string refName, bool internalReference = false)
    {
        var sb = new StringBuilder();

        if (!internalReference)
        {
            sb.Append($"{property.Class.NamePascal}.");
        }

        sb.Append(refName.ToPascalCase(strictIfUppercase: true));
        sb.Append(property.NamePascal);

        return sb.ToString();
    }

    /// <summary>
    /// Récupère la valeur d'une propriété.
    /// </summary>
    /// <param name="property">La propriété.</param>
    /// <param name="tag">Le tag.</param>
    /// <param name="value">Valeur à utiliser, si non renseigné utilise la valeur par défaut de la propriété.</param>
    /// <returns>La valeur.</returns>
    public virtual string GetValue(IProperty property, string tag, string? value = null)
    {
        if (!IgnoreDefaultValues && property is not { Composition: not null })
        {
            value ??= property?.DefaultValue;
        }

        if (property == null || value == null || value == ClassValue.Null || value == ClassValue.Undefined)
        {
            return NullValue;
        }

        if (
            UseValueNameForValues
            && property is { ReadonlyEnumClassAssociation: Class a }
            && AvailableClasses.Contains(a)
        )
        {
            var refName = GetAllValues(property.UniqueValuedProperty!.Class)
                .SingleOrDefault(rv => rv[property.UniqueValuedProperty!] == value)
                ?.Name;
            if (refName != null)
            {
                var instanceName = GetReadonlyEnumClassInstanceName(a, refName);
                if (!string.IsNullOrEmpty(instanceName))
                {
                    return instanceName;
                }
            }
        }

        if (
            HasEnumSupport
            && UseValueNameForValues
            && property.EnumProperty != null
            && AvailableClasses.Contains(property.EnumProperty!.Class)
            && (UniqueValueGeneration.CanEnum || property.EnumProperty?.Class.Enum == EnumMode.Enum)
        )
        {
            return $"{GetEnumType(property.EnumProperty!).TrimEnd('?')}.{value}";
        }

        if (
            UseValueNameForValues
            && UniqueValueGeneration.CanConst
            && property.UniqueValuedProperty != null
            && AvailableClasses.Contains(property.UniqueValuedProperty!.Class)
        )
        {
            var refName = GetAllValues(property.UniqueValuedProperty!.Class)
                .SingleOrDefault(rv => rv[property.UniqueValuedProperty!] == value)
                ?.Name;
            if (refName != null)
            {
                return GetUniqueValuedName(property.UniqueValuedProperty!, refName);
            }
        }

        return FormatValue(property, value, tag);
    }

    public virtual IEnumerable<string> GetValueImports(IProperty property, string tag, string? value = null)
    {
        if (!IgnoreDefaultValues && property is not { Composition: not null })
        {
            value ??= property.DefaultValue;
        }

        var template = value != null ? GetImplementation(property.Domain, tag)?.GetValueTemplate(value) : null;
        if (template != null)
        {
            return template.Imports.Select(i => i.Value.ParseTemplate(property, this, tag));
        }
        else
        {
            return [];
        }
    }

    public virtual bool IsPersistent(Class classe, string tag)
    {
        return classe.IsPersistent;
    }

    /// <summary>
    /// Détermine si une valeur de cette propriété doit être mise entre guillemets.
    /// </summary>
    /// <param name="property">Propriété.</param>
    /// <param name="tag">Le tag.</param>
    /// <returns>Oui/non.</returns>
    public virtual bool ShouldQuoteValue(IProperty property, string tag)
    {
        return property.Domain == null || GetImplementation(property.Domain, tag)?.Type?.ToLower() == "string";
    }

    /// <summary>
    /// Vérifie que la propriété est une association avec <c>useClass: true</c> et que la classe cible est disponible dans la configuration.
    /// </summary>
    /// <param name="property">Propriété à vérifier.</param>
    /// <returns>true/false.</returns>
    public virtual bool UseClassForAssociation(IProperty property)
    {
        return property.UseClassForAssociation
            && (property.Association == null || AvailableClasses.Contains(property.Association));
    }

    public bool UseLowerCaseSqlNames(string tag)
    {
        if (string.IsNullOrEmpty(UseLowerCaseSqlNamesParam))
        {
            return true;
        }

        return ResolveVariables(UseLowerCaseSqlNamesParam, tag) != false.ToString();
    }

    protected virtual string FixSqlIdentifier(string identifier, bool noQuote = false)
    {
        if (identifier.Length > SqlIdentifierLengthLimit)
        {
            identifier = identifier[..SqlIdentifierLengthLimit];
        }

        return identifier;
    }

    protected virtual string GetEnumInEnumClassType(string className, string propName, bool internalReference = false)
    {
        return $"{className}{propName}";
    }

    protected virtual string QuoteValue(string value)
    {
        return $@"""{value}""";
    }

    private bool FilterAnnotations(
        AnnotationImplementation implementation,
        Annotation annotation,
        IAnnotationContainer container,
        string tag
    )
    {
        return (
                annotation.Target.Count == 0
                || annotation.Target.Any(t =>
                    t switch
                    {
                        { IsClass: true } => container is Class classe && t.Matches(classe),
                        Target.Endpoint => container is Endpoint,
                        { IsProperty: true } => container is IProperty property && t.Matches(property),
                        _ => true,
                    }
                )
            ) && MatchesConstraints(implementation.When, container, tag);
    }

    private IEnumerable<(string Annotation, IEnumerable<string> Imports)> GetDecoratorAnnotations(
        IPropertyContainer container,
        Decorator decorator,
        IDictionary<string, ParameterValue> parameters,
        IEnumerable<Annotation> excludedAnnotations,
        string tag,
        ISet<Decorator> visited
    )
    {
        if (!visited.Add(decorator))
        {
            yield break;
        }

        foreach (
            var (implementation, annotation, annotationParameters) in decorator
                .Annotations.Where(a => !excludedAnnotations.Contains(a.Annotation))
                .SelectMany(a =>
                    GetImplementation(a.Annotation, tag).Select(i => (Implementation: i, a.Annotation, a.Parameters))
                )
                .Where(a => FilterAnnotations(a.Implementation, a.Annotation, container, tag))
        )
        {
            if (!container.Annotations.Any(a => a.Annotation == annotation))
            {
                var resolvedParameters = annotationParameters.ToDictionary(
                    p => p.Key,
                    p => p.Value.ParseTemplate(container, decorator.TemplateParameters, parameters, this, tag)
                );
                yield return (
                    Annotation: implementation.Text.Value.ParseTemplate(
                        container,
                        annotation.TemplateParameters,
                        resolvedParameters,
                        this,
                        tag
                    ),
                    Imports: implementation.Imports.Select(i =>
                        i.Value.ParseTemplate(container, annotation.TemplateParameters, resolvedParameters, this, tag)
                    )
                );
            }
        }

        foreach (var subD in decorator.Decorators)
        {
            foreach (
                var values in GetDecoratorAnnotations(
                    container,
                    subD.Decorator,
                    subD.Parameters.ToDictionary(
                        p => p.Key,
                        p => p.Value.ParseTemplate(container, decorator.TemplateParameters, parameters, this, tag)
                    ),
                    excludedAnnotations,
                    tag,
                    visited
                )
            )
            {
                yield return values;
            }
        }
    }

    private IEnumerable<string> GetDecoratorImplementationValues(
        Func<DecoratorImplementation, StringWithVariables?> getter,
        IPropertyContainer container,
        Decorator decorator,
        IDictionary<string, ParameterValue> parameters,
        string tag,
        ISet<Decorator> visited
    )
    {
        if (!visited.Add(decorator))
        {
            yield break;
        }

        foreach (
            var implementation in GetImplementation(decorator, tag)
                .Where(i => MatchesConstraints(i.When, container, tag))
        )
        {
            var value = getter(implementation);
            if (value != null)
            {
                yield return value.Value.ParseTemplate(container, decorator.TemplateParameters, parameters, this, tag);
            }
        }

        foreach (var subD in decorator.Decorators)
        {
            foreach (
                var values in GetDecoratorImplementationValues(
                    getter,
                    container,
                    subD.Decorator,
                    subD.Parameters.ToDictionary(
                        p => p.Key,
                        p => p.Value.ParseTemplate(container, decorator.TemplateParameters, parameters, this, tag)
                    ),
                    tag,
                    visited
                )
            )
            {
                yield return values;
            }
        }
    }

    private IEnumerable<string> GetDecoratorImplementationValues(
        Func<DecoratorImplementation, IEnumerable<StringWithVariables>> getter,
        IPropertyContainer container,
        Decorator decorator,
        IDictionary<string, ParameterValue> parameters,
        string tag,
        ISet<Decorator> visited
    )
    {
        if (!visited.Add(decorator))
        {
            yield break;
        }

        foreach (
            var implementation in GetImplementation(decorator, tag)
                .Where(i => MatchesConstraints(i.When, container, tag))
        )
        {
            foreach (var value in getter(implementation))
            {
                yield return value.Value.ParseTemplate(container, decorator.TemplateParameters, parameters, this, tag);
            }
        }

        foreach (var subD in decorator.Decorators)
        {
            foreach (
                var values in GetDecoratorImplementationValues(
                    getter,
                    container,
                    subD.Decorator,
                    subD.Parameters.ToDictionary(
                        p => p.Key,
                        p => p.Value.ParseTemplate(container, decorator.TemplateParameters, parameters, this, tag)
                    ),
                    tag,
                    visited
                )
            )
            {
                yield return values;
            }
        }
    }

    private bool MatchesConstraints(
        IEnumerable<AnnotationConstraint> constraints,
        IAnnotationContainer container,
        string tag
    )
    {
        return constraints.All(ac =>
            ac switch
            {
                AnnotationConstraint.NonPersisted => container is Endpoint
                    || container is Class c && !IsPersistent(c, tag)
                    || container is IProperty { Endpoint: not null }
                    || container is IProperty { Class: Class pc } && !IsPersistent(pc, tag),
                AnnotationConstraint.Persisted => container is Class c && IsPersistent(c, tag)
                    || container is IProperty { Class: Class pc } && IsPersistent(pc, tag),
                AnnotationConstraint.ClassProperty => container is IProperty { Class: not null },
                AnnotationConstraint.EndpointParam => container is IProperty { Endpoint: Endpoint e } p
                    && GetParams(e).Contains(p),
                AnnotationConstraint.ClientEndpoint => (
                    container is Endpoint || container is IProperty { Endpoint: not null }
                )
                    && GetApiGenerationMode(tag) == ApiGenerationMode.Client,
                AnnotationConstraint.ServerEndpoint => (
                    container is Endpoint || container is IProperty { Endpoint: not null }
                )
                    && GetApiGenerationMode(tag) == ApiGenerationMode.Server,
                AnnotationConstraint.PrimaryKey => container is IProperty { PrimaryKey: true, Association: null },
                _ => true,
            }
        );
    }
}
