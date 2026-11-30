using Microsoft.Extensions.DependencyInjection;
using TopModel.Generator.Core;
using static TopModel.Utils.ModelUtils;

namespace TopModel.Generator.Csharp;

public class GeneratorRegistration : IGeneratorRegistration<CsharpConfig>
{
    /// <inheritdoc cref="IGeneratorRegistration{T}.Register" />
    public void Register(IServiceCollection services, CsharpConfig config, int number)
    {
        TrimSlashes(config, c => c.ApiFilePath);
        TrimSlashes(config, c => c.ApiRootPath);
        TrimSlashes(config, c => c.DbContextPath);
        TrimSlashes(config, c => c.ReferenceAccessorsImplementationPath);
        TrimSlashes(config, c => c.ReferenceAccessorsInterfacePath);
        TrimSlashes(config, c => c.NonPersistentModelPath);
        TrimSlashes(config, c => c.PersistentModelPath);
        TrimSlashes(config, c => c.ReferencesModelPath);
        TrimSlashes(config, c => c.ReferencesInterfacePath);
        TrimSlashes(config, c => c.ResourcesResxPath);

        if (
            (config.ReferencesInterfaceName != null || config.ReferencesInterfacePath != null)
            && (
                string.IsNullOrWhiteSpace(config.ReferencesInterfaceName)
                || string.IsNullOrWhiteSpace(config.ReferencesInterfacePath)
            )
        )
        {
            throw new InvalidOperationException(
                "referencesInterfaceName et referencesInterfacePath doivent être renseignés ensemble et non vides."
            );
        }

        config.ReferenceAccessorsImplementationPath ??= Path.Combine(config.DbContextPath ?? string.Empty, "Reference");

        if (config.Kinetix != KinetixMode.None && config.DbContextPath == null)
        {
            config.EnumCols = true;
        }

        services.AddGenerator<CSharpClassGenerator, CsharpConfig>(config, number);
        services.AddGenerator<MapperGenerator, CsharpConfig>(config, number);

        if (config.DbContextPath != null)
        {
            services.AddGenerator<DbContextGenerator, CsharpConfig>(config, number);

            if (config.UseEFMigrations && (config.PersistedPropertiesResources || config.PersistedReferencesResources))
            {
                services.AddGenerator<DbContextResourcesGenerator, CsharpConfig>(config, number);
            }
        }

        if (config.Kinetix != KinetixMode.None && config.ReferenceAccessorsInterfacePath != null)
        {
            services.AddGenerator<ReferenceAccessorGenerator, CsharpConfig>(config, number);
        }

        if (config.ApiGeneration != null)
        {
            if (config.ApiGeneration != nameof(ApiGenerationMode.Client))
            {
                services.AddGenerator<CSharpApiServerGenerator, CsharpConfig>(config, number);
            }

            if (config.ApiGeneration != nameof(ApiGenerationMode.Server))
            {
                services.AddGenerator<CSharpApiClientGenerator, CsharpConfig>(config, number);
            }
        }

        if (config.DataFlowsPath != null)
        {
            services.AddGenerator<DataFlowGenerator, CsharpConfig>(config, number);
        }

        if (config.ResourcesResxPath != null)
        {
            services.AddGenerator<ResxGenerator, CsharpConfig>(config, number);
        }
    }
}
