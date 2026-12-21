using Microsoft.Extensions.Logging.Abstractions;
using TopModel.Core.FileModel;
using TopModel.Core.Loaders;
using TopModel.Utils;

namespace TopModel.Core.Tests;

public static class TestResolver
{
    public static readonly FileChecker FileChecker = new();

    public static async Task<Resolution> ResolveModel(string model, CancellationToken cancellationToken = default)
    {
        var root = Path.Combine(Path.GetTempPath(), $"topmodel-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, "model.tmd");
        try
        {
            await File.WriteAllTextAsync(path, model, cancellationToken);
            var config = FileChecker.DeserializeConfig("app: Test").Init(root);
            var reporter = new Reporter();
            var propertyLoader = new PropertyLoader(FileChecker);
            var loader = new ModelFileLoader(
                NullLogger<ModelFileLoader>.Instance,
                new AnnotationLoader(FileChecker),
                new ClassLoader(FileChecker, propertyLoader),
                new DataFlowLoader(),
                FileChecker,
                new DecoratorLoader(FileChecker, propertyLoader),
                new ConverterLoader(FileChecker),
                new EndpointLoader(FileChecker, propertyLoader),
                new DomainLoader(FileChecker),
                reporter
            );
            using var store = new ModelStore(
                loader,
                NullLogger<ModelStore>.Instance,
                config,
                [],
                new TranslationStore(config),
                reporter
            );
            await store.LoadFromConfig(ct: cancellationToken);

            Assert.IsTrue(reporter.WasCalled, "Model resolution did not report its diagnostics.");
            return new Resolution(store.Files.Single(), reporter.Errors);
        }
        finally
        {
            File.Delete(path);
            Directory.Delete(root);
        }
    }

    private sealed class Reporter : IModelReporter
    {
        public bool WasCalled { get; private set; }

        public IReadOnlyList<ModelError> Errors { get; private set; } = [];

        /// <inheritdoc cref="IModelReporter.RegisterChange" />
        public void RegisterChange() { }

        /// <inheritdoc cref="IModelReporter.RegisterErrors" />
        public void RegisterErrors(IDictionary<ModelFile, IEnumerable<ModelError>> errors)
        {
            WasCalled = true;
            Errors = errors.Values.SelectMany(e => e).ToArray();
        }

        /// <inheritdoc cref="IModelReporter.Report" />
        public void Report(bool refresh = false) { }
    }

    public sealed record Resolution(ModelFile File, IReadOnlyList<ModelError> Errors)
    {
        public void AssertErrors(params ErrorType[] expected)
        {
            Assert.AreSequenceEqual(
                expected,
                Errors.Where(e => e.IsError).Select(e => e.ErrorType).ToArray(),
                SequenceOrder.InAnyOrder,
                string.Join(Environment.NewLine, Errors.Select(e => e.ToString()))
            );
        }
    }
}
