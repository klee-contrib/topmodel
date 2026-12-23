using TopModel.Core.Model;

namespace TopModel.Core;

public interface IConfigWithVariables
{
    IDictionary<string, Variable> GlobalVariables { get; }

    IDictionary<string, Variable> TagVariables { get; }
}
