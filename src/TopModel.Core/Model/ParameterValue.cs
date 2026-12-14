using TopModel.Core.FileModel;

namespace TopModel.Core.Model;

public readonly union ParameterValue(string, IList<string>)
{
    public static ParameterValue FromLocation(ParameterValueLocation location)
    {
        return location switch
        {
            StringWithVariables single => new(single.Value),
            IList<StringWithVariables> multiple => new(multiple.Select(s => s.Value).ToList()),
        };
    }
}
