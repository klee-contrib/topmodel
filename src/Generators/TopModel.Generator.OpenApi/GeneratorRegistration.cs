namespace TopModel.Generator.OpenApi;

using Microsoft.Extensions.DependencyInjection;
using TopModel.Generator.Core;
using static TopModel.Utils.ModelUtils;

/// <summary>
/// Enregistrement des générateurs du module OpenAPI.
/// </summary>
public class GeneratorRegistration : IGeneratorRegistration<OpenApiConfig>
{
    /// <inheritdoc cref="IGeneratorRegistration{T}.Register" />
    public void Register(IServiceCollection services, OpenApiConfig config, int number)
    {
        TrimSlashes(config, c => c.SpecFilePath);

        services.AddGenerator<OpenApiSpecGenerator, OpenApiConfig>(config, number);
    }
}
