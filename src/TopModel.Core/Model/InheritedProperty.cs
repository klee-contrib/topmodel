using TopModel.Core.FileModel;

namespace TopModel.Core.Model;

internal readonly struct InheritedProperty(IProperty property, Class classe) : IProperty
{
    public IProperty Property => property is InheritedProperty ip ? ip.Property : property;

    public IList<NameSegment> NameSegments => property.NameSegments;

    public IList<NameSegment> PropertyNameSegments => property.PropertyNameSegments;

    public string SqlName => property.SqlName;

    public string? Label => property.Label;

    public bool PrimaryKey => property.PrimaryKey;

    public bool Required => property.Required;

    public DomainInstance Domain => property.Domain;

    public DomainReference? DomainReference => property.DomainReference;

    public string Comment => property.Comment;

    public string? DefaultValue => property.DefaultValue;

    public bool Readonly => property.Readonly;

    public LocatedString? Trigram => property.Trigram;

    public ParamLocation? ParamLocation => property.ParamLocation;

    public string? FinalTrigram => property.FinalTrigram;

    public IDictionary<string, string> CustomProperties => property.CustomProperties;

    public IList<string>? Tags => property.Tags;

    public IProperty? SourceProperty => property.SourceProperty;

    public IEnumerable<(Reference Reference, object Target)> References => property.References;

    public IList<AnnotationInstance> Annotations => property.Annotations;

    public IList<AnnotationReference> AnnotationReferences => property.AnnotationReferences;

    public IList<AnnotationInstance> ExcludedAnnotations => property.ExcludedAnnotations;

    public IList<AnnotationReference> ExcludedAnnotationReferences => property.ExcludedAnnotationReferences;

    public Class Class
    {
        get => classe;
        set => throw new NotSupportedException();
    }

    public Endpoint? Endpoint
    {
        get => null;
        set => throw new NotSupportedException();
    }

    public Decorator? Decorator
    {
        get => null;
        set => throw new NotSupportedException();
    }

    public PropertyMapping? PropertyMapping
    {
        get => null;
        set => throw new NotSupportedException();
    }

    public ParamLocation? OwnLocation => property.OwnLocation;

    /// <inheritdoc cref="IProperty.CloneDefinition" />
    public IProperty CloneDefinition()
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc cref="IProperty.CloneForContainer" />
    public IProperty CloneForContainer(IPropertyContainer container)
    {
        return property.CloneForContainer(container);
    }

    public override string ToString()
    {
        return $"{this.Name} ({Property.Class})";
    }
}
