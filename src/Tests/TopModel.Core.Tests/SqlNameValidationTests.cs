using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using TopModel.Core.FileModel;
using TopModel.Core.Loaders;
using TopModel.Utils;

namespace TopModel.Core.Tests;

[TestClass]
public class SqlNameValidationTests
{
    private const string Target = """
        ---
        class:
          name: Target
          trigram: TGT
          comment: Target
          properties:
            - name: Code
              domain: DO_CODE
              primaryKey: true
              comment: Code
        """;

    private static readonly FileChecker Checker = new();

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(true, 1)]
    [DataRow(false, 0)]
    public async Task Aliases_OnlyCompareLocalColumnNamesInPersistentClasses(bool persistent, int expectedErrors)
    {
        var errors = await LoadModel(
            Target +
            $$"""

            ---
            class:
              name: Example
              comment: Example
              properties:
                - name: Key
                  domain: DO_CODE
                  primaryKey: {{persistent.ToString().ToLowerInvariant()}}
                  comment: Key
                - alias:
                    class: Target
                    include: Code
                  name: TargetCode
                  primaryKey: false
                - alias:
                    class: Target
                    include: Code
                  name: Code
                  trigram: Target
                  primaryKey: false
            """
        );

        Assert.AreEqual(expectedErrors, errors.Length);
        if (persistent)
        {
            StringAssert.Contains(errors.Single().Message, "TARGET_CODE");
        }
    }

    [TestMethod]
    [DataRow("Related", 1)]
    [DataRow("Different", 0)]
    public async Task Associations_CompareResolvedSqlNamesIncludingRoles(string role, int expectedErrors)
    {
        var errors = await LoadModel(
            Target +
            $$"""

            ---
            class:
              name: Example
              comment: Example
              properties:
                - name: Key
                  domain: DO_CODE
                  primaryKey: true
                  comment: Key
                - name: CodeRelated
                  trigram: TGT
                  domain: DO_CODE
                  comment: Code
                - association: Target
                  role: {{role}}
                  comment: Target
            """
        );

        Assert.AreEqual(expectedErrors, errors.Length);
        if (expectedErrors > 0)
        {
            StringAssert.Contains(errors.Single().Message, "TGT_CODE_RELATED");
        }
    }

    [TestMethod]
    public async Task Decorators_ReportCollisionOnReceivingClassReference()
    {
        var errors = await LoadModel(
            """
            ---
            decorator:
              name: ExternalIdentifier
              description: External identifier
              properties:
                - name: ExternalId
                  domain: DO_CODE
                  comment: External identifier
            ---
            class:
              name: Example
              comment: Example
              decorators:
                - ExternalIdentifier
              properties:
                - name: Key
                  domain: DO_CODE
                  primaryKey: true
                  comment: Key
                - name: Id
                  trigram: External
                  domain: DO_CODE
                  comment: Identifier
            """
        );

        var error = errors.Single();
        Assert.AreEqual("Example", error.Class?.Name.Value);
        Assert.AreEqual("ExternalIdentifier", error.Location?.Value);
        StringAssert.Contains(error.Message, "EXTERNAL_ID");
    }

    [TestMethod]
    [DataRow(true, 1)]
    [DataRow(false, 0)]
    public async Task DuplicateSqlNames_OnlyRejectPersistentClasses(bool persistent, int expectedErrors)
    {
        var errors = await LoadModel(
            $$"""
            ---
            class:
              name: Example
              comment: Example
              properties:
                - name: Key
                  domain: DO_CODE
                  primaryKey: {{persistent.ToString().ToLowerInvariant()}}
                  comment: Key
                - name: ExternalId
                  domain: DO_CODE
                  comment: External identifier
                - name: Id
                  trigram: External
                  domain: DO_CODE
                  comment: Identifier
            """
        );

        Assert.AreEqual(expectedErrors, errors.Length);
        if (persistent)
        {
            var error = errors.Single();
            Assert.IsTrue(error.IsError);
            Assert.AreEqual("Example", error.Class?.Name.Value);
            Assert.IsNotNull(error.Location);
            StringAssert.Contains(error.Message, "ExternalId");
            StringAssert.Contains(error.Message, "Id");
            StringAssert.Contains(error.Message, "EXTERNAL_ID");
        }
    }

    [TestMethod]
    [DataRow("joined-tables", 0)]
    [DataRow("distinct-tables", 1)]
    [DataRow("single-table", 1)]
    public async Task Inheritance_OnlyCompareColumnsInTheSameTable(string strategy, int expectedErrors)
    {
        var errors = await LoadModel(
            $$"""
            ---
            class:
              name: Parent
              comment: Parent
              inheritanceStrategy: {{strategy}}
              properties:
                - name: Key
                  domain: DO_CODE
                  primaryKey: true
                  comment: Key
                - name: ExternalId
                  domain: DO_CODE
                  comment: External identifier
            ---
            class:
              name: Child
              comment: Child
              extends: Parent
              properties:
                - name: Id
                  trigram: External
                  domain: DO_CODE
                  comment: Identifier
            """
        );

        Assert.AreEqual(expectedErrors, errors.Length);
        if (expectedErrors > 0)
        {
            Assert.AreEqual("Child", errors.Single().Class?.Name.Value);
        }
    }

    [TestMethod]
    [DataRow("Missing", ErrorType.TMD0002)]
    [DataRow("Target", ErrorType.TMD9002)]
    public async Task InvalidAssociations_KeepOriginalDiagnostic(string target, ErrorType expectedError)
    {
        var errors = await LoadModel(
            $$"""
            ---
            class:
              name: Target
              comment: Target without a primary key
              properties:
                - name: Label
                  domain: DO_CODE
                  comment: Label
            ---
            class:
              name: Example
              comment: Example
              properties:
                - name: Key
                  domain: DO_CODE
                  primaryKey: true
                  comment: Key
                - association: {{target}}
                  role: Related
                  comment: Target
            """,
            expectedError
        );

        Assert.AreEqual(expectedError, errors.Single().ErrorType);
    }

    [TestMethod]
    [DataRow(true, 1)]
    [DataRow(false, 0)]
    public async Task ReverseAssociations_OnlyCompareLocalForeignKeyColumns(bool multiple, int expectedErrors)
    {
        var uniqueIndex = multiple ? string.Empty : "  unique:\n    - [TargetCode]";
        var errors = await LoadModel(
            $$"""
            ---
            class:
              name: Source
              trigram: SRC
              comment: Source
              properties:
                - name: Key
                  domain: DO_CODE
                  primaryKey: true
                  comment: Key
                - association: Target
                  multiple: {{multiple.ToString().ToLowerInvariant()}}
                  withReverse: true
                  comment: Target
            {{uniqueIndex}}
            ---
            class:
              name: Target
              trigram: TGT
              comment: Target
              properties:
                - name: Code
                  domain: DO_CODE
                  primaryKey: true
                  comment: Code
                - name: Key
                  trigram: SRC
                  domain: DO_CODE
                  comment: Source key
            """
        );

        Assert.AreEqual(expectedErrors, errors.Length);
        if (expectedErrors > 0)
        {
            StringAssert.Contains(errors.Single().Message, "SRC_KEY");
        }
    }

    private async Task<ModelError[]> LoadModel(string declarations, ErrorType expectedError = ErrorType.TMD3027)
    {
        var directory = Directory.CreateTempSubdirectory("topmodel-sql-names-");
        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(directory.FullName, "Model.tmd"),
                """
                ---
                module: Test
                tags: []
                ---
                domain:
                  name: DO_CODE
                  label: Code
                  asDomains:
                    list: DO_LIST
                ---
                domain:
                  name: DO_LIST
                  label: List

                """ + declarations,
                TestContext.CancellationToken
            );
            var config = Checker.DeserializeConfig("app: Test");
            config.Init(directory.FullName);
            var reporter = new ErrorReporter();
            using var services = new ServiceCollection()
                .AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance)
                .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
                .AddModelFileLoader(Checker)
                .AddModelStore(config)
                .AddSingleton<IModelReporter>(reporter)
                .BuildServiceProvider();
            var store = services.GetRequiredService<ModelStore>();
            store.DisableLockfile = true;
            bool? resolutionFailed = null;
            store.OnResolve += failed => resolutionFailed = failed;

            await store.LoadFromConfig(ct: TestContext.CancellationToken);

            Assert.HasCount(1, store.Files);
            Assert.IsNotNull(resolutionFailed);
            Assert.AreEqual(reporter.Errors.Any(e => e.IsError), resolutionFailed.Value);
            Assert.IsTrue(
                reporter.Errors.All(e => e.ErrorType == expectedError),
                string.Join(Environment.NewLine, reporter.Errors.Select(e => e.ToString()))
            );
            return reporter.Errors;
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed class ErrorReporter : IModelReporter
    {
        public ModelError[] Errors { get; private set; } = [];

        void IModelReporter.RegisterChange() { }

        void IModelReporter.RegisterErrors(IDictionary<ModelFile, IEnumerable<ModelError>> errors)
        {
            Errors = errors.Values.SelectMany(e => e).ToArray();
        }

        void IModelReporter.Report(bool refresh) { }
    }
}
