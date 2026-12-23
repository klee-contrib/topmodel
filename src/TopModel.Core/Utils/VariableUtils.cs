using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using TopModel.Core.Model;

namespace TopModel.Core.Utils;

using static Variable;

internal static class VariableUtils
{
    private static readonly Dictionary<string, Variable> ClassProperties = new()
    {
        ["trigram"] = ForProperty<Class>(VariableMessage.ClassTrigram, (c, _, _) => c.Trigram ?? string.Empty),
        ["name"] = ForProperty<Class>(VariableMessage.ClassName, (c, _, _) => c.Name),
        ["sqlName"] = ForProperty<Class>(VariableMessage.ClassSqlName, (c, _, _) => c.SqlName),
        ["comment"] = ForProperty<Class>(VariableMessage.ClassComment, (c, _, _) => c.Comment),
        ["label"] = ForProperty<Class>(VariableMessage.ClassLabel, (c, _, _) => c.Label ?? string.Empty),
        ["pluralName"] = ForProperty<Class>(VariableMessage.ClassPluralName, (c, _, _) => c.PluralName ?? string.Empty),
        ["module"] = ForProperty<Class>(VariableMessage.Module, (c, _, _) => c.Namespace.Module ?? string.Empty),
    };

    private static readonly Dictionary<string, Variable> DomainProperties = new()
    {
        ["mediaType"] = ForProperty<Domain>(VariableMessage.DomainMediaType, (d, _, _) => d.MediaType ?? string.Empty),
        ["length"] = ForProperty<Domain>(VariableMessage.DomainLength, (d, _, _) =>
            d.Length?.ToString() ?? string.Empty
        ),
        ["scale"] = ForProperty<Domain>(VariableMessage.DomainScale, (d, _, _) => d.Scale?.ToString() ?? string.Empty),
        ["name"] = ForProperty<Domain>(VariableMessage.DomainName, (d, _, _) => d.Name ?? string.Empty),
        ["type"] = ForProperty<Domain>(VariableMessage.DomainType, (d, config, tag) =>
            config?.GetImplementation(d, tag)?.Type ?? string.Empty
        ),
    };

    private static readonly Dictionary<string, Variable> EndpointProperties = new()
    {
        ["name"] = ForProperty<Endpoint>(VariableMessage.EndpointName, (e, _, _) => e.Name),
        ["method"] = ForProperty<Endpoint>(VariableMessage.EndpointMethod, (e, _, _) => e.Method),
        ["route"] = ForProperty<Endpoint>(VariableMessage.EndpointRoute, (e, _, _) => e.Route),
        ["description"] = ForProperty<Endpoint>(VariableMessage.EndpointDescription, (e, _, _) => e.Description),
        ["module"] = ForProperty<Endpoint>(VariableMessage.Module, (e, _, _) => e.Namespace.Module ?? string.Empty),
    };

    private static readonly Dictionary<string, Variable> PropertyProperties = new()
    {
        ["name"] = ForProperty<IProperty>(VariableMessage.PropertyName, (p, _, _) => p.Name ?? string.Empty),
        ["sqlName"] = ForProperty<IProperty>(VariableMessage.PropertySqlName, (p, _, _) => p.SqlName ?? string.Empty),
        ["paramName"] = ForProperty<IProperty>(VariableMessage.PropertyParamName, (p, _, _) => p.GetParamName()),
        ["trigram"] = ForProperty<IProperty>(VariableMessage.PropertyTrigram, (p, _, _) =>
            p.Trigram ?? p.Class?.Trigram ?? string.Empty
        ),
        ["label"] = ForProperty<IProperty>(VariableMessage.PropertyLabel, (p, _, _) => p.Label ?? string.Empty),
        ["comment"] = ForProperty<IProperty>(VariableMessage.PropertyComment, (p, _, _) => p.Comment),
        ["required"] = ForProperty<IProperty>(VariableMessage.PropertyRequired, (p, _, _) =>
            p.Required.ToString().ToLower()
        ),
        ["resourceKey"] = ForProperty<IProperty>(VariableMessage.PropertyResourceKey, (p, _, _) => p.ResourceKey),
        ["commentResourceKey"] = ForProperty<IProperty>(VariableMessage.PropertyCommentResourceKey, (p, _, _) =>
            p.CommentResourceKey
        ),
        ["defaultValue"] = ForProperty<IProperty>(VariableMessage.PropertyDefaultValue, (p, _, _) =>
            p.DefaultValue ?? string.Empty
        ),
        ["module"] = ForProperty<IProperty>(VariableMessage.Module, (p, _, _) =>
            p.Parent.Namespace.Module ?? string.Empty
        ),
    };

    private static readonly string[] Transforms =
    [
        "camel",
        "constant",
        "kebab",
        "lower",
        "pascal",
        "snake",
        "upper",
        "dquote",
        "squote",
        "trim",
        "flat",
        "path",
        "head",
        "last",
        "tail",
    ];

    extension(string input)
    {
        public bool IsValidTransform => Transforms.Contains(input);

        public bool TryGetClassVariable(
            IConfigWithVariables? config,
            IList<TemplateParameter> templateParameters,
            [MaybeNullWhen(false)] out Variable variable
        )
        {
            if (TryGetParameter(input, templateParameters, out var parameter))
            {
                variable = ForParameter(input, parameter);
                return true;
            }

            if (input.StartsWith("primaryKey."))
            {
                input["primaryKey.".Length..].TryGetPropertyVariable(config, templateParameters, out var nested);
                variable = nested?.WithTarget((Class c) => c.PrimaryKey.FirstOrDefault());
                return variable != null || TryGetSimpleVariable(input, ClassProperties, config, out variable);
            }

            if (input.StartsWith("extends."))
            {
                input["extends.".Length..].TryGetClassVariable(config, templateParameters, out var nested);
                variable = nested?.WithTarget((Class c) => c.Extends);
                return variable != null || TryGetSimpleVariable(input, ClassProperties, config, out variable);
            }

            if (input.StartsWith("customProperties."))
            {
                variable = ForCustomProperty(input["customProperties.".Length..], (Class c) => c.CustomProperties);
                return true;
            }

            if (input.StartsWith("properties["))
            {
                if (!TryGetIndex(input, "properties[", out var index, out var remainder))
                {
                    return TryGetSimpleVariable(input, ClassProperties, config, out variable);
                }
                remainder.TryGetPropertyVariable(config, templateParameters, out var nested);
                variable = nested?.WithTarget((Class c) => index < c.Properties.Count ? c.Properties[index] : null);
                return variable != null || TryGetSimpleVariable(input, ClassProperties, config, out variable);
            }

            return TryGetSimpleVariable(input, ClassProperties, config, out variable);
        }

        public bool TryGetConverterVariable(IConfigWithVariables? config, [MaybeNullWhen(false)] out Variable variable)
        {
            if (input == "value")
            {
                variable = ForPreResolvedVariable(VariableMessage.PropertyValueToConvert);
                return true;
            }

            if (input.StartsWith("from."))
            {
                return input["from.".Length..].TryGetDomainVariable(config, [], out variable);
            }
            else if (input.StartsWith("to."))
            {
                return input["to.".Length..].TryGetDomainVariable(config, [], out variable);
            }

            variable = null;
            return false;
        }

        public bool TryGetDomainVariable(
            IConfigWithVariables? config,
            IList<TemplateParameter> templateParameters,
            [MaybeNullWhen(false)] out Variable variable
        )
        {
            if (TryGetParameter(input, templateParameters, out var parameter))
            {
                variable = ForParameter(input, parameter);
                return true;
            }

            return TryGetSimpleVariable(input, DomainProperties, config, out variable);
        }

        public bool TryGetEndpointVariable(
            IConfigWithVariables? config,
            IList<TemplateParameter> templateParameters,
            [MaybeNullWhen(false)] out Variable variable
        )
        {
            if (TryGetParameter(input, templateParameters, out var parameter))
            {
                variable = ForParameter(input, parameter);
                return true;
            }

            if (input.StartsWith("returns."))
            {
                input["returns.".Length..].TryGetPropertyVariable(config, templateParameters, out var nested);
                variable = nested?.WithTarget((Endpoint e) => e.Returns);
                return variable != null || TryGetSimpleVariable(input, EndpointProperties, config, out variable);
            }

            if (input.StartsWith("customProperties."))
            {
                variable = ForCustomProperty(input["customProperties.".Length..], (Endpoint e) => e.CustomProperties);
                return true;
            }

            if (input.StartsWith("params["))
            {
                if (!TryGetIndex(input, "params[", out var index, out var remainder))
                {
                    return TryGetSimpleVariable(input, EndpointProperties, config, out variable);
                }
                remainder.TryGetPropertyVariable(config, templateParameters, out var nested);
                variable = nested?.WithTarget((Endpoint e) => index < e.Params.Count ? e.Params[index] : null);
                return variable != null || TryGetSimpleVariable(input, EndpointProperties, config, out variable);
            }

            return TryGetSimpleVariable(input, EndpointProperties, config, out variable);
        }

        public bool TryGetPropertyVariable(
            IConfigWithVariables? config,
            IList<TemplateParameter> templateParameters,
            [MaybeNullWhen(false)] out Variable variable
        )
        {
            if (input is "T" or "value")
            {
                variable = ForPreResolvedVariable(
                    input == "T" ? VariableMessage.PropertyGenericType : VariableMessage.PropertyValue
                );
                return true;
            }

            if (TryGetParameter(input, templateParameters, out var parameter))
            {
                variable = ForParameter(input, parameter);
                return true;
            }

            if (input.StartsWith("parent."))
            {
                var name = input["parent.".Length..];
                if (
                    !name.TryGetClassVariable(config, templateParameters, out variable)
                    && !name.TryGetEndpointVariable(config, templateParameters, out variable)
                )
                {
                    return TryGetSimpleVariable(input, PropertyProperties, config, out variable);
                }
                variable = ParentVariable(variable, name, templateParameters);
                return true;
            }

            if (input.StartsWith("class."))
            {
                input["class.".Length..].TryGetClassVariable(config, templateParameters, out var nested);
                variable = nested?.WithTarget((IProperty p) => p.Class ?? p.OriginalProperty?.Class);
                return variable != null || TryGetSimpleVariable(input, PropertyProperties, config, out variable);
            }

            if (input.StartsWith("endpoint."))
            {
                input["endpoint.".Length..].TryGetEndpointVariable(config, templateParameters, out var nested);
                variable = nested?.WithTarget((IProperty p) => p.Endpoint);
                return variable != null || TryGetSimpleVariable(input, PropertyProperties, config, out variable);
            }

            if (input.StartsWith("domain."))
            {
                input["domain.".Length..].TryGetDomainVariable(config, templateParameters, out var nested);
                variable = nested?.WithTarget((IProperty p) => p.Domain?.Domain);
                return variable != null || TryGetSimpleVariable(input, PropertyProperties, config, out variable);
            }

            if (input.StartsWith("customProperties."))
            {
                variable = ForCustomProperty(input["customProperties.".Length..], (IProperty p) => p.CustomProperties);
                return true;
            }

            if (input.StartsWith("association."))
            {
                input["association.".Length..].TryGetClassVariable(config, templateParameters, out var nested);
                variable = nested?.WithTarget((IProperty p) => p.Association);
                return variable != null || TryGetSimpleVariable(input, PropertyProperties, config, out variable);
            }

            if (input.StartsWith("composition."))
            {
                input["composition.".Length..].TryGetClassVariable(config, templateParameters, out var nested);
                variable = nested?.WithTarget((IProperty p) => p.Composition);
                return variable != null || TryGetSimpleVariable(input, PropertyProperties, config, out variable);
            }

            return TryGetSimpleVariable(input, PropertyProperties, config, out variable);
        }
    }

    private static Variable ParentVariable(Variable variable, string name, IList<TemplateParameter> parameters)
    {
        return variable.WithResolve(
            (target, watcher, tag, values) =>
            {
                var parent = ((IProperty)target).Parent;
                Variable? parentVariable = null;
                var found = parent switch
                {
                    Class => name.TryGetClassVariable(watcher, parameters, out parentVariable),
                    Endpoint => name.TryGetEndpointVariable(watcher, parameters, out parentVariable),
                    _ => false,
                };
                return found ? parentVariable!.Resolve(parent, watcher, tag, values) : null;
            }
        );
    }

    private static bool TryGetIndex(string input, string prefix, out int index, out string remainder)
    {
        var end = input.IndexOf(']', prefix.Length);
        index = 0;
        remainder = string.Empty;
        if (
            end < 0
            || end + 1 >= input.Length
            || input[end + 1] != '.'
            || !int.TryParse(input[prefix.Length..end], out index)
            || index < 0
        )
        {
            return false;
        }

        remainder = input[(end + 2)..];
        return true;
    }

    private static bool TryGetParameter(
        string input,
        IList<TemplateParameter> parameters,
        [NotNullWhen(true)] out TemplateParameter? parameter
    )
    {
        parameter = parameters.FirstOrDefault(p => p.Name == input)
            ?? parameters.FirstOrDefault(p => Regex.IsMatch(input, $@"^{Regex.Escape(p.Name.Value)}\[[0-9]+\]$"));
        return parameter != null;
    }

    private static bool TryGetSimpleVariable(
        string input,
        Dictionary<string, Variable> definitions,
        IConfigWithVariables? config,
        [MaybeNullWhen(false)] out Variable variable
    )
    {
        if (definitions.TryGetValue(input, out variable))
        {
            return true;
        }

        if (config?.GlobalVariables.TryGetValue(input, out var global) == true)
        {
            variable = global;
            return true;
        }

        if (config?.TagVariables.TryGetValue(input, out var tagged) == true)
        {
            variable = tagged;
            return true;
        }

        variable = null;
        return false;
    }
}
