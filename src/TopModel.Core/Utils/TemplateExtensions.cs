using System.Text.RegularExpressions;
using TopModel.Core.Model;
using TopModel.Utils;

namespace TopModel.Core.Utils;

public static class TemplateExtensions
{
    extension(string template)
    {
        public string ParseTemplate(IProperty p, WatcherConfigBase? config, string tag)
        {
            return template.ParseTemplate(
                p,
                p.Domain?.TemplateParameters ?? [],
                p.Domain?.Parameters ?? new Dictionary<string, ParameterValue>(),
                config,
                tag
            );
        }

        public string ParseTemplate(
            IProperty p,
            IList<TemplateParameter> templateParameters,
            IDictionary<string, ParameterValue> parameterValues,
            WatcherConfigBase? config,
            string tag
        )
        {
            if (string.IsNullOrEmpty(template) || !template.Contains('{'))
            {
                return template;
            }

            string result = template;
            foreach (var t in template.Variables)
            {
                result = result.Replace(
                    t.Value,
                    t.Value.Trim('{', '}').ResolveVariable(p, templateParameters, parameterValues, config, tag)
                );
            }

            return result;
        }

        public string ParseTemplate(
            IPropertyContainer c,
            IList<TemplateParameter> templateParameters,
            IDictionary<string, ParameterValue> parameterValues,
            WatcherConfigBase? config,
            string tag
        )
        {
            if (string.IsNullOrEmpty(template) || !template.Contains('{'))
            {
                return template;
            }

            string result = template;
            foreach (var t in template.Variables)
            {
                result = result.Replace(
                    t.Value,
                    t.Value.Trim('{', '}').ResolveVariable(c, templateParameters, parameterValues, config, tag)
                );
            }

            return result;
        }

        public string ParseTemplate(Domain domainFrom, Domain domainTo, WatcherConfigBase? config, string tag)
        {
            if (string.IsNullOrEmpty(template) || !template.Contains('{'))
            {
                return template;
            }

            var result = template;
            foreach (var t in template.Variables)
            {
                result = result.Replace(
                    t.Value,
                    t.Value.Trim('{', '}').ResolveVariable(domainFrom, domainTo, config, tag)
                );
            }

            return result;
        }
    }

    extension(ParameterValue value)
    {
        public ParameterValue ParseTemplate(IProperty property, WatcherConfigBase? config, string tag)
        {
            return value switch
            {
                string text => new(text.ParseTemplate(property, config, tag)),
                IList<string> items => new(items.Select(item => item.ParseTemplate(property, config, tag)).ToList()),
            };
        }

        public ParameterValue ParseTemplate(
            IPropertyContainer container,
            IList<TemplateParameter> templateParameters,
            IDictionary<string, ParameterValue> parameterValues,
            WatcherConfigBase config,
            string tag
        )
        {
            return value switch
            {
                string text => new(text.ParseTemplate(container, templateParameters, parameterValues, config, tag)),
                IList<string> items => new(
                    items
                        .Select(item => item.ParseTemplate(container, templateParameters, parameterValues, config, tag))
                        .ToList()
                ),
            };
        }
    }

    extension(string input)
    {
        internal bool HasVariable => input.Variables.Any();

        private IEnumerable<Match> Variables
        {
            get
            {
                var regex = new Regex(@"(\{[$a-zA-Z0-9:.\[\]]+\})");
                return regex.Matches(input).Cast<Match>();
            }
        }

        private string ResolveVariable(
            IProperty p,
            IList<TemplateParameter> templateParameters,
            IDictionary<string, ParameterValue> parameterValues,
            WatcherConfigBase? config,
            string tag
        )
        {
            return ResolveVariableValue(input, p, templateParameters, parameterValues, config, tag);
        }

        private string ResolveVariable(
            IPropertyContainer container,
            IList<TemplateParameter> templateParameters,
            IDictionary<string, ParameterValue> parameterValues,
            WatcherConfigBase? config,
            string tag
        )
        {
            return ResolveVariableValue(input, container, templateParameters, parameterValues, config, tag);
        }

        private string ResolveVariable(Domain domainFrom, Domain domainTo, WatcherConfigBase? config, string tag)
        {
            if (input.StartsWith("from."))
            {
                return ResolveVariableValue(
                    input,
                    domainFrom,
                    [],
                    new Dictionary<string, ParameterValue>(),
                    config,
                    tag,
                    "from."
                );
            }

            return input.StartsWith("to.")
                ? ResolveVariableValue(
                    input,
                    domainTo,
                    [],
                    new Dictionary<string, ParameterValue>(),
                    config,
                    tag,
                    "to."
                )
                : $"{{{input}}}";
        }
    }

    extension(string value)
    {
        public string Transform(string input)
        {
            if (input.Contains(':'))
            {
                foreach (var transformName in input.Split(':').Skip(1))
                {
                    switch (transformName)
                    {
                        case "camel":
                            value = value.ApplyTransform(v => v.ToCamelCase());
                            break;
                        case "constant":
                            value = value.ApplyTransform(v => v.ToConstantCase());
                            break;
                        case "kebab":
                            value = value.ApplyTransform(v => v.ToKebabCase());
                            break;
                        case "lower":
                            value = value.ApplyTransform(v => v.ToLower());
                            break;
                        case "pascal":
                            value = value.ApplyTransform(v => v.ToPascalCase());
                            break;
                        case "snake":
                            value = value.ApplyTransform(v => v.ToSnakeCase());
                            break;
                        case "upper":
                            value = value.ApplyTransform(v => v.ToUpper());
                            break;
                        case "dquote":
                            value = value.ApplyTransform(v =>
                                v.Length >= 2 && v[0] == '"' && v[^1] == '"' ? v : $"\"{v}\""
                            );
                            break;
                        case "squote":
                            value = value.ApplyTransform(v =>
                                v.Length >= 2 && v[0] == '\'' && v[^1] == '\'' ? v : $"'{v}'"
                            );
                            break;
                        case "trim":
                            value = value.ApplyTransform(v => v.Trim(), isTrim: true);
                            break;
                        case "flat":
                            value = value.ToFlat();
                            break;
                        case "path":
                            value = value.ToPath();
                            break;
                        case "head":
                            value = value.Split('/', '\\', '.')[0];
                            break;
                        case "last":
                            value = value.Split('/', '\\', '.')[^1];
                            break;
                        case "tail":
                            value = value.Any(c => c == '/' || c == '\\' || c == '.')
                                ? string.Concat(value.SkipWhile(v => v != '/' && v != '\\' && v != '.'))[1..]
                                : string.Empty;
                            break;
                        default:
                            break;
                    }
                }
            }

            return value;
        }
    }

    private static string ResolveVariableValue(
        string input,
        object target,
        IList<TemplateParameter> parameters,
        IDictionary<string, ParameterValue> values,
        WatcherConfigBase? config,
        string tag,
        string prefix = ""
    )
    {
        var name = input[prefix.Length..].Split(':')[0];
        Variable? variable = null;
        var found = target switch
        {
            Class => name.TryGetClassVariable(config, parameters, out variable),
            Endpoint => name.TryGetEndpointVariable(config, parameters, out variable),
            IProperty => name.TryGetPropertyVariable(config, parameters, out variable),
            Domain => name.TryGetDomainVariable(config, parameters, out variable),
            _ => false,
        };
        var resolved = found ? variable!.Resolve(target, config, tag, values) : null;
        return resolved?.Transform(input) ?? $"{{{input}}}";
    }
}
