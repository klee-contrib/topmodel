using Microsoft.Extensions.Logging;
using TopModel.Core.FileModel;
using TopModel.Generator.Core;
using TopModel.Utils;

namespace TopModel.Generator.OpenApi;

/// <summary>
/// Paramètres pour la génération de la spécification OpenAPI.
/// </summary>
public class OpenApiConfig : GeneratorConfigBase
{
    public override string? DefaultLanguage => "openapi";

    /// <summary>
    /// Titre de la spécification.
    /// </summary>
    public virtual string InfoTitle { get; set; } = "{app} API";

    /// <summary>
    /// Version de la spécification.
    /// </summary>
    public virtual string InfoVersion { get; set; } = "1.0.0";

    /// <summary>
    /// Chemin de génération du fichier de spécification, relatif au répertoire de génération. La finesse de génération est déduite des variables présentes : un fichier par fichier de modèle si <c>{fileName}</c> est présent, un fichier par module si <c>{module}</c> est présent, un unique fichier global sinon.
    /// </summary>
    public virtual string SpecFilePath { get; set; } = "openapi.yaml";

    public override string[] PropertiesWithModuleVariableSupport =>
        [
            .. base.PropertiesWithModuleVariableSupport,
            nameof(SpecFilePath),
            nameof(InfoTitle),
        ];

    public override string[] PropertiesWithFileNameVariableSupport =>
        [
            .. base.PropertiesWithFileNameVariableSupport,
            nameof(SpecFilePath),
            nameof(InfoTitle),
        ];

    public override string[] PropertiesWithTagVariableSupport =>
        [
            .. base.PropertiesWithTagVariableSupport,
            nameof(SpecFilePath),
            nameof(InfoTitle),
        ];

    /// <summary>
    /// Mode de découpage de la spécification, déduit de <see cref="SpecFilePath"/>.
    /// </summary>
    public virtual OpenApiGenerationMode SpecMode => GetGenerationMode(SpecFilePath);

    /// <summary>
    /// Déduit le mode de découpage à partir d'un chemin de fichier configuré.
    /// </summary>
    /// <param name="filePath">Chemin configuré.</param>
    public static OpenApiGenerationMode GetGenerationMode(string filePath)
    {
        return filePath.Contains("{fileName}")
            ? OpenApiGenerationMode.File
            : filePath.Contains("{module}")
                ? OpenApiGenerationMode.Module
                : OpenApiGenerationMode.All;
    }

    /// <summary>
    /// Récupère le chemin de génération du fichier de spécification.
    /// </summary>
    /// <param name="tag">Tag courant.</param>
    /// <param name="file">Fichier de modèle (utilisé pour résoudre <c>{module}</c> et <c>{fileName}</c>).</param>
    public virtual string GetSpecFilePath(string tag, ModelFile? file = null)
    {
        return Path.Combine(
            OutputDirectory,
            ResolveSpecFilePath(
                SpecFilePath,
                tag,
                file?.Namespace.ModulePathKebab,
                file?.Name.Split('/')[^1].ToKebabCase()
            )
        ).Replace('\\', '/');
    }

    /// <summary>
    /// Initialise les variables, en ajoutant le repli "sql" au langage de la configuration pour le mapping des types.
    /// </summary>
    /// <inheritdoc cref="GeneratorConfigBase.InitVariables" />
    public override void InitVariables(string app, int number, ILogger? logger = null)
    {
        base.InitVariables(app, number, logger);

        // Si aucun domaine n'a d'implémentation "openapi", on se replie sur l'implémentation "sql" pour le mapping des types.
        if (!Language.Contains("sql"))
        {
            Language.Add("sql");
        }
    }

    /// <summary>
    /// Résout un chemin de spécification en appliquant les variables de tag, module et fichier.
    /// </summary>
    protected virtual string ResolveSpecFilePath(string pattern, string tag, string? module, string? fileName)
    {
        return ResolveVariables(pattern, tag: tag, module: module ?? string.Empty)
            .Replace("{fileName}", fileName ?? string.Empty)
            .Replace('\\', '/');
    }
}
