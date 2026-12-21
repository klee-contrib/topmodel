using TopModel.Core.FileModel;
using TopModel.Core.Model;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace TopModel.Core.Loaders;

public class EndpointLoader(FileChecker fileChecker, PropertyLoader propertyLoader) : ILoader
{
    /// <inheritdoc cref="ILoader.Load" />
    public void Load(Parser parser, ModelFile modelFile, ModelFileLoadConfig config, Declaration declaration)
    {
        var endpoint = new Endpoint(declaration) { ModelFile = modelFile, Namespace = modelFile.Namespace };
        modelFile.Endpoints.Add(endpoint);

        parser.ConsumeMapping(prop =>
        {
            parser.TryConsume<Scalar>(out var value);

            switch (prop.Value)
            {
                case "tags":
                    parser.ConsumeSequence(() => endpoint.OwnTags.Add(parser.Consume<Scalar>().Value));
                    break;
                case "name":
                    endpoint.Name = new LocatedString(value!);
                    break;
                case "method":
                    endpoint.Method = value!.Value;
                    break;
                case "route":
                    endpoint.Route = new StringWithVariables(value!);
                    break;
                case "description":
                    endpoint.Description = value!.Value;
                    break;
                case "preservePropertyCasing":
                    endpoint.PreservePropertyCasing = value!.Value == "true";
                    break;
                case "propertySourceOrder":
                    endpoint.PropertySourceOrder = fileChecker.Deserialize<IList<PropertySource>>(parser);
                    break;
                case "params":
                    parser.ConsumeSequence(() =>
                    {
                        var property = propertyLoader.Load(parser, endpoint, config);
                        property.Endpoint = endpoint;
                        endpoint.OwnParams.Add(property);
                    });
                    break;
                case "returns":
                    endpoint.OwnReturns = propertyLoader.Load(parser, endpoint, config);
                    endpoint.OwnReturns.Endpoint = endpoint;
                    break;
                case "decorators":
                    parser.ConsumeSequence(() =>
                    {
                        if (parser.Current is MappingStart)
                        {
                            parser.ConsumeMapping(prop =>
                            {
                                var decorator = new DecoratorReference(prop)
                                {
                                    ParameterReferences = fileChecker.Deserialize<
                                        Dictionary<ParameterReference, ParameterValueLocation>
                                    >(parser),
                                };

                                endpoint.DecoratorReferences.Add(decorator);
                            });
                        }
                        else
                        {
                            endpoint.DecoratorReferences.Add(new DecoratorReference(parser.Consume<Scalar>()));
                        }
                    });
                    break;
                case "excludedDecorators":
                    parser.ConsumeSequence(() =>
                    {
                        endpoint.ExcludedDecoratorReferences.Add(new DecoratorReference(parser.Consume<Scalar>()));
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

                                endpoint.AnnotationReferences.Add(annotation);
                            });
                        }
                        else
                        {
                            endpoint.AnnotationReferences.Add(new AnnotationReference(parser.Consume<Scalar>()));
                        }
                    });
                    break;
                case "excludedAnnotations":
                    parser.ConsumeSequence(() =>
                    {
                        endpoint.ExcludedAnnotationReferences.Add(new AnnotationReference(parser.Consume<Scalar>()));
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

                                endpoint.PropertyAnnotationReferences.Add(annotation);
                            });
                        }
                        else
                        {
                            endpoint.PropertyAnnotationReferences.Add(
                                new AnnotationReference(parser.Consume<Scalar>())
                            );
                        }
                    });
                    break;
                case "customProperties":
                    parser.ConsumeMapping(prop =>
                        endpoint.CustomProperties.Add(prop.Value, parser.Consume<Scalar>().Value)
                    );
                    break;
                default:
                    throw ModelException.From(
                        CoreMessage.PropertyInvalidForEndpoint,
                        endpoint,
                        new Declaration(prop),
                        prop.Value
                    );
            }
        });
    }
}
