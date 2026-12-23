using System.Text.RegularExpressions;
using TopModel.Core.Utils;
using TopModel.Utils;

namespace TopModel.Core.Model;

public record Variable
{
    private Variable() { }

    public IList<string> Configs { get; private init; } = [];

    public IList<string> Tags { get; private init; } = [];

    public IList<string> Languages { get; private init; } = [];

    public bool ByTag { get; private init; }

    public TemplateParameter? TemplateParameter { get; private init; }

    public string Description
    {
        get
        {
            if (field != null)
            {
                return field;
            }

            if (TemplateParameter != null)
            {
                return TemplateParameter.Description;
            }

            var modules = $"\n- {string.Join("\n- ", Configs)}";
            return (
                ByTag ? VariableMessage.ConfigurationVariableByTag : VariableMessage.ConfigurationVariableGlobal
            ).GetMessage(modules);
        }
        private init;
    }

    public required Func<
        object,
        WatcherConfigBase?,
        string,
        IDictionary<string, ParameterValue>,
        string?
    > Resolve { get; init; }

    public static Variable ForCustomProperty<T>(string name, Func<T, IDictionary<string, string>> properties)
    {
        return new()
        {
            Resolve = (target, _, _, _) =>
                properties((T)target).TryGetValue(name, out var value) ? value : string.Empty,
            Description = VariableMessage.CustomProperty.GetMessage(),
        };
    }

    public static Variable ForGlobal(
        string name,
        IList<string>? configs = null,
        IList<string>? tags = null,
        IList<string>? languages = null
    )
    {
        return new()
        {
            Configs = configs ?? [],
            Resolve = (target, config, _, _) =>
                config?.ResolveVariables(
                    config?.ResolveGlobalVariables($"{{{name}}}") ?? string.Empty,
                    module: target.Module
                )
                ?? string.Empty,
            Tags = tags ?? [],
            Languages = languages ?? [],
        };
    }

    public static Variable ForParameter(string name, TemplateParameter parameter)
    {
        return new()
        {
            Resolve = (_, _, _, values) =>
            {
                var indexed = Regex.Match(name, @"^(.*?)\[([0-9]+)\]$");
                var hasIndex = name != parameter.Name;
                int? index =
                    hasIndex && int.TryParse(indexed.Groups[2].Value, out var parsedIndex) ? parsedIndex : null;
                if (!values.TryGetValue(parameter.Name, out var value))
                {
                    return !hasIndex || index == 0 ? parameter.DefaultValue : string.Empty;
                }

                return value switch
                {
                    string text when !hasIndex || index == 0 => text,
                    IList<string> items when !hasIndex => string.Join(", ", items),
                    IList<string> items when index is int listIndex && listIndex < items.Count => items[listIndex],
                    IList<string> => string.Empty,
                    string => string.Empty,
                };
            },
            TemplateParameter = parameter,
        };
    }

    public static Variable ForPreResolvedVariable(VariableMessage description)
    {
        return new() { Resolve = (_, _, _, _) => string.Empty, Description = description.GetMessage() };
    }

    public static Variable ForProperty<T>(
        VariableMessage description,
        Func<T, WatcherConfigBase?, string, string> resolve
    )
    {
        return new()
        {
            Resolve = (target, config, tag, _) => resolve((T)target, config, tag),
            Description = description.GetMessage(),
        };
    }

    public static Variable ForTag(
        string name,
        IList<string>? configs = null,
        IList<string>? tags = null,
        IList<string>? languages = null
    )
    {
        return new()
        {
            Configs = configs ?? [],
            Resolve = (target, config, tag, _) =>
                config?.ResolveVariables($"{{{name}}}", tag: tag, module: target.Module) ?? string.Empty,
            Tags = tags ?? [],
            Languages = languages ?? [],
            ByTag = true,
        };
    }

    public static Variable ForTransform(string name)
    {
        return new()
        {
            Resolve = (target, _, _, _) => ((string)target).Transform($"value:{name}"),
            Description = VariableMessage.VariableTransform.GetMessage(),
        };
    }

    public Variable WithResolve(
        Func<object, WatcherConfigBase?, string, IDictionary<string, ParameterValue>, string?> resolve
    )
    {
        return this with { Resolve = resolve };
    }

    public Variable WithTarget<T>(Func<T, object?> getTarget)
    {
        return WithResolve(
            (target, config, tag, values) =>
                getTarget((T)target) is { } next ? Resolve(next, config, tag, values) : string.Empty
        );
    }
}
