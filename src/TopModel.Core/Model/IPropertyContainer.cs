using TopModel.Core.FileModel;

namespace TopModel.Core.Model;

public interface IPropertyContainer : IAnnotationContainer
{
    ModelFile ModelFile { get; }

    IEnumerable<string> Tags { get; }

    LocatedString Name { get; }

    string NamePascal { get; }

    string NameCamel { get; }

    Namespace Namespace { get; }

    IList<DecoratorInstance> Decorators { get; }

    IList<DecoratorReference> DecoratorReferences { get; }

    IList<DecoratorInstance> ExcludedDecorators { get; }

    IList<DecoratorReference> ExcludedDecoratorReferences { get; }

    IList<IProperty> Properties { get; }

    IList<AnnotationInstance> PropertyAnnotations { get; }

    IList<AnnotationReference> PropertyAnnotationReferences { get; }

    bool PreservePropertyCasing { get; }

    IList<PropertySource>? PropertySourceOrder { get; }
}
