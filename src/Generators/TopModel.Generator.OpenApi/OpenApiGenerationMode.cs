namespace TopModel.Generator.OpenApi;

/// <summary>
/// Mode de découpage du fichier de spécification OpenAPI généré.
/// </summary>
public enum OpenApiGenerationMode
{
    /// <summary>
    /// Un unique fichier global regroupant tous les endpoints.
    /// </summary>
    All,

    /// <summary>
    /// Un fichier par module.
    /// </summary>
    Module,

    /// <summary>
    /// Un fichier par fichier de modèle.
    /// </summary>
    File,
}
