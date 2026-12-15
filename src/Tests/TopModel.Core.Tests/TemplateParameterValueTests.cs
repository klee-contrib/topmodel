using TopModel.Core.FileModel;
using TopModel.Core.Loaders;
using TopModel.Core.Model;
using TopModel.Core.Utils;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace TopModel.Core.Tests;

[TestClass]
public class TemplateParameterValueTests
{
    private static readonly FileChecker FileChecker = new();
    private readonly Class _class = new(null!)
    {
        ModelFile = new ModelFile { Name = "test", Path = "test.tmd" },
        Namespace = new Namespace { App = "test", Module = "test" },
    };
    private readonly WatcherConfigBase _config = new() { Tags = [] };
    private readonly IList<TemplateParameter> _parameters = [Parameter("arg", "default")];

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
        Assert.IsTrue(scalar is string text && text == "HELLO");
        Assert.IsTrue(list is IList<string> items && items.SequenceEqual(["hello", "HELLO", "literal"]));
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
    public void ParseTemplate_ResolvesConfigurationInDomainConversion()
    {
        _config.Variables["configured"] = "hello";
        var from = new Domain(null!) { ModelFile = _class.ModelFile };
        var to = new Domain(null!) { ModelFile = _class.ModelFile };

        Assert.AreEqual(
            "hello HELLO",
            "{from.configured} {to.configured:upper}".ParseTemplate(from, to, _config, "test")
        );
    }

    [TestMethod]
    [DataRow("{arg}", "first, second")]
    [DataRow("{arg:upper}", "FIRST, SECOND")]
    [DataRow("{arg:dquote}", "\"first\", \"second\"")]
    [DataRow("{arg:squote}", "'first', 'second'")]
    [DataRow("{arg:trim}", "first,second")]
    [DataRow("{arg[0]}", "first")]
    [DataRow("{arg[1]:upper}", "SECOND")]
    [DataRow("{arg[2]}", "")]
    [DataRow("{arg[2]:upper}", "")]
    [DataRow("{arg[99999999999999999999]}", "")]
    public void ParseTemplate_ResolvesListParameter(string template, string expected)
    {
        AssertInAllContexts(template, new(["first", "second"]), expected);
    }

    [TestMethod]
    [DataRow("{arg}", "hello")]
    [DataRow("{arg[0]}", "hello")]
    [DataRow("{arg[00]:upper}", "HELLO")]
    [DataRow("{arg[1]}", "")]
    [DataRow("{arg[1]:upper}", "")]
    [DataRow("{arg[99999999999999999999]}", "")]
    public void ParseTemplate_ResolvesScalarParameter(string template, string expected)
    {
        AssertInAllContexts(template, new("hello"), expected);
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
    [DataRow("firstName", "arg:camel", "firstName")]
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
    [DataRow("first.second", "arg:tail:upper:dquote", "\"SECOND\"")]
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

    private static TemplateParameter Parameter(string name, string defaultValue) =>
        new()
        {
            Name = new LocatedString(new Scalar(name)),
            Comment = "",
            Required = false,
            DefaultValue = defaultValue,
        };

    private void AssertInAllContexts(string template, ParameterValue value, string expected)
    {
        var values = new Dictionary<string, ParameterValue> { ["arg"] = value };
        var endpoint = new Endpoint(null!) { ModelFile = _class.ModelFile, Namespace = _class.Namespace };
        var property = CreateProperty();

        Assert.AreEqual(expected, template.ParseTemplate(_class, _parameters, values, _config, "test"));
        Assert.AreEqual(expected, template.ParseTemplate(endpoint, _parameters, values, _config, "test"));
        Assert.AreEqual(expected, template.ParseTemplate(property, _parameters, values, _config, "test"));
    }

    private IProperty CreateProperty()
    {
        var parser = new Parser(new StringReader("name: prop\ncomment: Test"));
        parser.Consume<StreamStart>();
        parser.Consume<DocumentStart>();
        return new PropertyLoader(FileChecker)
            .Load(parser, _class, new("test", ".", DefaultAssociationUseClass: false, PluralizeTableNames: false))
            .CloneForContainer(_class);
    }

    private string Parse(string template, IDictionary<string, ParameterValue> values) =>
        template.ParseTemplate(_class, _parameters, values, _config, "test");
}
