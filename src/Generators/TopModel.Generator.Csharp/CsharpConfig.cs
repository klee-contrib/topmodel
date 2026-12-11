using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using TopModel.Core.FileModel;
using TopModel.Core.Model;
using TopModel.Core.Model.Implementation;
using TopModel.Generator.Core;
using TopModel.Utils;
using YamlDotNet.Serialization;

namespace TopModel.Generator.Csharp;

/// <summary>
/// Paramètres pour la génération du C#.
/// </summary>
public class CsharpConfig : GeneratorConfigBase
{
    private readonly string[] _builtInNonNullableTypes =
    [
        "bool",
        "short",
        "ushort",
        "int",
        "uint",
        "long",
        "ulong",
        "double",
        "float",
        "decimal",
        "Guid",
        "DateTime",
        "DateOnly",
        "TimeOnly",
        "TimeSpan",
    ];

    /// <summary>
    /// Localisation du modèle persisté, relative au répertoire de génération.
    /// </summary>
    public virtual string PersistentModelPath { get; set; } = "{app}.{module}.Models";

    /// <summary>
    /// Localisation des classes de références, relative au répertoire de génération. Si non renseigné, ces classes seront générées comme les autres (selon si elles sont persistantes ou non).
    /// </summary>
    public virtual string? ReferencesModelPath { get; set; }

    /// <summary>
    /// Localisation du modèle non persisté, relative au répertoire de génération.
    /// </summary>
    public virtual string NonPersistentModelPath { get; set; } = "{app}.{module}.Models/Dto";

    /// <summary>
    /// Localisation de l'API générée (client ou serveur), relative au répertoire de génération.
    /// </summary>
    public virtual string ApiRootPath { get; set; } = "{app}.Web";

    /// <summary>
    /// Chemin vers lequel sont créés les fichiers d'endpoints générés, relatif à la racine de l'API.
    /// </summary>
    public virtual string ApiFilePath { get; set; } = "{module:path}";

    /// <summary>
    /// Génère des contrôleurs d'API synchrones.
    /// </summary>
    public virtual bool NoAsyncControllers { get; set; }

    /// <summary>
    /// Localisation du DbContext, relative au répertoire de génération.
    /// </summary>
    public virtual string? DbContextPath { get; set; }

    /// <summary>
    /// Désactive la génération des attributs de schéma dans les classes générées, et renseigne leur équivalent dans la configuration du DbContext (si configuré).
    /// </summary>
    public virtual bool NoSchemaAttributes { get; set; }

    /// <summary>
    /// Nom du DbContext.
    /// </summary>
    public virtual string DbContextName { get; set; } = "{app}DbContext";

    /// <summary>
    /// Ne renseigne pas la classe de base <c>DbContext</c> sur le DbContext généré, pour que vous puissiez renseigner la vôtre (avec son constructeur) dans un partial.
    /// </summary>
    public virtual bool NoBaseDbContext { get; set; }

    /// <summary>
    /// Localisation des flux de données générés.
    /// </summary>
    public virtual string? DataFlowsPath { get; set; }

    /// <summary>
    /// Chemin vers lequel générer les interfaces d'accesseurs de référence.
    /// </summary>
    public virtual string? ReferenceAccessorsInterfacePath { get; set; }

    /// <summary>
    /// Chemin vers lequel générer les implémentations d'accesseurs de référence.
    /// </summary>
    public virtual string ReferenceAccessorsImplementationPath { get; set; } = null!;

    /// <summary>
    /// Nom des accesseurs de référence (préfixé par 'I' pour l'interface, puis 'Db' pour les accesseurs persistés). (La variable <c>{module}</c> aura toujours la transformation <c>flat</c> ajoutée).
    /// </summary>
    public virtual string ReferenceAccessorsName { get; set; } = "{module}ReferenceAccessors";

    /// <summary>
    /// Nom des mappers. (La variable <c>{module}</c> aura toujours la transformation <c>flat</c> ajoutée).
    /// </summary>
    public virtual string MappersName { get; set; } = "{module}Mappers";

    /// <summary>
    /// Nom du schéma de base de données à cibler. Si non renseigné, EF utilise le schéma par défaut du fournisseur (<c>dbo</c> pour SQL Server, <c>public</c> pour PostgreSQL).
    /// </summary>
    public virtual string? DbSchema { get; set; }

    /// <summary>
    /// Ce qu'il faut générer pour Kinetix : <c>references</c> pour les annotations et accesseurs de listes de référence, <c>legacy</c> pour générer en plus des annotations de domaines, et <c>none</c> pour ne rien générer.
    /// </summary>
    public virtual KinetixMode Kinetix { get; set; } = KinetixMode.References;

    /// <summary>
    /// Namespace de l'enum de domaine pour Kinetix (mode legacy).
    /// </summary>
    public virtual string DomainNamespace { get; set; } = "{app}.Common";

    /// <summary>
    /// Types C# que le générateur doit considérer comme étant types valeurs (en plus des plus standard comme 'int', 'bool' ou 'DateTime'), qu'il faudra wrapper dans un <c>Nullable</c> (avec un <c>?</c>) pour les rendre nullables.
    /// </summary>
    public virtual string[] ValueTypes { get; set; } = [];

    public virtual string[] AllValueTypes => _builtInNonNullableTypes.Concat(ValueTypes).Distinct().ToArray();

    /// <summary>
    /// Prend en compte l'activation du paramètre <c>nullable: enable</c> dans le code généré (pour ajouter des <c>?</c> derrière les types références nullables).
    /// </summary>
    public virtual bool NullableEnable { get; set; }

    /// <summary>
    /// Génère des types non-nullables pour les propriétés obligatoires.
    /// </summary>
    [YamlMember(Alias = "requiredNonNullable")]
    public virtual string? RequiredNonNullableParam { get; set; }

    /// <summary>
    /// Ne génère pas les attributs de colonnes sur les alias dans les classes non persistées.
    /// </summary>
    public virtual bool NoColumnOnAlias { get; set; } = true;

    /// <summary>
    /// Considère toutes les classes comme étant non persistées (= pas d'attribut SQL).
    /// </summary>
    [YamlMember(Alias = "noPersistence")]
    public virtual string? NoPersistenceParam { get; set; }

    /// <summary>
    /// Si un mapper contient au moins une classe de ces tags, alors il sera généré avec les tags de cette classe (au lieu du comportement par défaut qui priorise les tags de la classe persistée puis de celle qui définit le mapper).
    /// </summary>
    public virtual string[] MapperTagsOverrides { get; set; } = [];

    /// <summary>
    /// Détermine le type de classe prioritaire pour déterminer la localisation des mappers générés (<c>persisted</c> ou <c>non-persisted</c>).
    /// </summary>
    public virtual AnnotationConstraint MapperLocationPriority { get; set; } = AnnotationConstraint.Persisted;

    /// <summary>
    /// Annote les tables et les colonnes générées par EF avec les commentaires du modèle.
    /// </summary>
    public virtual bool UseEFComments { get; set; }

    /// <summary>
    /// Utilise des enums Postgres pour les classes <c>enum: true</c> en base de données.
    /// </summary>
    public virtual bool UsePostgresEnums { get; set; }

    /// <summary>
    /// Permet de spécifier la version de .NET cible, afin de savoir si certaines fonctionnalités sont disponibles pour la génération.
    /// </summary>
    public virtual int DotnetVersion { get; set; } = 10;

    /// <summary>
    /// Utilise des records (mutables) au lieu de classes pour la génération de classes.
    /// </summary>
    public virtual bool UseRecords { get; set; } = true;

    /// <summary>
    /// Ajoute un CancellationToken en paramètre des endpoints générés (client et serveur).
    /// </summary>
    public virtual bool UseCancellationTokens { get; set; }

    /// <summary>
    /// Génère des accesseurs de référence asynchrones (pour Kinetix 10+).
    /// </summary>
    public virtual bool UseAsyncReferenceAccessors { get; set; }

    /// <summary>
    /// Chemin vers les fichiers de ressources (<c>*.resx</c>) à générer pour les traductions de libellés de propriétés et de listes de références.
    /// </summary>
    public string? ResourcesResxPath { get; set; }

    /// <summary>
    /// Précise les ressources à générer dans les fichiers resx (si <c>resourcesResxPath</c> est renseigné), au lieu de les générer en base de données.
    /// </summary>
    public ResxResource ResourcesInResx { get; set; } = ResxResource.All;

    /// <summary>
    /// Génère les enums de nom de colonnes dans les classes persistées. Activé automatiquement si <c>dbContextPath</c> est <c>null</c> et si <c>kinetix</c> est renseigné.
    /// </summary>
    public virtual bool EnumCols { get; set; }

    public bool PersistedReferencesResources =>
        TranslateReferences == true
        && (string.IsNullOrWhiteSpace(ResourcesResxPath) || ResourcesInResx == ResxResource.Properties);

    public bool PersistedPropertiesResources =>
        TranslateProperties == true
        && (string.IsNullOrWhiteSpace(ResourcesResxPath) || ResourcesInResx == ResxResource.References);

    public override string? DefaultLanguage => "csharp";

    public override string[] PropertiesWithModuleVariableSupport =>
        [
            .. base.PropertiesWithModuleVariableSupport,
            nameof(PersistentModelPath),
            nameof(ReferencesModelPath),
            nameof(NonPersistentModelPath),
            nameof(ApiRootPath),
            nameof(ApiFilePath),
            nameof(DbContextPath),
            nameof(DbContextName),
            nameof(DbSchema),
            nameof(ReferenceAccessorsName),
            nameof(ReferenceAccessorsInterfacePath),
            nameof(ReferenceAccessorsImplementationPath),
            nameof(MappersName),
            nameof(DataFlowsPath),
            nameof(ResourcesResxPath),
        ];

    public override string[] PropertiesWithTagVariableSupport =>
        [
            .. base.PropertiesWithTagVariableSupport,
            nameof(PersistentModelPath),
            nameof(ReferencesModelPath),
            nameof(NonPersistentModelPath),
            nameof(NoPersistenceParam),
            nameof(RequiredNonNullableParam),
            nameof(DbContextPath),
            nameof(DbContextName),
            nameof(DbSchema),
            nameof(ReferenceAccessorsName),
            nameof(ReferenceAccessorsInterfacePath),
            nameof(ReferenceAccessorsImplementationPath),
            nameof(ApiGeneration),
            nameof(ApiRootPath),
            nameof(ApiFilePath),
            nameof(DataFlowsPath),
            nameof(ResourcesResxPath),
        ];

    public override string[] PropertiesWithLangVariableSupport =>
        [.. base.PropertiesWithLangVariableSupport, nameof(ResourcesResxPath)];

    protected virtual IDictionary<string, string> CollectionTypes { get; } =
        new Dictionary<string, string>()
        {
            ["IEnumerable"] = "List",
            ["ICollection"] = "List",
            ["IList"] = "List",
            ["List"] = "List",
            ["HashSet"] = "HashSet",
        };

    public virtual string GetApiPath(ModelFile file, string tag, bool withControllers = false)
    {
        return Path.Combine(
            OutputDirectory,
            ResolveVariables(ApiRootPath, tag: tag, module: file.Namespace.Module).ToFilePath(),
            withControllers ? "Controllers" : string.Empty,
            ResolveVariables(ApiFilePath, tag: tag, module: file.Namespace.Module)
        );
    }

    public virtual string GetClassFileName(Class classe, string tag)
    {
        return Path.Combine(OutputDirectory, GetModelPath(classe, tag), "generated", GetTypeName(classe) + ".cs");
    }

    public string GetClassPropertyType(IProperty property, string tag)
    {
        return GetType(
            property,
            tag,
            nonNullable: property.Class.DiscriminatorProperty == property
                || property.AssociationMultiple && UseClassForAssociation(property)
                || property.Required && (RequiredNonNullable(tag) || property.Composition != null)
        );
    }

    public virtual string GetCollector(Domain domain, string tag)
    {
        var impl = GetImplementation(domain, tag)!;
        return impl.Collector
            ?? $"To{(impl.GenericType?.Value[0..impl.GenericType.Value.IndexOf('<')] ?? impl.Type).TrimStart("I")}()";
    }

    public virtual string GetConvertedValue(
        string value,
        DomainInstance? fromDomain,
        DomainInstance? toDomain,
        string tag,
        bool nullableValueType
    )
    {
        if (nullableValueType && fromDomain != null && toDomain != null)
        {
            var converter = fromDomain.GetConverter(toDomain);
            if (converter != null)
            {
                var text = GetImplementation(converter, tag)?.Text;
                if (text != null && text.Contains("{value}."))
                {
                    value += "?";
                }
            }
        }

        return GetConvertedValue(value, fromDomain, toDomain, tag);
    }

    public virtual string GetDataFlowFilePath(DataFlow df, string tag)
    {
        return Path.Combine(
            OutputDirectory,
            ResolveVariables(DataFlowsPath!, tag: tag, module: df.ModelFile.Namespace.Module).ToFilePath(),
            "generated",
            $"{df.Name.ToPascalCase()}Flow.cs"
        );
    }

    public virtual string GetDataFlowRegistrationFilePath(DataFlow df, string tag)
    {
        return Path.Combine(
            OutputDirectory,
            ResolveVariables(DataFlowsPath!, tag: tag, module: df.ModelFile.Namespace.Module).ToFilePath(),
            "generated",
            $"ServiceExtensions.cs"
        );
    }

    public virtual string GetDbContextFilePath(string tag, string module)
    {
        return Path.Combine(
            OutputDirectory,
            ResolveVariables(DbContextPath!, tag: tag, module: module).ToFilePath(),
            "generated",
            $"{GetDbContextName(tag, module)}.cs"
        );
    }

    /// <summary>
    /// Récupère le nom du DbContext.
    /// </summary>
    /// <param name="tag">tag</param>
    /// <param name="module">Module.</param>
    /// <returns>Nom.</returns>
    public virtual string GetDbContextName(string tag, string module)
    {
        return ResolveVariables(DbContextName, tag: tag, module: module).Replace(".", string.Empty);
    }

    public virtual string GetDbContextNamespace(string tag, string module)
    {
        return ResolveVariables(DbContextPath!, tag: tag, module: module).ToNamespace();
    }

    public virtual string GetDefaultValue(IProperty property, string tag)
    {
        var defaultValue = GetValue(property, tag);
        var type = GetType(property, tag, nonNullable: true);

        if (
            property.EnumProperty != null
            && GetProperties(property.Class).Any(p => p.NamePascal == defaultValue.Split(".")[0])
        )
        {
            defaultValue =
                $"{GetNamespace(
                    property.EnumProperty!.Class,
                    GetBestClassTag(property.EnumProperty!.Class, tag), GetNamespace(property.Class, tag)
                )}.{defaultValue}";
        }

        if (
            property.Composition != null && property.Required && property.Class != null
            || property.AssociationMultiple && UseClassForAssociation(property)
        )
        {
            var genericType = type.Split('<')[0];

            if (type == GetTypeName(property.Composition))
            {
                if (!RequiredNonNullable(tag))
                {
                    defaultValue = $"new()";
                }
            }
            else if (CollectionTypes.TryGetValue(genericType, out var collectionType))
            {
                defaultValue = DotnetVersion >= 8 ? "[]" : $"new {type.Replace(genericType, collectionType)}()";
            }
        }

        return defaultValue;
    }

    public virtual string GetEnumTypeNamespace(IProperty fp, string tag)
    {
        return fp is { EnumProperty: IProperty ep } ? GetNamespace(ep.Class, tag) : string.Empty;
    }

    public virtual string GetMapperFilePath((Class Class, FromMapper Mapper) mapper, string tag)
    {
        var (ns, modelPath) = GetMapperLocation(mapper, tag);
        return Path.Combine(
            OutputDirectory,
            ResolveVariables(modelPath, tag: tag, module: ns.Module).ToFilePath(),
            "generated",
            $"{GetMapperName(ns)}.cs"
        );
    }

    public virtual string GetMapperFilePath((Class Class, ClassMappings Mapper) mapper, string tag)
    {
        var (ns, modelPath) = GetMapperLocation(mapper, tag);
        return Path.Combine(
            OutputDirectory,
            ResolveVariables(modelPath, tag: tag, module: ns.Module).ToFilePath(),
            "generated",
            $"{GetMapperName(ns)}.cs"
        );
    }

    public virtual (string Name, string Namespace, string Module) GetMapperInfo(
        (Class Class, FromMapper Mapper) mapper,
        string tag
    )
    {
        var (ns, modelPath) = GetMapperLocation(mapper, tag);
        var nsText = GetNamespace(ns, modelPath, tag);
        var name = GetMapperName(ns);
        return (name, nsText, ns.Module);
    }

    public virtual (string Name, string Namespace, string Module) GetMapperInfo(
        (Class Class, ClassMappings Mapper) mapper,
        string tag
    )
    {
        var (ns, modelPath) = GetMapperLocation(mapper, tag);
        var nsText = GetNamespace(ns, modelPath, tag);
        var name = GetMapperName(ns);
        return (name, nsText, ns.Module);
    }

    /// <summary>
    /// Récupère le chemin vers un fichier de classe à générer.
    /// </summary>
    /// <param name="classe">La classe.</param>
    /// <param name="tag">Tag.</param>
    /// <returns>Chemin.</returns>
    public virtual string GetModelPath(Class classe, string tag)
    {
        return ResolveVariables(GetModelPathRaw(classe, tag), tag: tag, module: classe.Namespace.Module).ToFilePath();
    }

    /// <summary>
    /// Récupère le namespace d'un endpoint.
    /// </summary>
    /// <param name="endpoint">L'endpoint.</param>
    /// <param name="tag">Tag.</param>
    /// <returns>Namespace.</returns>
    public virtual string GetNamespace(Endpoint endpoint, string tag)
    {
        return GetNamespace(endpoint.Namespace, Path.Combine(ApiRootPath, ApiFilePath), tag);
    }

    /// <summary>
    /// Récupère le namespace d'un flux de données.
    /// </summary>
    /// <param name="dataFlow">Le flux de données.</param>
    /// <param name="tag">Tag.</param>
    /// <returns>Namespace.</returns>
    public virtual string GetNamespace(DataFlow dataFlow, string tag)
    {
        return GetNamespace(dataFlow.ModelFile.Namespace, DataFlowsPath!, tag);
    }

    /// <summary>
    /// Récupère le namespace d'une classe.
    /// </summary>
    /// <param name="classe">La classe.</param>
    /// <param name="tag">Tag.</param>
    /// <param name="containingNs">Si on a besoin du namespace de la classe dans un autre namespace, pour chercher à le simplifier.</param>
    /// <returns>Namespace.</returns>
    public virtual string GetNamespace(Class classe, string tag, string? containingNs = null)
    {
        var ns = GetNamespace(classe.Namespace, GetModelPathRaw(classe, tag), tag);

        if (containingNs == null)
        {
            return ns;
        }

        var containingNsSplit = containingNs.Split('.');
        var nsStack = new Stack<string>(ns.Split('.'));

        var classes = AvailableClasses.Select(GetTypeName).ToHashSet();

        var finalNs = string.Empty;
        while (nsStack.TryPop(out var item))
        {
            finalNs = $"{item}.{finalNs}";

            if (
                !nsStack.Reverse().SkipWhile((spl, i) => spl == containingNsSplit.ElementAtOrDefault(i)).Any()
                && !classes.Contains(item)
            )
            {
                break;
            }
        }

        return finalNs.TrimEnd('.');
    }

    public virtual string GetNamespace(Namespace ns, string modelPath, string tag)
    {
        return ResolveVariables(modelPath, tag: tag, module: ns.Module).ToNamespace().Replace(".Dto", string.Empty);
    }

    public virtual IEnumerable<string> GetPropertyImports(IProperty property, string tag)
    {
        foreach (var import in GetDomainImports(property, tag))
        {
            yield return import;
        }

        switch (property)
        {
            case { EnumProperty: IProperty ep }
                when AvailableClasses.Contains(ep.Class) && UniqueValueGeneration.CanEnum:
                yield return GetNamespace(ep.Class, GetBestClassTag(ep.Class, tag));
                break;
            case { Association: Class a, UseClassForAssociation: true }:
                yield return GetNamespace(a, GetBestClassTag(a, tag));
                break;
            case { Composition: Class cpc } when AvailableClasses.Contains(cpc):
                yield return GetNamespace(cpc, GetBestClassTag(cpc, tag));
                break;
        }
    }

    public virtual string GetReferenceAccessorName(Namespace ns, string tag)
    {
        return ResolveVariables(AddModuleFlat(ReferenceAccessorsName), tag: tag, module: ns.Module);
    }

    public virtual string GetReferenceImplementationFilePath(Namespace ns, string tag)
    {
        return Path.Combine(
            OutputDirectory,
            ResolveVariables(ReferenceAccessorsImplementationPath, tag: tag, module: ns.Module).ToFilePath(),
            "generated",
            $"Db{GetReferenceAccessorName(ns, tag)}.cs"
        );
    }

    public virtual string GetReferenceImplementationNamespace(Namespace ns, string tag)
    {
        return ResolveVariables(ReferenceAccessorsImplementationPath, tag: tag, module: ns.Module).ToNamespace();
    }

    public virtual string GetReferenceInterfaceFilePath(Namespace ns, string tag, string prefix = "")
    {
        return Path.Combine(
            OutputDirectory,
            ResolveVariables(ReferenceAccessorsInterfacePath!, tag: tag, module: ns.Module).ToFilePath(),
            "generated",
            $"I{prefix}{GetReferenceAccessorName(ns, tag)}.cs"
        );
    }

    public virtual string GetReferenceInterfaceNamespace(Namespace ns, string tag)
    {
        return ResolveVariables(ReferenceAccessorsInterfacePath!, tag: tag, module: ns.Module).ToNamespace();
    }

    public virtual string GetResourcesResxPath(Namespace ns, string tag, string lang)
    {
        return Path.Combine(
            OutputDirectory,
            ResolveVariables(ResourcesResxPath!, module: ns.Module, tag: tag, lang: lang).ToFilePath(),
            $"{GetRootModule(ns)}.{lang}.resx".Replace("..", ".")
        );
    }

    public virtual string GetReturnTypeName(IProperty? prop, string tag)
    {
        if (prop == null)
        {
            return NoAsyncControllers ? "void" : "async Task";
        }

        var typeName = GetType(prop, tag, nonNullable: prop.Required);
        return typeName.StartsWith("IAsyncEnumerable") || NoAsyncControllers ? typeName : $"async Task<{typeName}>";
    }

    public virtual string GetType(
        IProperty prop,
        string tag,
        bool forceAssociationPropertyType = false,
        int skipChain = 0,
        bool nonNullable = false
    )
    {
        var type = base.GetType(prop, tag, forceAssociationPropertyType, skipChain);

        if (
            !nonNullable
            && (
                NullableEnable
                || AllValueTypes.Contains(type)
                || GetEnumType(prop, prop.EnumProperty?.Class == prop.Class) == type
            )
        )
        {
            type += "?";
        }

        return type;
    }

    [return: NotNullIfNotNull(nameof(classe))]
    public override string? GetTypeName(Class? classe)
    {
        if (classe == null)
        {
            return null;
        }

        return $"{(classe.Type == ClassType.Interface ? "I" : string.Empty)}{classe.NamePascal}";
    }

    public virtual bool HasColumnAnnotation(IProperty property, ISet<string> duplicateColumns, string tag)
    {
        return property.PersistentClass != null
            && (property.PersistentClass == property.Class || !NoColumnOnAlias && property.DomainChain.Count() == 1)
            && AvailableClasses.Contains(property.PersistentClass)
            && !NoPersistence(tag)
            && !duplicateColumns.Contains(property.SqlName)
            && !property.AssociationMultiple
            && property.Composition == null
            && !UseClassForAssociation(property)
            && !GetAnnotations(property, tag).Any(a => a.Annotation.TrimStart('[').StartsWith("Column"));
    }

    public virtual bool HasDatabaseGeneratedNoneAnnotation(IProperty property, string type)
    {
        return HasKeyAnnotation(property, type)
            && DbContextPath != null
            && (type == "int" || type == "int?" || type == "Guid" || type == "Guid?")
            && property.GeneratedValue == null
            && property.Association == null;
    }

    public virtual bool HasKeyAnnotation(IProperty property, string tag)
    {
        return IsPersistent(property.Class, tag)
            && property.PrimaryKey
            && property.Class.PrimaryKey.Count() == 1
            && !UseClassForAssociation(property);
    }

    public virtual bool HasNotMappedAnnotation(IProperty property, string tag)
    {
        return IsPersistent(property.Class, tag) && property.AssociationMultiple && !UseClassForAssociation(property);
    }

    public virtual bool HasRequiredAnnotation(IProperty property, string tag)
    {
        return property.Class.DiscriminatorProperty != property
            && !RequiredNonNullable(tag)
            && (
                property.Required && !property.PrimaryKey && !property.AssociationMultiple
                || property.PrimaryKey && property.Class.PrimaryKey.Count() > 1
            );
    }

    public virtual bool HasStringLengthAnnotation(IProperty property, string type)
    {
        return type.TrimEnd('?') == "string" && property.Domain.Length != null;
    }

    public virtual bool HasTableAnnotation(Class classe, string tag, out string? schema)
    {
        var hasAnnotation =
            IsPersistent(classe, tag)
            && (classe.InheritanceStrategy != InheritanceStrategy.DistinctTables || classe.Type == ClassType.Regular)
            && classe.Extends?.InheritanceStrategy != InheritanceStrategy.SingleTable;

        schema =
            string.IsNullOrEmpty(DbSchema) || !hasAnnotation
                ? null
                : ResolveVariables(DbSchema, tag, module: classe.Namespace.Module.ToSnakeCase());

        return hasAnnotation;
    }

    public override bool IsPersistent(Class classe, string tag)
    {
        return base.IsPersistent(classe, tag) && !NoPersistence(tag);
    }

    public virtual bool IsValueType(IProperty prop, string tag)
    {
        return prop switch
        {
            { EnumProperty: not null } when string.IsNullOrEmpty(GetImplementation(prop.Domain, tag)?.GenericType) =>
                true,
            { Composition: not null } => false,
            _ => AllValueTypes.Contains(GetType(prop, tag, nonNullable: true)),
        };
    }

    public virtual bool NoPersistence(string tag)
    {
        return ResolveVariables(NoPersistenceParam ?? string.Empty, tag) == true.ToString();
    }

    public virtual bool RequiredNonNullable(string tag)
    {
        return ResolveVariables(RequiredNonNullableParam ?? string.Empty, tag) == true.ToString();
    }

    protected override string GetEnumInEnumClassType(string className, string propName, bool internalReference = false)
    {
        return $"{(internalReference ? string.Empty : $"{className}.")}{propName}{(!propName.EndsWith('s') ? "s" : "es")}";
    }

    protected virtual (Namespace Namespace, string ModelPath) GetMapperLocation(
        (Class Class, FromMapper Mapper) mapper,
        string tag
    )
    {
        var pmp = NoPersistence(tag) ? NonPersistentModelPath : PersistentModelPath;
        if (MapperLocationPriority == AnnotationConstraint.Persisted)
        {
            if (mapper.Class.IsPersistent)
            {
                return (mapper.Class.Namespace, pmp);
            }

            var persistentParam = mapper.Mapper.ClassParams.FirstOrDefault(p =>
                p.Class.IsPersistent && (!p.Class.Reference || ReferencesModelPath == null)
            );
            if (persistentParam != null)
            {
                return (persistentParam.Class.Namespace, pmp);
            }

            return (mapper.Class.Namespace, NonPersistentModelPath);
        }
        else
        {
            if (!mapper.Class.IsPersistent)
            {
                return (mapper.Class.Namespace, NonPersistentModelPath);
            }

            var nonPersistentParam = mapper.Mapper.ClassParams.FirstOrDefault(p => !p.Class.IsPersistent);
            if (nonPersistentParam != null)
            {
                return (nonPersistentParam.Class.Namespace, NonPersistentModelPath);
            }

            return (mapper.Class.Namespace, pmp);
        }
    }

    protected virtual (Namespace Namespace, string ModelPath) GetMapperLocation(
        (Class Class, ClassMappings Mapper) mapper,
        string tag
    )
    {
        var pmp = NoPersistence(tag) ? NonPersistentModelPath : PersistentModelPath;
        if (MapperLocationPriority == AnnotationConstraint.Persisted)
        {
            if (mapper.Class.IsPersistent)
            {
                return (mapper.Class.Namespace, pmp);
            }

            if (mapper.Mapper.Class.IsPersistent)
            {
                return (mapper.Mapper.Class.Namespace, pmp);
            }

            return (mapper.Class.Namespace, NonPersistentModelPath);
        }
        else
        {
            if (!mapper.Class.IsPersistent)
            {
                return (mapper.Class.Namespace, NonPersistentModelPath);
            }

            if (!mapper.Mapper.Class.IsPersistent)
            {
                return (mapper.Mapper.Class.Namespace, NonPersistentModelPath);
            }

            return (mapper.Class.Namespace, pmp);
        }
    }

    protected virtual string GetMapperName(Namespace ns)
    {
        return ResolveVariables(AddModuleFlat(MappersName), module: ns.Module);
    }

    protected virtual string GetModelPathRaw(Class classe, string tag)
    {
        return classe.Reference && ReferencesModelPath != null ? ReferencesModelPath
            : classe.IsPersistent && !NoPersistence(tag) ? PersistentModelPath
            : NonPersistentModelPath;
    }

    private static string AddModuleFlat(string name)
    {
        return Regex.Replace(name, @"\{module(:[^}]*)?\}", "{module$1:flat}");
    }
}
