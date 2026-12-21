using TopModel.Core.Model;
using TopModel.Utils;

namespace TopModel.Core.Tests;

[TestClass]
[DoNotParallelize]
public class DecoratorResolutionTests
{
    public TestContext TestContext { get; set; }

    [TestMethod]
    [DataRow("[A, C]")]
    [DataRow("[C, A]")]
    [DataRow("[C, C]")]
    public async Task ExplicitDuplicate_ReportsErrorRegardlessOfOrder(string decorators)
    {
        var result = await TestResolver.ResolveModel(
            Diamond(first: null, second: null, "default", decorators),
            TestContext.CancellationToken
        );

        result.AssertErrors(ErrorType.TMD5001);
        Assert.AreEqual("Sample", result.Errors.Single(e => e.IsError).Class?.Name.Value);
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, true)]
    public async Task ExtendsConflict_ConsidersAllResolvedDecoratorsAndDeduplicatesShared(bool addOther, bool conflict)
    {
        var result = await TestResolver.ResolveModel(
            $$"""
            ---
            module: Test
            tags: []
            ---
            decorator:
              name: Shared
              description: Shared
              java:
                - extends: Base
            ---
            decorator:
              name: A
              description: A
              decorators: [Shared]
            ---
            decorator:
              name: B
              description: B
              decorators: [Shared]
            ---
            decorator:
              name: Other
              description: Other
              java:
                - extends: OtherBase
            ---
            class:
              name: Sample
              comment: Sample
              properties: []
              decorators: {{(addOther ? "[A, B, Other]" : "[A, B]")}}
            """,
            TestContext.CancellationToken
        );

        result.AssertErrors(conflict ? [ErrorType.TMD5002] : []);
        if (conflict)
        {
            Assert.AreSame(result.File.Classes.Single(), result.Errors.Single(e => e.IsError).Class);
        }
    }

    [TestMethod]
    public async Task GlobalAndLocalProperties_AreCopiedInDecoratorOrder()
    {
        var result = await TestResolver.ResolveModel(
            """
            ---
            module: Test
            tags: []
            ---
            domain:
              name: TEXT
            ---
            decorator:
              name: Global
              description: Global
              global: true
              properties:
                - name: GlobalProperty
                  domain: TEXT
                  comment: Global property
            ---
            decorator:
              name: Local
              description: Local
              properties:
                - name: LocalProperty
                  domain: TEXT
                  comment: Local property
            ---
            class:
              name: Sample
              comment: Sample
              properties: []
              decorators: [Local]
            """,
            TestContext.CancellationToken
        );

        result.AssertErrors();
        var properties = result.File.Classes.Single().Properties.ToArray();
        Assert.AreSequenceEqual(["GlobalProperty", "LocalProperty"], properties.Select(p => p.Name).ToArray());
        Assert.AreSame(
            result.File.Decorators.Single(d => d.Name.Value == "Global").Properties.Single(),
            properties[0].SourceProperty
        );
        Assert.AreSame(
            result.File.Decorators.Single(d => d.Name.Value == "Local").Properties.Single(),
            properties[1].SourceProperty
        );
    }

    [TestMethod]
    [DataRow("[Local]", "[]", "Global,Local", null)]
    [DataRow("[Local]", "[Global]", "Local", null)]
    [DataRow("[Excluding]", "[]", "Excluding", null)]
    [DataRow("[Shared]", "[]", "Global", ErrorType.TMD5001)]
    public async Task GlobalDecorator_IsAppliedBeforeLocalsAndRespectsExclusions(
        string decorators,
        string exclusions,
        string expected,
        ErrorType? error
    )
    {
        var result = await TestResolver.ResolveModel(
            $$"""
            ---
            module: Test
            tags: []
            ---
            decorator:
              name: Shared
              description: Shared
            ---
            decorator:
              name: Global
              description: Global
              global: true
              decorators: [Shared]
            ---
            decorator:
              name: Local
              description: Local
            ---
            decorator:
              name: Excluding
              description: Excluding
              excludedDecorators: [Global]
            ---
            class:
              name: Sample
              comment: Sample
              properties: []
              decorators: {{decorators}}
              excludedDecorators: {{exclusions}}
            """,
            TestContext.CancellationToken
        );

        result.AssertErrors(error is null ? [] : [error.Value]);
        var target = result.File.Classes.Single();
        Assert.AreSequenceEqual(expected.Split(','), target.Decorators.Select(d => d.Decorator.Name.Value).ToArray());
    }

    [TestMethod]
    [DataRow("[persisted]", "[non-persisted]", false)]
    [DataRow("[persisted]", "[]", true)]
    public async Task MultipleExtends_RejectsOverlappingConditions(string first, string second, bool conflict)
    {
        var result = await TestResolver.ResolveModel(
            $$"""
            ---
            module: Test
            tags: []
            ---
            decorator:
              name: Bases
              description: Bases
              java:
                - extends: First
                  when: {{first}}
                - extends: Second
                  when: {{second}}
            ---
            class:
              name: Sample
              comment: Sample
              properties: []
              decorators: [Bases]
            """,
            TestContext.CancellationToken
        );

        result.AssertErrors(conflict ? [ErrorType.TMD5002, ErrorType.TMD5002] : []);
    }

    [TestMethod]
    [DataRow("same", "same", "default", false)]
    [DataRow("one", "two", "default", true)]
    [DataRow(null, "default", "default", false)]
    [DataRow(null, "other", "default", true)]
    [DataRow("[one, two]", "[one, two]", "default", false)]
    [DataRow("[one, two]", "[two, one]", "default", true)]
    [DataRow("[one]", "one", "default", true)]
    [DataRow("\"{name}\"", "\"{name}\"", "default", true)]
    [DataRow("[one, \"{name}\"]", "[one, \"{name}\"]", "default", true)]
    [DataRow(null, null, "\"{name}\"", true)]
    public async Task SharedDecorator_ComparesLiteralParametersAndRejectsTemplates(
        string? first,
        string? second,
        string defaultValue,
        bool conflict
    )
    {
        var result = await TestResolver.ResolveModel(
            Diamond(first, second, defaultValue),
            TestContext.CancellationToken
        );
        var target = result.File.Classes.Single(c => c.Name.Value == "Sample");

        result.AssertErrors(conflict ? [ErrorType.TMD5006] : []);
        Assert.AreSequenceEqual(["A", "B"], target.Decorators.Select(d => d.Decorator.Name.Value).ToArray());
        var shared = target.Decorators.SelectMany(d => d.Decorator.Decorators).Select(d => d.Decorator).ToArray();
        Assert.HasCount(2, shared);
        Assert.AreSame(result.File.Decorators.Single(d => d.Name.Value == "C"), shared[0]);
        Assert.AreSame(shared[0], shared[1]);
        if (conflict)
        {
            Assert.AreSame(target, result.Errors.Single(e => e.IsError).Class);
        }
    }

    [TestMethod]
    public async Task SharedDecorator_PropertiesAreCopiedOnceToEachContainer()
    {
        var result = await TestResolver.ResolveModel(
            """
            ---
            module: Test
            tags: []
            ---
            domain:
              name: TEXT
            ---
            decorator:
              name: C
              description: Shared
              properties:
                - name: Shared
                  domain: TEXT
                  comment: Shared property
            ---
            decorator:
              name: A
              description: First
              decorators: [C]
            ---
            decorator:
              name: B
              description: Second
              decorators: [C]
            ---
            decorator:
              name: Combined
              description: Combined
              decorators: [A, B]
            ---
            class:
              name: Sample
              comment: Sample
              properties: []
              decorators: [A, B]
            ---
            endpoint:
              name: Search
              method: GET
              route: /search
              description: Search
              decorators: [A, B]
            """,
            TestContext.CancellationToken
        );

        result.AssertErrors();
        var source = result.File.Decorators.Single(d => d.Name.Value == "C").Properties.Single();
        var combined = result.File.Decorators.Single(d => d.Name.Value == "Combined").Properties.Single();
        var classe = result.File.Classes.Single().Properties.Single();
        var endpoint = result.File.Endpoints.Single().Params.Single();
        foreach (var property in new[] { combined, classe, endpoint })
        {
            Assert.AreEqual("Shared", property.Name);
            Assert.AreSame(source, property.SourceProperty);
        }
        Assert.AreSame(result.File.Classes.Single(), classe.Class);
        Assert.AreSame(result.File.Endpoints.Single(), endpoint.Endpoint);
        Assert.AreSame(result.File.Decorators.Single(d => d.Name.Value == "Combined"), combined.Decorator);
    }

    [TestMethod]
    public async Task SingleDecorator_AllowsTemplateParameter()
    {
        var result = await TestResolver.ResolveModel(
            Diamond("\"{name}\"", "\"{name}\"", "default", "[A]"),
            TestContext.CancellationToken
        );

        result.AssertErrors();
        var target = result.File.Classes.Single(c => c.Name.Value == "Sample");
        Assert.AreSequenceEqual(["A"], target.Decorators.Select(d => d.Decorator.Name.Value).ToArray());
    }

    [TestMethod]
    [DataRow("[class]", "", null)]
    [DataRow("[endpoint]", "", ErrorType.TMD5003)]
    [DataRow("[enum-class, endpoint]", "", ErrorType.TMD5003)]
    [DataRow("[enum-class, endpoint]", "enum: class", null)]
    [DataRow("[enum-class]", "enum: false", ErrorType.TMD5003)]
    [DataRow("[reference-class]", "reference: true", null)]
    [DataRow("[reference-class]", "", ErrorType.TMD5003)]
    public async Task Targets_AreCheckedAgainstClass(string targets, string classOption, ErrorType? error)
    {
        var result = await TestResolver.ResolveModel(
            $$"""
            ---
            module: Test
            tags: []
            ---
            domain:
              name: TEXT
            ---
            decorator:
              name: Restricted
              description: Restricted
              target: {{targets}}
            ---
            class:
              name: Sample
              comment: Sample
              properties:
                - name: Code
                  domain: TEXT
                  primaryKey: true
                  comment: Code
              values:
                One: { Code: one }
              {{classOption}}
              decorators: [Restricted]
            """,
            TestContext.CancellationToken
        );

        result.AssertErrors(error is null ? [] : [error.Value]);
        if (error is null)
        {
            Assert.AreEqual("Restricted", result.File.Classes.Single().Decorators.Single().Decorator.Name.Value);
        }
    }

    [TestMethod]
    [DataRow("[class, endpoint]", null)]
    [DataRow("[class]", ErrorType.TMD5003)]
    public async Task Targets_AreCheckedAgainstEndpoint(string targets, ErrorType? error)
    {
        var result = await TestResolver.ResolveModel(
            $$"""
            ---
            module: Test
            tags: []
            ---
            decorator:
              name: Restricted
              description: Restricted
              target: {{targets}}
            ---
            endpoint:
              name: Search
              method: GET
              route: /search
              description: Search
              decorators: [Restricted]
            """,
            TestContext.CancellationToken
        );

        result.AssertErrors(error is null ? [] : [error.Value]);
        var endpoint = result.File.Endpoints.Single();
        if (error is null)
        {
            Assert.AreEqual("Restricted", endpoint.Decorators.Single().Decorator.Name.Value);
        }
        else
        {
            Assert.AreSame(endpoint, result.Errors.Single(e => e.IsError).Endpoint);
        }
    }

    private static string Diamond(string? first, string? second, string defaultValue, string decorators = "[A, B]") =>
        $$"""
            ---
            module: Test
            tags: []
            ---
            decorator:
              name: C
              description: Shared
              parameters:
                - name: arg
                  comment: Argument
                  defaultValue: {{defaultValue}}
            ---
            decorator:
              name: A
              description: First
              decorators:
                - {{Reference(first)}}
            ---
            decorator:
              name: B
              description: Second
              decorators:
                - {{Reference(second)}}
            ---
            class:
              name: Sample
              comment: Sample
              properties: []
              decorators: {{decorators}}
            """;

    private static string Reference(string? parameter) => parameter == null ? "C" : $"C:\n        arg: {parameter}";
}
