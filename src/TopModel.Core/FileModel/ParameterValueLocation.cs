namespace TopModel.Core.FileModel;

public readonly union ParameterValueLocation(StringWithVariables, IList<StringWithVariables>)
{
    public IEnumerable<ParameterReference> Variables =>
        this switch
        {
            StringWithVariables single => single.Variables,
            IList<StringWithVariables> multiple => multiple.SelectMany(m => m.Variables),
        };

    public IEnumerable<TransformReference> Transforms =>
        this switch
        {
            StringWithVariables single => single.Transforms,
            IList<StringWithVariables> multiple => multiple.SelectMany(m => m.Transforms),
        };
}
