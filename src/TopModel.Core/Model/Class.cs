using TopModel.Core.FileModel;
using TopModel.Utils;

namespace TopModel.Core.Model;

public class Class(Declaration declaration) : IPropertyContainer
{
    private string? _pluralName;

    public LocatedString? Trigram { get; internal set; }

    public LocatedString Name { get; internal set; } = null!;

    public string NamePascal => Name.Value.ToPascalCase(strictIfUppercase: true);

    public string NameCamel => Name.Value.ToCamelCase(strictIfUppercase: true);

    public string SqlName { get; internal set; } = null!;

    public string Comment { get; internal set; } = null!;

    public required ModelFile ModelFile { get; init; }

    public IEnumerable<string> Tags => ModelFile.Tags.Concat(OwnTags).Distinct();

    public Class? Extends { get; internal set; }

    public IList<DecoratorInstance> Decorators { get; } = [];

    public IList<DecoratorInstance> ExcludedDecorators { get; } = [];

    public IList<Class> Implements { get; } = [];

    public IList<AnnotationInstance> Annotations { get; } = [];

    public IList<AnnotationInstance> ExcludedAnnotations { get; } = [];

    public IList<AnnotationInstance> PropertyAnnotations { get; } = [];

    public string? Label { get; internal set; }

    public bool Reference { get; internal set; }

    public ClassType Type { get; internal set; }

    public bool Readonly { get; internal set; }

    public InheritanceStrategy InheritanceStrategy { get; internal set; } = InheritanceStrategy.JoinedTables;

    public IProperty? OrderProperty { get; internal set; }

    public IProperty? DefaultProperty { get; internal set; }

    public IProperty? FlagProperty { get; internal set; }

    public IProperty? LocaleProperty { get; internal set; }

    public IProperty? DiscriminatorProperty { get; internal set; }

    public string? DiscriminatorValue { get; internal set; }

    public IList<IProperty> Properties { get; } = [];

    public IList<IProperty> ExtendedProperties =>
        Extends != null
            ? [.. Extends.ExtendedProperties.Select(p => new InheritedProperty(p, this)), .. Properties]
            : Properties;

    public bool PreservePropertyCasing { get; internal set; }

    public required Namespace Namespace { get; init; }

    public IEnumerable<IProperty> PrimaryKey => Properties.Where(p => p.PrimaryKey);

    public IProperty? ReferenceKey =>
        PrimaryKey.Count() <= 1
            ? PrimaryKey.SingleOrDefault()
                ?? Extends?.PrimaryKey.SingleOrDefault()
                ?? Properties.FirstOrDefault(p => p.Unique)
            : null;

    public IProperty? EnumKey => Enum != null ? ReferenceKey : null;

    public EnumMode? Enum { get; internal set; }

    public bool Translation { get; internal set; }

    public IList<ClassValue> Values { get; } = [];

    public IList<IndexDefinition> Indexes { get; } = [];

    public IList<FromMapper> FromMappers { get; } = [];

    public IEnumerable<IProperty> FromMapperProperties =>
        FromMappers.SelectMany(fm => fm.PropertyParams.Select(pp => pp.Property));

    public IList<ClassMappings> ToMappers { get; } = [];

    public IDictionary<string, string> CustomProperties { get; internal set; } = new Dictionary<string, string>();

    public string PluralName
    {
        get => _pluralName ?? (Name.EndsWith("s") ? Name : $"{Name}s");
        set => _pluralName = value;
    }

    public string PluralNameCamel => PluralName.ToCamelCase();

    public string PluralNamePascal => PluralName.ToPascalCase();

    public bool IsPersistent => Properties.Any(p => p.PrimaryKey) || Extends != null && Extends.IsPersistent;

    public ClassReference? ExtendsReference { get; internal set; }

    public PropertyReference? OrderPropertyReference { get; internal set; }

    public PropertyReference? DefaultPropertyReference { get; internal set; }

    public PropertyReference? FlagPropertyReference { get; internal set; }

    public PropertyReference? LocalePropertyReference { get; internal set; }

    public PropertyReference? DiscriminatorPropertyReference { get; internal set; }

    public IList<DecoratorReference> DecoratorReferences { get; internal set; } = [];

    public IList<DecoratorReference> ExcludedDecoratorReferences { get; internal set; } = [];

    public IList<ClassReference> ImplementReferences { get; internal set; } = [];

    public IList<AnnotationReference> AnnotationReferences { get; internal set; } = [];

    public IList<AnnotationReference> ExcludedAnnotationReferences { get; internal set; } = [];

    public IList<AnnotationReference> PropertyAnnotationReferences { get; internal set; } = [];

    public IDictionary<Declaration, IDictionary<PropertyReference, string>> ValueReferences { get; internal set; } =
        new Dictionary<Declaration, IDictionary<PropertyReference, string>>();

    public IList<PropertySource> PropertySourceOrder { get; internal set; } =
    [PropertySource.Properties, PropertySource.Implements, PropertySource.Decorators];

    internal LocatedString? EnumOverride { get; set; }

    internal IList<IProperty> OwnProperties { get; } = [];

    internal IEnumerable<IProperty> FromMapperOwnProperties =>
        FromMappers.SelectMany(fm => fm.OwnPropertyParams.Select(pp => pp.Property));

    internal Declaration Declaration { get; } = declaration;

    internal IList<string> OwnTags { get; set; } = [];

    public bool Inherit(Class classe) => this == classe || Extends != null && Extends.Inherit(classe);

    public override string ToString()
    {
        return Name;
    }
}
