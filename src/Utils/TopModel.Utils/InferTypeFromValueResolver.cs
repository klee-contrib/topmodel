using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.Serialization;

namespace TopModel.Utils;

public class InferTypeFromValueResolver(IEnumerable<IYamlTypeConverter> typeConverters) : INodeTypeResolver
{
    /// <inheritdoc cref="INodeTypeResolver.Resolve" />
    public bool Resolve(NodeEvent? nodeEvent, ref Type currentType)
    {
        var expectedType = currentType;
        if (typeConverters.Any(converter => converter.Accepts(expectedType)))
        {
            return false;
        }

        if (nodeEvent is Scalar scalar)
        {
            if (bool.TryParse(scalar.Value, out var _))
            {
                currentType = typeof(bool);
                return true;
            }

            if (
                int.TryParse(scalar.Value, out var _)
                && scalar.Style == ScalarStyle.Plain
                && !scalar.Value.StartsWith('0')
            )
            {
                currentType = typeof(int);
                return true;
            }
        }

        return false;
    }
}
