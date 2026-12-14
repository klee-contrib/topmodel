using TopModel.Core.FileModel;
using TopModel.Core.Model;
using YamlDotNet.Core;
using YamlDotNet.Serialization;

namespace TopModel.Core.Loaders.YamlUtils;

internal class TemplateParameterTypeConverter : IYamlTypeConverter
{
    /// <inheritdoc cref="IYamlTypeConverter.Accepts" />
    public bool Accepts(Type type) => type == typeof(TemplateParameter);

    /// <inheritdoc cref="IYamlTypeConverter.ReadYaml" />
    public object ReadYaml(IParser parser, Type type, ObjectDeserializer rootDeserializer)
    {
        var parameter = (TemplateParameterYaml)rootDeserializer(typeof(TemplateParameterYaml))!;
        return new TemplateParameter
        {
            Name = parameter.Name,
            Comment = parameter.Comment,
            Required = parameter.Required,
            DefaultValue = parameter.DefaultValue?.Value ?? string.Empty,
        };
    }

    /// <inheritdoc cref="IYamlTypeConverter.WriteYaml" />
    public void WriteYaml(IEmitter emitter, object? value, Type type, ObjectSerializer serializer)
    {
        throw new NotSupportedException();
    }

    internal class TemplateParameterYaml
    {
        public required LocatedString Name { get; init; }

        public required string Comment { get; init; }

        public required bool Required { get; init; }

        public LocatedString? DefaultValue { get; init; }
    }
}
