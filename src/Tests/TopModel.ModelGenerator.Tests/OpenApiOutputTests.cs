using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using TopModel.ModelGenerator.OpenApi;
using TopModel.Utils;

namespace TopModel.ModelGenerator.Tests;

/// <summary>
/// Tests portant sur le fichier de spécification OpenAPI généré par le générateur OpenApi de modgen
/// (<c>tests/output/openapi/openapi.yaml</c>).
/// </summary>
[TestClass]
public class OpenApiOutputTests
{
    /// <summary>
    /// Valide le fichier OpenAPI de sortie à l'aide du validateur Microsoft.OpenApi.
    /// </summary>
    [TestMethod]
    public void OutputOpenApiFileIsValid()
    {
        var document = ParseOpenApiFile();

        var errors = document.Validate(ValidationRuleSet.GetDefaultRuleSet()).ToList();

        Assert.AreEqual(
            0,
            errors.Count,
            "Le fichier OpenAPI généré contient des erreurs de validation : "
                + string.Join(" ; ", errors.Select(e => e.Message))
        );
    }

    /// <summary>
    /// Regénère un modèle TopModel (.tmd) depuis le fichier OpenAPI de sortie pour vérifier la boucle
    /// modèle -&gt; OpenAPI -&gt; modèle.
    /// </summary>
    [TestMethod]
    public async Task RegenerateModelFromOutputOpenApiFile()
    {
        var writerProvider = new CapturingFileWriterProvider();

        var config = new OpenApiConfig
        {
            Module = "Restaurant",
            Source = "openapi.yaml",
            Domains =
            {
                new DomainMapping { Type = "int32", Domain = "DO_ID" },
                new DomainMapping { Type = "number", Domain = "DO_PRIX" },
                new DomainMapping { Type = "date-time", Domain = "DO_DATE_HEURE" },
                new DomainMapping { Type = "Boolean", Domain = "DO_BOOLEEN" },
                new DomainMapping { Type = "binary", Domain = "DO_FICHIER" },
                new DomainMapping { Type = "String", Domain = "DO_LIBELLE" },
            },
        };

        var generator = new OpenApiTmdGenerator(NullLogger<OpenApiTmdGenerator>.Instance, config, writerProvider)
        {
            DirectoryName = AppContext.BaseDirectory.TrimEnd('\\', '/'),
            ModelRoot = AppContext.BaseDirectory.Replace('\\', '/').TrimEnd('/'),
            Language = "fr",
            Number = 1,
        };

        var files = await generator.Generate(new LoggingScope(1, "white"), CancellationToken.None);

        Assert.IsTrue(files.Count > 1, "La boucle OpenAPI -&gt; TMD n'a généré aucun fichier.");

        var modelFile = writerProvider.Files.Keys.Single(k => Path.GetFileName(k) == "Model.tmd");
        var modelContent = writerProvider.Files[modelFile];

        // Les classes DTO du modèle sont regénérées.
        StringAssert.Contains(modelContent, "name: ClientWrite");
        StringAssert.Contains(modelContent, "name: ClientRead");
        StringAssert.Contains(modelContent, "name: CommandeRead");
        StringAssert.Contains(modelContent, "name: PlatRead");
        StringAssert.Contains(modelContent, "name: RestaurantRead");

        // Les domaines sont retrouvés via le mapping des types OpenAPI.
        StringAssert.Contains(modelContent, "domain: DO_ID");
        StringAssert.Contains(modelContent, "domain: DO_DATE_HEURE");
        StringAssert.Contains(modelContent, "domain: DO_BOOLEEN");

        // Les endpoints sont regénérés dans les fichiers par tag.
        var endpointsContent = string.Join(
            Environment.NewLine,
            writerProvider.Files.Where(f => Path.GetFileName(f.Key) != "Model.tmd").Select(f => f.Value)
        );
        StringAssert.Contains(endpointsContent, "name: AddClient");
        StringAssert.Contains(endpointsContent, "name: GetClients");
        StringAssert.Contains(endpointsContent, "method: POST");
        StringAssert.Contains(endpointsContent, "route: api/restaurants/clients");
    }

    private static OpenApiDocument ParseOpenApiFile()
    {
        var settings = new OpenApiReaderSettings { LeaveStreamOpen = false };
        settings.AddYamlReader();

        var result = OpenApiDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "openapi.yaml")), "yaml", settings);

        Assert.IsNotNull(
            result.Document,
            "Impossible de parser openapi.yaml : "
                + string.Join(" ; ", (result.Diagnostic?.Errors ?? []).Select(e => e.Message))
        );

        return result.Document;
    }

    private sealed class CapturingFileWriterProvider : IFileWriterProvider
    {
        public IDictionary<string, string> Files { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <inheritdoc cref="IFileWriterProvider.OpenFileWriter" />
        public IFileWriter OpenFileWriter(string fileName, ILogger logger, FileWriterOptions options)
            => new CapturingFileWriter(this, fileName, options);

        private sealed class CapturingFileWriter(
            CapturingFileWriterProvider provider,
            string fileName,
            FileWriterOptions options
        ) : IFileWriter
        {
            private readonly StringBuilder _sb = new();

            /// <inheritdoc />
            public string FileName => fileName;

            /// <inheritdoc />
            public string? Language => null;

            /// <inheritdoc />
            public FileWriterOptions Options => options;

            /// <inheritdoc cref="IAsyncDisposable.DisposeAsync" />
            public ValueTask DisposeAsync()
            {
                provider.Files[fileName] = _sb.ToString();
                return ValueTask.CompletedTask;
            }

            /// <inheritdoc cref="IFileWriter.Write" />
            public void Write(string? value) => _sb.Append(value);
        }
    }
}