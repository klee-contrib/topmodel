#pragma warning disable CS0618

using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using TopModel.Core.FileModel;
using TopModel.Core.Loaders.YamlUtils;
using TopModel.Core.Model;
using TopModel.Core.Model.Implementation;
using TopModel.Core.Utils;
using TopModel.Utils;
using YamlDotNet.Serialization;

namespace TopModel.Core;

public class WatcherConfigBase : IConfigWithVariables
{
    private HashSet<Class>? _classes = null;
    private HashSet<Endpoint>? _endpoints = null;

    /// <summary>
    /// Nom de cette configuration.
    /// </summary>
    public virtual string Name { get; set; } = null!;

    /// <summary>
    /// Tags pris en compte par cette configuration.
    /// </summary>
    public virtual required IList<string> Tags { get; set; }

    /// <summary>
    /// Tags à exclure de la configuration (surcharge en CLI).
    /// </summary>
    public virtual IList<string> ExcludedTags { get; set; } = [];

    /// <summary>
    /// Tags d'autres configs dont les classes peuvent être référencées dans le code généré par les générateurs de ce module.
    /// </summary>
    public virtual IDictionary<string, string> ReferencedTags { get; set; } = new Dictionary<string, string>();

    /// <summary>
    /// Tags d'autres configs dont les classes peuvent être référencées dans le code généré par les générateurs de ce module.
    ///
    /// Les valeurs sont les configurations cibles pour chaque tag.
    /// </summary>
    public virtual IDictionary<string, WatcherConfigBase> ReferencedTagConfigs { get; } =
        new Dictionary<string, WatcherConfigBase>();

    /// <summary>
    /// Langages de la configuration, utilisés en cascade pour choisir l'implémentation correspondante des domaines, décorateurs et convertisseurs.
    /// </summary>
    [YamlConverter(typeof(StringListTypeConverter))]
    public virtual IList<string> Language { get; set; } = [];

    /// <summary>
    /// Langage par défaut.
    /// </summary>
    public virtual string? DefaultLanguage { get; }

    /// <summary>
    /// Variables globales de la configuration, qui pourront être utilisées dans toutes les propriétés de la configuration.
    /// </summary>
    public virtual IDictionary<string, string> Variables { get; set; } = new Dictionary<string, string>();

    /// <summary>
    /// Variables par tag de la configuration, qui pourront être utilisées dans les propriétés de la configuration qui supportent ces variables.
    /// </summary>
    public virtual IDictionary<string, IDictionary<string, string>> TagVariables { get; set; } =
        new Dictionary<string, IDictionary<string, string>>();

    /// <summary>
    /// Définition du module racine, pour les différents regroupements à faire dessus (fichiers de traductions...).
    /// </summary>
    public virtual string RootModule { get; set; } = "{module:head}";

    /// <summary>
    /// Noms de toutes les variables par tag du module.
    /// </summary>
    public virtual IEnumerable<string> TagVariableNames => TagVariables.Values.SelectMany(v => v.Keys).Distinct();

    /// <summary>
    /// Noms de toutes les variables  globales du module.
    /// </summary>
    public virtual IEnumerable<string> GlobalVariableNames =>
        Variables.Select(v => v.Key).Except(TagVariableNames).Distinct();

    /// <summary>
    /// Propriétés qui supportent la variable "module".
    /// </summary>
    public virtual string[] PropertiesWithModuleVariableSupport => [];

    /// <summary>
    /// Propriétés qui supportent la variable "module".
    /// </summary>
    public virtual string[] PropertiesWithFileNameVariableSupport => [];

    /// <summary>
    /// Propriétés qui supportent la variable "lang".
    /// </summary>
    public virtual string[] PropertiesWithLangVariableSupport => [];

    /// <summary>
    /// Propriétés qui peuvent contenir des templates à ne pas interprêter dans la résolution des variables globales ou par tag.
    /// </summary>
    public virtual IDictionary<string, List<string>> TemplateAttributes => new Dictionary<string, List<string>>();

    /// <summary>
    /// Propriétés qui supportent les variables par tag de la configuration courante.
    /// </summary>
    public virtual string[] PropertiesWithTagVariableSupport => [nameof(Language)];

    public virtual IDictionary<string, ModelFile> Files { get; } = new Dictionary<string, ModelFile>();

    /// <summary>
    /// Classes concernées par cette configuration.
    /// </summary>
    public virtual IEnumerable<Class> Classes
    {
        get
        {
            _classes ??= Files
                .SelectMany(f => f.Value.Classes.Where(c => Tags.Intersect(c.Tags).Any()))
                .Where(FilterClass)
                .Distinct()
                .ToHashSet();

            return _classes;
        }
    }

    /// <summary>
    /// Classes disponibles pour cette configuration. Peut contenir des classes d'autres configurations.
    /// </summary>
    public virtual IEnumerable<Class> AvailableClasses =>
        Classes
            .Concat(
                ReferencedTagConfigs.SelectMany(rtc =>
                    rtc.Value.Classes.Where(c => FilterClass(c) && c.Tags.Contains(rtc.Key))
                )
            )
            .Distinct();

    /// <summary>
    /// Endpoints concernés par cette configuration.
    /// </summary>
    public virtual IEnumerable<Endpoint> Endpoints
    {
        get
        {
            _endpoints ??= Files
                .SelectMany(f => f.Value.Endpoints.Where(c => Tags.Intersect(c.Tags).Any()))
                .Where(FilterEndpoint)
                .Distinct()
                .ToHashSet();

            return _endpoints;
        }
    }

    IDictionary<string, Variable> IConfigWithVariables.GlobalVariables =>
        GlobalVariableNames.ToDictionary(
            name => name,
            name =>
                Variable.ForGlobal(
                    name,
                    configs: [Name],
                    tags: Tags,
                    languages: Tags.SelectMany(tag => Language.Select(l => ResolveTagVariables(l, tag)))
                        .Distinct()
                        .ToList()
                )
        );

    IDictionary<string, Variable> IConfigWithVariables.TagVariables =>
        TagVariableNames.ToDictionary(
            name => name,
            name =>
                Variable.ForTag(
                    name,
                    configs: [Name],
                    tags: Tags,
                    languages: Tags.SelectMany(tag => Language.Select(l => ResolveTagVariables(l, tag)))
                        .Distinct()
                        .ToList()
                )
        );

    /// <summary>
    /// Précise si une classe doit être incluse dans cette config.
    /// </summary>
    /// <param name="classe">La classe.</param>
    /// <returns>Oui ou non.</returns>
    public virtual bool FilterClass(Class classe)
    {
        return true;
    }

    /// <summary>
    /// Précise si un endpoint doit être inclus dans cette config.
    /// </summary>
    /// <param name="endpoint">L'endpoint.</param>
    /// <returns>Oui ou non.</returns>
    public virtual bool FilterEndpoint(Endpoint endpoint)
    {
        return true;
    }

    public virtual IEnumerable<ClassDependency> GetClassDependencies(Class classe)
    {
        return GetProperties(classe)
            .GetClassDependencies(classe)
            .Concat(classe.Extends != null ? [new ClassDependency(classe.Extends, classe)] : []);
    }

    public virtual IEnumerable<ClassDependency> GetClassDependencies(Endpoint endpoint)
    {
        return GetParams(endpoint).Concat([GetReturns(endpoint)!]).Where(p => p != null).GetClassDependencies();
    }

    public virtual IEnumerable<IProperty> GetExtendedProperties(Class? classe)
    {
        return classe?.ExtendedProperties.Where(c => c.Tags == null || c.Tags.Intersect(Tags).Any()) ?? [];
    }

    /// <summary>
    /// Récupère les implémentations de l'annotation pour la config.
    /// </summary>
    /// <param name="annotation">Annotation.</param>
    /// <param name="tag">Nom du tag.</param>
    /// <returns>Implémentations.</returns>
    public virtual IList<AnnotationImplementation> GetImplementation(Annotation? annotation, string tag)
    {
        return GetImplementation(annotation?.Implementations, tag) ?? [];
    }

    /// <summary>
    /// Récupère l'implémentation du domaine pour la config.
    /// </summary>
    /// <param name="domain">Décorateur.</param>
    /// <param name="tag">Nom du tag.</param>
    /// <returns>Implémentation.</returns>
    public virtual DomainImplementation? GetImplementation(Domain? domain, string tag)
    {
        return GetImplementation(domain?.Implementations, tag);
    }

    /// <summary>
    /// Récupère l'implémentation du domaine pour la config.
    /// </summary>
    /// <param name="domain">Décorateur.</param>
    /// <param name="tag">Nom du tag.</param>
    /// <returns>Implémentation.</returns>
    public virtual DomainImplementation? GetImplementation(DomainInstance? domain, string tag)
    {
        return GetImplementation(domain?.Implementations, tag);
    }

    /// <summary>
    /// Récupère les implémentations du décorateur pour la config.
    /// </summary>
    /// <param name="decorator">Décorateur.</param>
    /// <param name="tag">Nom du tag.</param>
    /// <returns>Implémentation.</returns>
    public virtual IList<DecoratorImplementation> GetImplementation(Decorator? decorator, string tag)
    {
        return GetImplementation(decorator?.Implementations, tag) ?? [];
    }

    /// <summary>
    /// Récupère l'implémentation du convertisseur pour la config.
    /// </summary>
    /// <param name="converter">Convertisseur.</param>
    /// <param name="tag">Nom du tag.</param>
    /// <returns>Implémentation.</returns>
    public virtual ConverterImplementation? GetImplementation(Converter? converter, string tag)
    {
        return GetImplementation(converter?.Implementations, tag);
    }

    public virtual IEnumerable<IProperty> GetParams(Endpoint? endpoint)
    {
        return endpoint?.Params.Where(c =>
            c.ParamLocation == ParamLocation.Route || c.Tags == null || c.Tags.Intersect(Tags).Any()
        )
            ?? [];
    }

    public virtual IEnumerable<IProperty> GetProperties(Class? classe)
    {
        return classe?.Properties.Where(c => c.Tags == null || c.Tags.Intersect(Tags).Any()) ?? [];
    }

    public virtual IProperty? GetReturns(Endpoint? endpoint)
    {
        return
            endpoint?.Returns != null && (endpoint.Returns.Tags == null || endpoint.Returns.Tags.Intersect(Tags).Any())
            ? endpoint.Returns
            : null;
    }

    /// <summary>
    /// Initialise les variables globales, et par tag manquantes.
    /// </summary>
    /// <param name="app">Valeur de la variable 'app'.</param>
    /// <param name="number">Numéro du générateur.</param>
    /// <param name="logger">Logger.</param>
    public virtual void InitVariables(string app, int number, ILogger? logger = null)
    {
        if (Language.Count == 0 && DefaultLanguage != null)
        {
            Language.Add(DefaultLanguage);
        }

        if (!Variables.ContainsKey("app"))
        {
            Variables["app"] = app;
        }

        Variables["name"] = Name;

        // Si on a défini au moins une variable par tag, alors on s'assure qu'elle est définie pour tous les tags (et on y met "" si ce n'est pas une variable globale).
        if (TagVariableNames.Any())
        {
            foreach (var tag in Tags.Where(tag => !TagVariables.ContainsKey(tag)))
            {
                TagVariables[tag] = new Dictionary<string, string>();
            }

            foreach (var variables in TagVariables.Values)
            {
                foreach (var varName in TagVariableNames.Where(varName => !variables.ContainsKey(varName)))
                {
                    Variables.TryGetValue(varName, out var globalVariable);
                    variables[varName] = globalVariable ?? string.Empty;
                }
            }
        }

        var hasMissingVar = false;
        foreach (var property in GetType().GetProperties().Where(p => p.PropertyType == typeof(string) && p.CanWrite))
        {
            var value = (string?)property.GetValue(this);
            if (value != null)
            {
                value = ResolveGlobalVariables(value);
                property.SetValue(this, value);

                foreach (var match in Regex.Matches(value, @"\{([$a-zA-Z0-9_-]+)(:\w+)?\}").Cast<Match>())
                {
                    var varName = match.Groups[1].Value;
                    if (TemplateAttributes.TryGetValue(property.Name, out var ta) && ta.Contains(varName))
                    {
                        continue;
                    }

                    if (varName == "module" || varName == "lang" || varName == "fileName")
                    {
                        var supportedProperties = varName switch
                        {
                            "module" => [.. PropertiesWithModuleVariableSupport, nameof(RootModule)],
                            "lang" => PropertiesWithLangVariableSupport,
                            "fileName" => PropertiesWithFileNameVariableSupport,
                            _ => null!,
                        };

                        if (!supportedProperties.Contains(property.Name))
                        {
                            hasMissingVar = true;
                            logger?.LogWarning(CoreMessage.UnsupportedPropertyVariable, Name, property.Name, varName);
                        }

                        continue;
                    }

                    var hasTagSupport = PropertiesWithTagVariableSupport.Contains(property.Name);

                    if (!hasTagSupport)
                    {
                        hasMissingVar = true;
                        logger?.LogWarning(CoreMessage.UndefinedGlobalVariable, Name, property.Name, varName);
                    }
                    else if (!TagVariableNames.Contains(varName))
                    {
                        hasMissingVar = true;
                        logger?.LogWarning(CoreMessage.UndefinedConfigVariable, Name, property.Name, varName);
                    }
                }
            }
        }

        foreach (var tagVariables in TagVariables.Values)
        {
            foreach (var tagVarName in tagVariables.Keys)
            {
                foreach (var varName in GlobalVariableNames)
                {
                    tagVariables[tagVarName] = ReplaceVariable(tagVariables[tagVarName], varName, Variables[varName]);
                }
            }
        }

        if (hasMissingVar)
        {
            logger?.LogWarning(string.Empty);
        }
    }

    /// <summary>
    /// Résout toutes les variables pour une valeur donnée.
    /// </summary>
    /// <param name="value">Valeur.</param>
    /// <param name="tag">Tag.</param>
    /// <param name="module">Module.</param>
    /// <param name="lang">Lang.</param>
    /// <returns>La valeur avec les variables résolues.</returns>
    public virtual string ResolveVariables(string value, string? tag = null, string? module = null, string? lang = null)
    {
        var result = value;

        if (tag != null)
        {
            result = ResolveTagVariables(result, tag);
        }

        if (module != null)
        {
            result = ReplaceVariable(result, "module", module);
        }

        if (lang != null)
        {
            result = ReplaceVariable(result, "lang", lang);
        }

        return result;
    }

    internal IEnumerable<ModelError> CheckDomainImplementations(IEnumerable<ModelFile> files)
    {
        var handledFiles = files.Where(file => Tags.Intersect(file.AllTags.Except(ExcludedTags)).Any());

        if (Language.Count > 0)
        {
            foreach (
                var t in handledFiles
                    .SelectMany(f => f.Properties)
                    .Where(p =>
                        (p.Class?.IsPersistent ?? false)
                        && (p.Class != null && FilterClass(p.Class) || p.Endpoint != null && FilterEndpoint(p.Endpoint))
                    )
                    .SelectMany(p => p.Parent.Tags.Intersect(Tags).Except(ExcludedTags).Select(tag => (p.Domain, tag)))
                    .Where(t => t.Domain != null && GetImplementation(t.Domain, t.tag) == null)
                    .Distinct()
            )
            {
                yield return ModelError.Error(
                    ErrorType.TMD6003,
                    [
                        Name,
                        t.Domain.ToString(),
                        string.Join(", ", Language.Select(l => $"'{ResolveTagVariables(l, t.tag)}'")),
                    ],
                    t.Domain
                );
            }
        }
    }

    internal void OnFileChanged()
    {
        _classes = null;
        _endpoints = null;
    }

    internal string ResolveGlobalVariables(string input)
    {
        foreach (var varName in GlobalVariableNames)
        {
            input = ReplaceVariable(input, varName, Variables[varName]);
        }

        return input;
    }

    /// <summary>
    /// Résout les variables de tag dans une chaîne de caractère.
    /// </summary>
    /// <param name="value">Chaîne de caractères.</param>
    /// <param name="tag">Nom du tag.</param>
    /// <returns>Value avec les variables remplacées..</returns>
    protected internal virtual string ResolveTagVariables(string value, string tag)
    {
        if (TagVariables.TryGetValue(tag, out var tagVariables))
        {
            foreach (var (varName, varValue) in tagVariables)
            {
                value = ReplaceVariable(value, varName, varValue);
            }
        }

        return value;
    }

    private static string ReplaceVariable(string value, string varName, string varValue)
    {
        string MatchEvaluator(Match m) => varValue.Transform(m.Value.Trim('{', '}'));
        return Regex.Replace(value, $"\\{{{Regex.Escape(varName)}(:\\w+)*\\}}", MatchEvaluator);
    }

    /// <summary>
    /// Pour un dictionnaire d'implémentations, retourne la première valeur qui match avec un langages
    /// </summary>
    /// <typeparam name="T">Type d'implémentation</typeparam>
    /// <param name="implementations">Dictionnaire de toutes les implémentations</param>
    /// <param name="tag">Nom du tag.</param>
    /// <returns>L'implémentation sélectionnée si elle existe</returns>
    private T? GetImplementation<T>(IDictionary<string, T>? implementations, string tag)
    {
        foreach (var language in Language)
        {
            var resolvedLanguage = ResolveTagVariables(language, tag);

            if (implementations?.ContainsKey(resolvedLanguage) ?? false)
            {
                return implementations[resolvedLanguage];
            }
        }

        return default;
    }
}
