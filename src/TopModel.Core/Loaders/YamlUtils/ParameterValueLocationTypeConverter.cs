using TopModel.Core.FileModel;
using TopModel.Utils;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.Serialization;

namespace TopModel.Core.Loaders.YamlUtils;

internal class ParameterValueLocationTypeConverter : IYamlTypeConverter
{
    /// <inheritdoc cref="IYamlTypeConverter.Accepts" />
    public bool Accepts(Type type) => type == typeof(ParameterValueLocation);

    /// <inheritdoc cref="IYamlTypeConverter.ReadYaml" />
    public object ReadYaml(IParser parser, Type type, ObjectDeserializer rootDeserializer)
    {
        if (parser.Current is Scalar scalar)
        {
            parser.Consume<Scalar>();
            return new ParameterValueLocation(new StringWithVariables(scalar));
        }

        if (parser.Current is SequenceStart)
        {
            var values = new List<StringWithVariables>();
            parser.ConsumeSequence(() => values.Add(new StringWithVariables(parser.Consume<Scalar>())));
            return new ParameterValueLocation(values);
        }

        throw new YamlException(CoreMessage.ParameterValueInvalid.GetMessage());
    }

    /// <inheritdoc cref="IYamlTypeConverter.WriteYaml" />
    public void WriteYaml(IEmitter emitter, object? value, Type type, ObjectSerializer serializer)
    {
        throw new NotSupportedException();
    }
}
