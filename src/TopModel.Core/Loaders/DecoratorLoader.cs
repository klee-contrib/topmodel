using TopModel.Core.FileModel;
using TopModel.Core.Model;
using TopModel.Core.Model.Implementation;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace TopModel.Core.Loaders;

public class DecoratorLoader(FileChecker fileChecker, PropertyLoader propertyLoader) : ILoader
{
    /// <inheritdoc cref="ILoader.Load" />
    public void Load(Parser parser, ModelFile modelFile, ModelFileLoadConfig config, Declaration declaration)
    {
        var decorator = new Decorator(declaration) { ModelFile = modelFile, Namespace = modelFile.Namespace };
        modelFile.Decorators.Add(decorator);

        parser.ConsumeMapping(prop =>
        {
            _ = parser.TryConsume<Scalar>(out var value);

            switch (prop.Value)
            {
                case "name":
                    decorator.Name = new LocatedString(value!);
                    break;
                case "description":
                    decorator.Description = value!.Value;
                    break;
                case "preservePropertyCasing":
                    decorator.PreservePropertyCasing = value!.Value == "true";
                    break;
                case "propertySourceOrder":
                    decorator.PropertySourceOrder = fileChecker.Deserialize<IList<PropertySource>>(parser);
                    break;
                case "target":
                    decorator.Target = fileChecker.Deserialize<IList<Target>>(parser);
                    break;
                case "global":
                    decorator.Global = value!.Value == "true";
                    break;
                case "decorators":
                    parser.ConsumeSequence(() =>
                    {
                        if (parser.Current is MappingStart)
                        {
                            parser.ConsumeMapping(prop =>
                            {
                                var decoratorRef = new DecoratorReference(prop)
                                {
                                    ParameterReferences = fileChecker.Deserialize<
                                        Dictionary<ParameterReference, ParameterValueLocation>
                                    >(parser),
                                };

                                decorator.DecoratorReferences.Add(decoratorRef);
                            });
                        }
                        else
                        {
                            decorator.DecoratorReferences.Add(new DecoratorReference(parser.Consume<Scalar>()));
                        }
                    });
                    break;
                case "excludedDecorators":
                    parser.ConsumeSequence(() =>
                    {
                        decorator.ExcludedDecoratorReferences.Add(new DecoratorReference(parser.Consume<Scalar>()));
                    });
                    break;
                case "annotations":
                    parser.ConsumeSequence(() =>
                    {
                        if (parser.Current is MappingStart)
                        {
                            parser.ConsumeMapping(prop =>
                            {
                                var annotation = new AnnotationReference(prop)
                                {
                                    ParameterReferences = fileChecker.Deserialize<
                                        Dictionary<ParameterReference, ParameterValueLocation>
                                    >(parser),
                                };

                                decorator.AnnotationReferences.Add(annotation);
                            });
                        }
                        else
                        {
                            decorator.AnnotationReferences.Add(new AnnotationReference(parser.Consume<Scalar>()));
                        }
                    });
                    break;
                case "excludedAnnotations":
                    parser.ConsumeSequence(() =>
                    {
                        decorator.ExcludedAnnotationReferences.Add(new AnnotationReference(parser.Consume<Scalar>()));
                    });
                    break;
                case "propertyAnnotations":
                    parser.ConsumeSequence(() =>
                    {
                        if (parser.Current is MappingStart)
                        {
                            parser.ConsumeMapping(prop =>
                            {
                                var annotation = new AnnotationReference(prop)
                                {
                                    ParameterReferences = fileChecker.Deserialize<
                                        Dictionary<ParameterReference, ParameterValueLocation>
                                    >(parser),
                                };

                                decorator.PropertyAnnotationReferences.Add(annotation);
                            });
                        }
                        else
                        {
                            decorator.PropertyAnnotationReferences.Add(
                                new AnnotationReference(parser.Consume<Scalar>())
                            );
                        }
                    });
                    break;
                case "properties":
                    parser.ConsumeSequence(() =>
                    {
                        decorator.OwnProperties.Add(propertyLoader.Load(parser, decorator, config));
                    });
                    break;
                case "parameters":
                    decorator.TemplateParameters = fileChecker.Deserialize<IList<TemplateParameter>>(parser);
                    foreach (var param in decorator.TemplateParameters)
                    {
                        param.Decorator = decorator;
                    }

                    break;
                default:
                    decorator.Implementations[prop.Value] = fileChecker.Deserialize<IList<DecoratorImplementation>>(
                        parser
                    );
                    break;
            }
        });

        foreach (var prop in decorator.OwnProperties)
        {
            prop.Decorator = decorator;
        }
    }
}
