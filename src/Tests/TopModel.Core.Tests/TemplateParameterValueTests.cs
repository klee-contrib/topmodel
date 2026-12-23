using TopModel.Core.FileModel;
using TopModel.Core.Loaders;
using TopModel.Core.Model;
using TopModel.Core.Utils;
using TopModel.Utils;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace TopModel.Core.Tests;

[TestClass]
[DoNotParallelize]
public class TemplateParameterValueTests
{
    private readonly Class _class = new(null!)
    {
        ModelFile = new ModelFile { Name = "test", Path = "test.tmd" },
        Namespace = new Namespace { App = "test", Module = "test" },
    };
    private readonly WatcherConfigBase _config = new() { Tags = [] };
    private readonly IList<TemplateParameter> _parameters = [Parameter("arg", "default")];

    public TestContext TestContext { get; set; }

    [TestMethod]
    public async Task ConverterVariables_ResolveDomainsAndExposeValueAndTransformReferences()
    {
        var result = await TestResolver.ResolveModel(
            """
            ---
            module: Sample
            tags: []
            ---
            domain:
              name: SOURCE
              length: 12
              java:
                type: String
            ---
            domain:
              name: TARGET
              scale: 2
              java:
                type: BigDecimal
            ---
            converter:
              from: [SOURCE]
              to: [TARGET]
              java:
                text: "{value:upper} {from.type} {to.type}"
            """,
            TestContext.CancellationToken
        );
        result.AssertErrors();
        var converter = result.File.Converters.Single();
        var value = converter.Variables["value"];
        var transformReference = converter.TransformReferences.Single();
        var transform = (Variable)result.File.References[transformReference];

        Assert.AreEqual(VariableMessage.PropertyValueToConvert.GetMessage(), value.Description);
        Assert.AreEqual(VariableMessage.VariableTransform.GetMessage(), transform.Description);
        Assert.AreEqual("HELLO", transform.Resolve("hello", null, "test", new Dictionary<string, ParameterValue>()));
        Assert.AreEqual(VariableMessage.DomainType.GetMessage(), converter.Variables["from.type"].Description);
        Assert.AreEqual(VariableMessage.DomainType.GetMessage(), converter.Variables["to.type"].Description);

        var from = result.File.Domains.Single(d => d.Name.Value == "SOURCE");
        var to = result.File.Domains.Single(d => d.Name.Value == "TARGET");
        _config.Language = ["missing", "java"];
        _config.Variables["configured"] = "hello";
        _config.TagVariables["test"] = new Dictionary<string, string> { ["tagged"] = "tag value" };
        Assert.AreEqual(
            "SOURCE:12:string -> TARGET:2:BigDecimal|HELLO|TAG VALUE|{from.missing:upper}|{value:upper}",
            "{from.name}:{from.length}:{from.type:lower} -> {to.name}:{to.scale}:{to.type}|{from.configured:upper}|{to.tagged:upper}|{from.missing:upper}|{value:upper}".ParseTemplate(
                from,
                to,
                _config,
                "test"
            )
        );
        Assert.AreEqual("|", "{from.type}|{to.type}".ParseTemplate(from, to, config: null, "test"));
    }

    [TestMethod]
    public void ParseTemplate_HandlesEmptyListsAndDefaults()
    {
        var values = new Dictionary<string, ParameterValue> { ["arg"] = new([]) };
        Assert.AreEqual("|", Parse("{arg}|{arg[0]}", values));
        values["arg"] = new("");
        Assert.AreEqual("", Parse("{arg}", values));
        values.Clear();
        Assert.AreEqual(
            "default DEFAULT  ",
            Parse("{arg} {arg[0]:upper} {arg[1]} {arg[99999999999999999999]}", values)
        );
    }

    [TestMethod]
    public void ParseTemplate_HandlesLiteralAndParameterValueTemplates()
    {
        var values = new Dictionary<string, ParameterValue> { ["arg"] = new("hello") };
        Assert.AreEqual("literal", Parse("literal", values));
        Assert.AreEqual("", Parse("", values));

        var scalar = new ParameterValue("{arg:upper}").ParseTemplate(_class, _parameters, values, _config, "test");
        var list = new ParameterValue(["{arg}", "{arg:upper}", "literal"]).ParseTemplate(
            _class,
            _parameters,
            values,
            _config,
            "test"
        );
        Assert.AreEqual(
            "HELLO",
            scalar switch
            {
                string text => text,
                _ => null,
            }
        );
        Assert.AreSequenceEqual(
            ["hello", "HELLO", "literal"],
            list switch
            {
                IList<string> items => items.ToArray(),
                _ => null,
            }
        );
    }

    [TestMethod]
    public void ParseTemplate_HandlesModuleUnknownsAndLiteralConfigurationNames()
    {
        var property = CreateProperty();
        _class.Properties.Add(property);
        var endpoint = new Endpoint(null!) { ModelFile = _class.ModelFile, Namespace = _class.Namespace };
        var endpointProperty = property.CloneForContainer(endpoint);
        var values = new Dictionary<string, ParameterValue>();
        _config.Variables["association.missing"] = "literal property";
        _config.Variables["properties[bad].name"] = "literal class";
        _config.TagVariables["test"] = new Dictionary<string, string> { ["params[bad].name"] = "literal endpoint" };

        Assert.AreEqual(
            "test|test|test",
            "{module}|{parent.module}|{class.module}".ParseTemplate(property, [], values, config: null, "test")
        );
        Assert.AreEqual("test", "{module}".ParseTemplate(_class, [], values, config: null, "test"));
        Assert.AreEqual("test", "{module}".ParseTemplate(endpointProperty, [], values, config: null, "test"));
        Assert.AreEqual(
            "{parent.method:upper}",
            "{parent.method:upper}".ParseTemplate(property, [], values, config: null, "test")
        );
        Assert.AreEqual(
            "parameter",
            "{module}".ParseTemplate(property, [Parameter("module", "parameter")], values, _config, "test")
        );
        Assert.AreEqual(
            "parameter",
            "{module}".ParseTemplate(_class, [Parameter("module", "parameter")], values, _config, "test")
        );
        Assert.AreEqual(
            "parameter",
            "{module}".ParseTemplate(endpoint, [Parameter("module", "parameter")], values, _config, "test")
        );
        Assert.AreEqual(
            "LITERAL PROPERTY",
            "{association.missing:upper}".ParseTemplate(property, [], values, _config, "test")
        );
        Assert.AreEqual("literal class", "{properties[bad].name}".ParseTemplate(_class, [], values, _config, "test"));
        Assert.AreEqual("literal endpoint", "{params[bad].name}".ParseTemplate(endpoint, [], values, _config, "test"));
        Assert.AreEqual(
            "{missing:upper}|{properties[0].missing:upper}|",
            "{missing:upper}|{properties[0].missing:upper}|{properties[9].name}".ParseTemplate(
                _class,
                [],
                values,
                _config,
                "test"
            )
        );
        Assert.AreEqual(
            "{missing:upper}|{properties[0].missing:upper}",
            "{missing:upper}|{properties[0].missing:upper}".ParseTemplate(_class, [], values, config: null, "test")
        );
    }

    [TestMethod]
    public void ParseTemplate_PrefersExactParameterNamesToIndexes()
    {
        _parameters.Add(Parameter("arg[0]", "indexed default"));
        var values = new Dictionary<string, ParameterValue>
        {
            ["arg"] = new(["list value"]),
            ["arg[0]"] = new("exact value"),
        };
        Assert.AreEqual("exact value", Parse("{arg[0]}", values));
        values.Remove("arg[0]");
        Assert.AreEqual("indexed default", Parse("{arg[0]}", values));
    }

    [TestMethod]
    public void ParseTemplate_PrefersParametersAndHandlesMissingAssociation()
    {
        var property = CreateProperty();
        _parameters.Add(Parameter("name", "parameter name"));
        _parameters.Add(Parameter("composition.name", "composition parameter"));
        _config.Variables["association.name"] = "fallback";
        var values = new Dictionary<string, ParameterValue> { ["name"] = new("parameter name") };

        Assert.AreEqual(
            "parameter name||composition parameter",
            "{name}|{association.name:upper}|{composition.name}".ParseTemplate(
                property,
                _parameters,
                values,
                _config,
                "test"
            )
        );
    }

    [TestMethod]
    public async Task ParseTemplate_ResolvesDomainsInheritanceAndEndpointReturn()
    {
        var result = await TestResolver.ResolveModel(
            """
            ---
            module: Sample
            tags: []
            ---
            annotation:
              name: ReturnInfo
              description: Return information
              target: [endpoint]
              java:
                - text: "{returns.required} {returns.domain.name}"
            ---
            domain:
              name: TEXT
              mediaType: text/plain
              length: 50
              parameters:
                - name: format
                  comment: Format name
                  required: true
            ---
            class:
              name: Base
              comment: Base class
              properties:
                - name: Id
                  domain: { name: TEXT, parameters: { format: id } }
                  comment: Identifier
                  primaryKey: true
            ---
            class:
              name: Child
              comment: Child class
              extends: Base
              properties:
                - name: Title
                  domain: { name: TEXT, parameters: { format: title } }
                  comment: Title
            ---
            endpoint:
              name: GetChild
              method: GET
              route: /child
              description: Get child
              params:
                - name: Filter
                  domain: { name: TEXT, parameters: { format: filter } }
                  comment: Filter
              returns:
                name: Result
                domain: { name: TEXT, parameters: { format: result } }
                comment: Result
                required: true
            """,
            TestContext.CancellationToken
        );
        result.AssertErrors();
        var child = result.File.Classes.Single(c => c.Name.Value == "Child");
        var endpoint = result.File.Endpoints.Single();
        var annotation = result.File.Annotations.Single();
        var values = new Dictionary<string, ParameterValue>();
        var title = child.Properties.Single();

        string Render(IPropertyContainer target, string template) =>
            template.ParseTemplate(target, [], values, _config, "test");

        Assert.IsTrue(annotation.Variables.ContainsKey("returns.required"));
        Assert.IsTrue(annotation.Variables.ContainsKey("returns.domain.name"));
        Assert.DoesNotContain(e => e.ErrorType == ErrorType.TMD0011, result.Errors);
        Assert.AreEqual(
            "BASE|Id|Title|TEXT|50|text/plain",
            Render(
                child,
                "{extends.name:upper}|{extends.primaryKey.name}|{properties[0].name}|{properties[0].domain.name}|{properties[0].domain.length}|{properties[0].domain.mediaType}"
            )
        );
        Assert.AreEqual(
            "GetChild|GET|/child|Filter|Result|TEXT|GETCHILD|Get child|true",
            Render(
                endpoint,
                "{name}|{method}|{route}|{params[0].name}|{returns.name}|{returns.domain.name}|{returns.parent.name:upper}|{description}|{returns.required}"
            )
        );
        Assert.AreEqual(
            "GET|GET",
            "{parent.method}|{endpoint.method}".ParseTemplate(endpoint.Params[0], _config, "test")
        );
        Assert.AreEqual("TITLE|", "{format:upper}|{endpoint.name}".ParseTemplate(title, _config, "test"));
        Assert.AreEqual("||", Render(child, "{primaryKey.name}|{extends.extends.name}|{properties[1].name}"));
        var emptyEndpoint = new Endpoint(null!) { ModelFile = endpoint.ModelFile, Namespace = endpoint.Namespace };
        Assert.AreEqual("|", Render(emptyEndpoint, "{returns.name}|{params[0].name}"));

        var parameters = new[] { Parameter("name", "default name"), Parameter("properties[0].name", "full path") };
        var parameterValues = new Dictionary<string, ParameterValue>
        {
            ["name"] = new("parameter name"),
            ["properties[0].name"] = new("parameter path"),
        };
        string RenderWithParameters(IPropertyContainer target, string template) =>
            template.ParseTemplate(target, parameters, parameterValues, _config, "test");

        Assert.AreEqual(
            "parameter name|parameter path|parameter name",
            RenderWithParameters(child, "{name}|{properties[0].name}|{properties[0].domain.name}")
        );
        Assert.AreEqual(
            "parameter name|parameter name|parameter name",
            RenderWithParameters(endpoint, "{name}|{params[0].name}|{returns.parent.name}")
        );
        Assert.AreEqual(
            "parameter name|parameter name|parameter name",
            "{name}|{parent.name}|{domain.name}".ParseTemplate(title, parameters, parameterValues, _config, "test")
        );
        Assert.AreEqual("default name", "{name}".ParseTemplate(child, parameters, values, _config, "test"));

        _config.Variables["scoped"] = "{module}";
        _config.TagVariables["test"] = new Dictionary<string, string> { ["tagged"] = "tag value" };
        Assert.AreEqual(
            "{module}|TAG VALUE|{domain.missing:upper}",
            "{domain.scoped}|{domain.tagged:upper}|{domain.missing:upper}".ParseTemplate(title, _config, "test")
        );
        Assert.AreEqual(
            "Sample|TAG VALUE|{properties[0].domain.missing}|{properties[0].parent.missing}|{properties[9].missing}|{properties[bad].missing}",
            Render(
                child,
                "{extends.primaryKey.scoped}|{properties[0].tagged:upper}|{properties[0].domain.missing}|{properties[0].parent.missing}|{properties[9].missing}|{properties[bad].missing}"
            )
        );
        Assert.AreEqual(
            "Sample|{returns.parent.missing}|{params[0].domain.missing}|{params[9].missing}|{params[bad].missing}",
            Render(
                endpoint,
                "{returns.parent.scoped}|{returns.parent.missing}|{params[0].domain.missing}|{params[9].missing}|{params[bad].missing}"
            )
        );
    }

    [TestMethod]
    [DataRow("{arg}", "first, second")]
    [DataRow("{arg:dquote}", "\"first\", \"second\"")]
    [DataRow("{arg[1]:upper}", "SECOND")]
    [DataRow("{arg[2]:upper}", "")]
    [DataRow("{arg[99999999999999999999]}", "")]
    public void ParseTemplate_ResolvesListParameter(string template, string expected)
    {
        Assert.AreEqual(
            expected,
            Parse(template, new Dictionary<string, ParameterValue> { ["arg"] = new(["first", "second"]) })
        );
    }

    [TestMethod]
    public void ParseTemplate_ResolvesModulesIntroducedByConfigurationInTheirContext()
    {
        var endpoint = new Endpoint(null!)
        {
            ModelFile = _class.ModelFile,
            Namespace = new Namespace { App = "test", Module = "api" },
        };
        var property = CreateProperty().CloneForContainer(endpoint);
        endpoint.Params.Add(property);
        var values = new Dictionary<string, ParameterValue>();
        _config.Variables["scoped"] = "test/{module}";
        _config.Variables["cycle"] = "{cycle}";
        _config.TagVariables["test"] = new Dictionary<string, string> { ["tagged"] = "{module}/{missing:upper}" };

        Assert.AreEqual("test|test/test", "{module}|{scoped}".ParseTemplate(_class, [], values, _config, "test"));
        Assert.AreEqual("API", "{tagged:head:upper}".ParseTemplate(property, [], values, _config, "test"));
        Assert.AreEqual(
            "api/{missing:upper}",
            "{params[0].tagged}".ParseTemplate(endpoint, [], values, _config, "test")
        );
        Assert.AreEqual("api/{missing:upper}", "{parent.tagged}".ParseTemplate(property, [], values, _config, "test"));
        Assert.AreEqual("{cycle}", "{cycle}".ParseTemplate(_class, [], values, _config, "test"));
        Assert.AreEqual(
            "test/test",
            "{scoped}".ParseTemplate(_class, [Parameter("module", "custom")], values, _config, "test")
        );
    }

    [TestMethod]
    public void ParseTemplate_ResolvesNestedVariablesInEachContext()
    {
        var property = CreateProperty();
        property.CustomProperties["note"] = "property note";
        _class.CustomProperties["note"] = "class note";
        _class.Properties.Add(property);
        var endpoint = new Endpoint(null!) { ModelFile = _class.ModelFile, Namespace = _class.Namespace };
        var endpointProperty = property.CloneForContainer(endpoint);
        endpoint.Params.Add(endpointProperty);
        endpoint.CustomProperties["note"] = "endpoint note";
        _config.Variables["name"] = "cannot override built-in name";
        _config.Variables["configured"] = "hello";
        _config.Variables["customProperties.missing"] = "cannot override custom property";
        var values = new Dictionary<string, ParameterValue> { ["arg"] = new("parameter") };

        Assert.AreEqual(
            "PROP|PROPERTY NOTE|class note|test|HELLO|parameter|{properties[0].missing}",
            "{properties[0].name:upper}|{properties[0].customProperties.note:upper}|{customProperties.note}|{properties[0].parent.module}|{properties[0].configured:upper}|{properties[0].arg}|{properties[0].missing}".ParseTemplate(
                _class,
                _parameters,
                values,
                _config,
                "test"
            )
        );
        Assert.AreEqual(
            "prop|test|HELLO|endpoint note||{params[bad].name}|",
            "{params[0].name}|{params[0].parent.module}|{params[0].configured:upper}|{customProperties.note}|{customProperties.missing:upper}|{params[bad].name}|{params[0].T}".ParseTemplate(
                endpoint,
                _parameters,
                values,
                _config,
                "test"
            )
        );
        Assert.AreEqual(
            "class note|test|property note",
            "{class.customProperties.note}|{parent.module}|{customProperties.note}".ParseTemplate(
                property,
                _parameters,
                values,
                _config,
                "test"
            )
        );
    }

    [TestMethod]
    [DataRow("{arg}", "hello")]
    [DataRow("{arg[00]:upper}", "HELLO")]
    [DataRow("{arg[1]:upper}", "")]
    public void ParseTemplate_ResolvesScalarParameter(string template, string expected)
    {
        Assert.AreEqual(expected, Parse(template, new Dictionary<string, ParameterValue> { ["arg"] = new("hello") }));
    }

    [TestMethod]
    [DataRow("test", "TEST")]
    [DataRow("other", "GLOBAL")]
    public void ParseTemplate_SelectsTagValueOrInitializedGlobalDefault(string tag, string expected)
    {
        var config = new WatcherConfigBase { Name = "generator", Tags = ["test", "other"] };
        config.Variables["setting"] = "global";
        config.TagVariables["test"] = new Dictionary<string, string> { ["setting"] = "test" };
        config.InitVariables("app", 0);

        Assert.AreEqual(
            expected,
            "{setting:upper}".ParseTemplate(_class, [], new Dictionary<string, ParameterValue>(), config, tag)
        );
    }

    [TestMethod]
    public void ParseTemplate_UsesConfigurationFallbackAndLeavesUnknownVariablesIntact()
    {
        _config.Variables["configured"] = "configured value";
        _config.TagVariables["test"] = new Dictionary<string, string> { ["tagged"] = "tag value" };
        var values = new Dictionary<string, ParameterValue> { ["arg"] = new("hello") };
        Assert.AreEqual(
            "hello hello CONFIGURED VALUE TAG VALUE {unknown} {unknown[1]} {arg[-1]} {arg[bad]}",
            Parse("{arg} {arg} {configured:upper} {tagged:upper} {unknown} {unknown[1]} {arg[-1]} {arg[bad]}", values)
        );
        _config.Variables["arg"] = "fallback";
        Assert.AreEqual("hello", Parse("{arg}", values));
        Assert.AreEqual("", Parse("{arg[1]}", values));
    }

    [TestMethod]
    public void ParseTemplate_UsesConfigurationWithoutPropertyDomain()
    {
        _config.Variables["configured"] = "hello";
        var property = CreateProperty();
        var result = new ParameterValue(["{configured}", "{configured:upper}"]).ParseTemplate(
            property,
            _config,
            "test"
        );

        Assert.IsTrue(result is IList<string> items && items.SequenceEqual(["hello", "HELLO"]));
        Assert.AreEqual("HELLO", "{configured:upper}".ParseTemplate(property, _config, "test"));
    }

    [TestMethod]
    public async Task PropertyVariableMetadata_PrefersParametersAndPreservesSpecialDescriptions()
    {
        var result = await TestResolver.ResolveModel(
            """
            ---
            module: Sample
            tags: []
            ---
            annotation:
              name: WithoutParameters
              description: Built-in variables
              target: [property]
              java:
                - text: "{T} {value} {name} {domain.name} {class.name} {module}"
            ---
            annotation:
              name: WithParameters
              description: Parameter variables
              target: [property]
              parameters:
                - name: T
                  comment: Type parameter
                  required: false
                - name: value
                  comment: Value parameter
                  required: false
                - name: name
                  comment: Name parameter
                  required: false
                - name: class.name
                  comment: Full path parameter
                  required: false
              java:
                - text: "{T} {value} {name} {domain.name} {class.name}"
            """,
            TestContext.CancellationToken
        );
        result.AssertErrors();
        var builtIn = result.File.Annotations.Single(a => a.Name.Value == "WithoutParameters");
        var parameterized = result.File.Annotations.Single(a => a.Name.Value == "WithParameters");

        Assert.AreEqual(VariableMessage.PropertyGenericType.GetMessage(), builtIn.Variables["T"].Description);
        Assert.AreEqual(VariableMessage.PropertyValue.GetMessage(), builtIn.Variables["value"].Description);
        Assert.AreEqual(VariableMessage.PropertyName.GetMessage(), builtIn.Variables["name"].Description);
        Assert.AreEqual(VariableMessage.Module.GetMessage(), builtIn.Variables["module"].Description);
        Assert.AreEqual(VariableMessage.DomainName.GetMessage(), builtIn.Variables["domain.name"].Description);
        Assert.AreEqual(VariableMessage.PropertyGenericType.GetMessage(), parameterized.Variables["T"].Description);
        Assert.AreEqual(VariableMessage.PropertyValue.GetMessage(), parameterized.Variables["value"].Description);
        Assert.IsNull(parameterized.Variables["T"].TemplateParameter);
        Assert.IsNull(parameterized.Variables["value"].TemplateParameter);
        Assert.AreSame(
            parameterized.TemplateParameters.Single(p => p.Name.Value == "name"),
            parameterized.Variables["name"].TemplateParameter
        );
        Assert.AreSame(
            parameterized.TemplateParameters.Single(p => p.Name.Value == "name"),
            parameterized.Variables["domain.name"].TemplateParameter
        );
        Assert.AreSame(
            parameterized.TemplateParameters.Single(p => p.Name.Value == "class.name"),
            parameterized.Variables["class.name"].TemplateParameter
        );
    }

    [TestMethod]
    [DataRow("FirstName", "arg:camel", "firstName")]
    [DataRow("firstName", "arg:pascal", "FirstName")]
    [DataRow("firstName", "arg:constant", "FIRST_NAME")]
    [DataRow("firstName", "arg:snake", "first_name")]
    [DataRow("firstName", "arg:kebab", "first-name")]
    [DataRow("First.Name, Other", "arg:lower", "first.name, other")]
    [DataRow("First.Name, Other", "arg:upper", "FIRST.NAME, OTHER")]
    [DataRow("first, \"second\"", "arg:dquote:dquote", "\"first\", \"second\"")]
    [DataRow("first, 'second'", "arg:squote:squote", "'first', 'second'")]
    [DataRow("first.name/third\\fourth", "arg:dquote", "\"first\".\"name\"/\"third\"\\\"fourth\"")]
    [DataRow("first.name/third\\fourth", "arg:squote", "'first'.'name'/'third'\\'fourth'")]
    [DataRow("first,, second", "arg:dquote", "\"first\",, \"second\"")]
    [DataRow("'first', \"second\"", "arg:dquote", "\"'first'\", \"second\"")]
    [DataRow("\"first\", 'second'", "arg:squote", "'\"first\"', 'second'")]
    [DataRow("", "arg:dquote", "")]
    [DataRow("", "arg:squote", "")]
    [DataRow("  first  . \t second / third \\ fourth ,  ", "arg:trim", "first.second/third\\fourth,")]
    [DataRow(" \t ,  / ", "arg:trim", ",/")]
    [DataRow("first.second/third", "arg:head", "first")]
    [DataRow("first.second/third", "arg:last", "third")]
    [DataRow("first.second/third", "arg:tail", "second/third")]
    [DataRow("first", "arg:tail", "")]
    [DataRow("first.second/third", "arg:flat", "firstsecondthird")]
    [DataRow("first.second", "arg:tail:upper:lower:dquote", "\"second\"")]
    [DataRow("  first , second  ", "arg:trim:squote", "'first','second'")]
    [DataRow("first", "arg:unknown:upper", "FIRST")]
    [DataRow("first", "arg", "first")]
    public void Transform_AppliesRequestedTransforms(string value, string input, string expected)
    {
        Assert.AreEqual(expected, value.Transform(input));
    }

    [TestMethod]
    public void Transform_HandlesPathAndWhitespace()
    {
        Assert.AreEqual(
            $"first{Path.DirectorySeparatorChar}second{Path.DirectorySeparatorChar}third",
            "first.second/third".Transform("arg:path")
        );
        Assert.AreEqual("  \"first\"  , \t \"second\"  ", "  first  , \t second  ".Transform("arg:dquote"));
    }

    [TestMethod]
    public async Task UnknownVariables_AreReportedByValidationAndLeftIntact()
    {
        var result = await TestResolver.ResolveModel(
            """
            ---
            module: Sample
            tags: []
            ---
            annotation:
              name: Unknowns
              description: Unknown variables
              target: [property]
              java:
                - text: "{missing} {class.missing} {domain.missing} {association.missing}"
            ---
            domain:
              name: TEXT
            ---
            class:
              name: Target
              comment: Target
              properties:
                - name: Id
                  domain: TEXT
                  comment: Identifier
                  primaryKey: true
            ---
            class:
              name: Owner
              comment: Owner
              properties:
                - name: Title
                  domain: TEXT
                  comment: Title
                - association: Target
                  comment: Target association
                - composition: Target
                  name: TargetDetails
                  domain: TEXT
                  comment: Target composition
            """,
            TestContext.CancellationToken
        );
        var annotation = result.File.Annotations.Single();
        result.AssertErrors();
        Assert.AreSequenceEqual(
            ["missing", "class.missing", "domain.missing", "association.missing"],
            result.Errors.Where(e => e.ErrorType == ErrorType.TMD0011).Select(e => e.Location?.Value).ToArray(),
            SequenceOrder.InAnyOrder
        );
        Assert.IsEmpty(annotation.Variables);

        var owner = result.File.Classes.Single(c => c.Name.Value == "Owner");
        var ordinary = owner.Properties.Single(p => p.Association == null && p.Composition == null);
        var association = owner.Properties.Single(p => p.Association != null);
        var composition = owner.Properties.Single(p => p.Composition != null);
        var values = new Dictionary<string, ParameterValue>();
        _config.Variables["association.name"] = "missing association";
        _config.Variables["composition.name"] = "missing composition";
        _config.Variables["scoped"] = "{module}";

        Assert.AreEqual(
            "||{association.missing}|{composition.missing}",
            "{association.name:upper}|{composition.name}|{association.missing}|{composition.missing}".ParseTemplate(
                ordinary,
                [],
                values,
                _config,
                "test"
            )
        );
        Assert.AreEqual(
            "TARGET|Sample|{association.missing}",
            "{association.name:upper}|{association.scoped}|{association.missing}".ParseTemplate(
                association,
                [],
                values,
                _config,
                "test"
            )
        );
        Assert.AreEqual(
            "TARGET|Sample|{composition.missing}",
            "{composition.name:upper}|{composition.scoped}|{composition.missing}".ParseTemplate(
                composition,
                [],
                values,
                _config,
                "test"
            )
        );
        Assert.AreEqual(
            "{association.missing}",
            "{association.missing}".ParseTemplate(association, [], values, config: null, "test")
        );
    }

    [TestMethod]
    public void VariableBuilders_PreserveConfigurationMetadata()
    {
        var first = new WatcherConfigBase
        {
            Name = "first",
            Tags = ["back"],
            Language = ["csharp"],
        };
        var second = new WatcherConfigBase
        {
            Name = "second",
            Tags = ["front"],
            Language = ["typescript"],
        };
        first.Variables["global"] = "one";
        second.Variables["global"] = "two";
        first.TagVariables["back"] = new Dictionary<string, string> { ["tagged"] = "one" };
        second.TagVariables["front"] = new Dictionary<string, string> { ["tagged"] = "two" };
        var model = new ModelConfig();
        model.Configs.Add("first", first);
        model.Configs.Add("second", second);

        var global = model.GlobalVariables["global"];
        var tagged = model.TagVariables["tagged"];
        Assert.IsFalse(global.ByTag);
        Assert.IsTrue(tagged.ByTag);
        Assert.AreSequenceEqual(["first", "second"], global.Configs.ToArray());
        Assert.AreSequenceEqual(["back", "front"], tagged.Tags.ToArray());
        Assert.AreSequenceEqual(["csharp", "typescript"], tagged.Languages.ToArray());
        Assert.Contains("first", global.Description);
        Assert.Contains("second", tagged.Description);
    }

    private static TemplateParameter Parameter(string name, string defaultValue) =>
        new()
        {
            Name = new LocatedString(new Scalar(name)),
            Comment = "",
            Required = false,
            DefaultValue = defaultValue,
        };

    private IProperty CreateProperty()
    {
        var parser = new Parser(new StringReader("name: prop\ncomment: Test"));
        parser.Consume<StreamStart>();
        parser.Consume<DocumentStart>();
        return new PropertyLoader(TestResolver.FileChecker)
            .Load(parser, _class, new("test", ".", DefaultAssociationUseClass: false, PluralizeTableNames: false))
            .CloneForContainer(_class);
    }

    private string Parse(string template, IDictionary<string, ParameterValue> values) =>
        template.ParseTemplate(_class, _parameters, values, _config, "test");
}
