using TopModel.Core.FileModel;
using TopModel.Core.Model;
using TopModel.Core.Utils;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace TopModel.Core.Loaders;

public class PropertyLoader(FileChecker fileChecker)
{
    public IProperty Load(Parser parser, IPropertyContainer container, ModelFileLoadConfig config)
    {
        parser.Consume<MappingStart>();
        switch (parser.Current)
        {
            case Scalar { Value: "name" } s:
                var rp = new RegularProperty(new Declaration(s));

                while (parser.Current is not MappingEnd)
                {
                    var propScalar = parser.Consume<Scalar>();
                    var prop = propScalar.Value;
                    _ = parser.TryConsume<Scalar>(out var value);

                    switch (prop)
                    {
                        case "name":
                            rp.OwnName = new LocatedString(value!);
                            break;
                        case "label":
                            rp.Label = value!.Value;
                            break;
                        case "primaryKey":
                            rp.PrimaryKey = value!.Value == "true";
                            break;
                        case "required":
                            rp.Required = value!.Value == "true";
                            break;
                        case "readonly":
                            rp.Readonly = value!.Value == "true";
                            break;
                        case "domain":
                            rp.DomainReference = parser.ConsumeDomain(fileChecker, value);
                            break;
                        case "defaultValue":
                            rp.DefaultValue = value!.Value;
                            break;
                        case "comment":
                            rp.Comment = value!.Value;
                            break;
                        case "trigram":
                            rp.Trigram = new LocatedString(value!);
                            break;
                        case "paramLocation":
                            rp.ParamLocation = fileChecker.Deserialize<ParamLocation>(value!.Value);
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

                                        rp.AnnotationReferences.Add(annotation);
                                    });
                                }
                                else
                                {
                                    rp.AnnotationReferences.Add(new AnnotationReference(parser.Consume<Scalar>()));
                                }
                            });
                            break;
                        case "excludedAnnotations":
                            parser.ConsumeSequence(() =>
                            {
                                rp.ExcludedAnnotationReferences.Add(new AnnotationReference(parser.Consume<Scalar>()));
                            });
                            break;
                        case "customProperties":
                            parser.ConsumeMapping(prop =>
                                rp.CustomProperties.Add(prop.Value, parser.Consume<Scalar>().Value)
                            );
                            break;
                        case "tags":
                            rp.Tags = fileChecker.Deserialize<IList<string>>(parser);
                            break;
                        default:
                            throw ModelException.From(
                                CoreMessage.PropertyInvalidForProperty,
                                container,
                                new Declaration(propScalar),
                                prop
                            );
                    }
                }

                if (rp.PrimaryKey)
                {
                    rp.Required = true;
                }

                parser.Consume<MappingEnd>();
                return rp;

            case Scalar { Value: "association" } s:
                var ap = new AssociationProperty(new Declaration(s))
                {
                    DefaultAssociationUseClass = config.DefaultAssociationUseClass,
                };

                while (parser.Current is not MappingEnd)
                {
                    var prop = parser.Consume<Scalar>();
                    _ = parser.TryConsume<Scalar>(out var value);

                    switch (prop.Value)
                    {
                        case "association":
                            ap.Reference = new ClassReference(value!);
                            break;
                        case "role":
                            ap.Role = new LocatedString(value!);
                            break;
                        case "multiple":
                            ap.Multiple = value!.Value == "true";
                            break;
                        case "as":
                            ap.As = value!.Value;
                            break;
                        case "useClass":
                            ap.UseClass = value!.Value == "true";
                            break;
                        case "label":
                            ap.Label = value!.Value;
                            break;
                        case "required":
                            ap.Required = value!.Value == "true";
                            break;
                        case "primaryKey":
                            ap.PrimaryKey = value!.Value == "true";
                            break;
                        case "readonly":
                            ap.Readonly = value!.Value == "true";
                            break;
                        case "defaultValue":
                            ap.DefaultValue = value!.Value;
                            break;
                        case "paramLocation":
                            ap.ParamLocation = fileChecker.Deserialize<ParamLocation>(value!.Value);
                            break;
                        case "withReverse":
                            if (value?.Value != "false")
                            {
                                ap.WithReverse = new(new Declaration(prop)) { Property = ap };

#pragma warning disable S3247
                                if (parser.Current is MappingStart)
                                {
                                    parser.ConsumeMapping(prop =>
                                    {
                                        _ = parser.TryConsume<Scalar>(out var rValue);

                                        switch (prop.Value)
                                        {
                                            case "className":
                                                ap.WithReverse.ClassName = new LocatedString(rValue!);
                                                break;
                                            case "label":
                                                ap.WithReverse.Label = rValue!.Value;
                                                break;
                                            case "comment":
                                                ap.WithReverse.Comment = rValue!.Value;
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
                                                                    Dictionary<
                                                                        ParameterReference,
                                                                        ParameterValueLocation
                                                                    >
                                                                >(parser),
                                                            };

                                                            ap.WithReverse.AnnotationReferences.Add(annotation);
                                                        });
                                                    }
                                                    else
                                                    {
                                                        ap.WithReverse.AnnotationReferences.Add(
                                                            new AnnotationReference(parser.Consume<Scalar>())
                                                        );
                                                    }
                                                });
                                                break;
                                            case "excludedAnnotations":
                                                parser.ConsumeSequence(() =>
                                                {
                                                    ap.WithReverse.ExcludedAnnotationReferences.Add(
                                                        new AnnotationReference(parser.Consume<Scalar>())
                                                    );
                                                });
                                                break;
                                        }
                                    });
                                }
#pragma warning restore S3247
                            }
                            break;
                        case "comment":
                            ap.Comment = value!.Value;
                            break;
                        case "property":
                            ap.PropertyReference = new PropertyReference(value!);
                            break;
                        case "trigram":
                            ap.Trigram = new LocatedString(value!);
                            break;
                        case "className":
                            ap.ClassName = new LocatedString(value!);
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

                                        ap.AnnotationReferences.Add(annotation);
                                    });
                                }
                                else
                                {
                                    ap.AnnotationReferences.Add(new AnnotationReference(parser.Consume<Scalar>()));
                                }
                            });
                            break;

                        case "excludedAnnotations":
                            parser.ConsumeSequence(() =>
                            {
                                ap.ExcludedAnnotationReferences.Add(new AnnotationReference(parser.Consume<Scalar>()));
                            });
                            break;
                        case "customProperties":
                            parser.ConsumeMapping(prop =>
                                ap.CustomProperties.Add(prop.Value, parser.Consume<Scalar>().Value)
                            );
                            break;
                        case "tags":
                            ap.Tags = fileChecker.Deserialize<IList<string>>(parser);
                            break;
                        default:
                            throw ModelException.From(
                                CoreMessage.PropertyInvalidForProperty,
                                container,
                                new Declaration(prop),
                                prop.Value
                            );
                    }
                }

                if (ap.PrimaryKey)
                {
                    ap.Required = true;
                }

                parser.Consume<MappingEnd>();

                if (ap.Multiple && ap.WithReverse == null)
                {
                    ap.WithReverse = new(ap.Declaration) { Property = ap };
                }

                return ap;

            case Scalar { Value: "composition" } s:
                var cp = new CompositionProperty(new Declaration(s));

                while (parser.Current is not MappingEnd)
                {
                    var propScalar = parser.Consume<Scalar>();
                    var prop = propScalar.Value;
                    _ = parser.TryConsume<Scalar>(out var value);

                    switch (prop)
                    {
                        case "composition":
                            cp.Reference = new ClassReference(value!);
                            break;
                        case "name":
                            cp.OwnName = new LocatedString(value!);
                            break;
                        case "label":
                            cp.Label = value!.Value;
                            break;
                        case "domain":
                            cp.DomainReference = parser.ConsumeDomain(fileChecker, value);
                            break;
                        case "comment":
                            cp.Comment = value!.Value;
                            break;
                        case "readonly":
                            cp.Readonly = value!.Value == "true";
                            break;
                        case "required":
                            cp.Required = value!.Value == "true";
                            break;
                        case "trigram":
                            cp.Trigram = new LocatedString(value!);
                            break;
                        case "paramLocation":
                            cp.ParamLocation = fileChecker.Deserialize<ParamLocation>(value!.Value);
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

                                        cp.AnnotationReferences.Add(annotation);
                                    });
                                }
                                else
                                {
                                    cp.AnnotationReferences.Add(new AnnotationReference(parser.Consume<Scalar>()));
                                }
                            });
                            break;
                        case "excludedAnnotations":
                            parser.ConsumeSequence(() =>
                            {
                                cp.ExcludedAnnotationReferences.Add(new AnnotationReference(parser.Consume<Scalar>()));
                            });
                            break;
                        case "customProperties":
                            parser.ConsumeMapping(prop =>
                                cp.CustomProperties.Add(prop.Value, parser.Consume<Scalar>().Value)
                            );
                            break;
                        case "tags":
                            cp.Tags = fileChecker.Deserialize<IList<string>>(parser);
                            break;
                        default:
                            throw ModelException.From(
                                CoreMessage.PropertyInvalidForProperty,
                                container,
                                new Declaration(propScalar),
                                prop
                            );
                    }
                }

                parser.Consume<MappingEnd>();
                return cp;

            case Scalar { Value: "alias" } s:
                var aliasReference = new AliasReference();

                parser.Consume<Scalar>();
                parser.Consume<MappingStart>();

                while (parser.Current is not MappingEnd)
                {
                    var propScalar = parser.Consume<Scalar>();
                    var prop = propScalar.Value;
                    var next = parser.Consume<ParsingEvent>();

                    switch (prop)
                    {
                        case "class":
                            aliasReference.ClassReference = new ClassReference((Scalar)next);
                            break;
                        case "endpoint":
                            aliasReference.EndpointReference = new EndpointReference((Scalar)next);
                            break;
                        case "decorator":
                            aliasReference.DecoratorReference = new DecoratorReference((Scalar)next);
                            break;
                        case "include" or "property" when next is Scalar pValue:
                            aliasReference.AddInclude(pValue);
                            break;
                        case "exclude" when next is Scalar eValue:
                            aliasReference.AddExclude(eValue);
                            break;
                        case "include" or "property" when next is SequenceStart:
                            while (parser.Current is not SequenceEnd)
                            {
                                aliasReference.AddInclude(parser.Consume<Scalar>());
                            }

                            parser.Consume<SequenceEnd>();
                            break;
                        case "exclude" when next is SequenceStart:
                            while (parser.Current is not SequenceEnd)
                            {
                                aliasReference.AddExclude(parser.Consume<Scalar>());
                            }

                            parser.Consume<SequenceEnd>();
                            break;
                        default:
                            throw ModelException.From(
                                CoreMessage.PropertyInvalidForAlias,
                                container,
                                new Declaration(propScalar),
                                prop
                            );
                    }
                }

                parser.Consume<MappingEnd>();

                var alp = new AliasProperty(new Declaration(s)) { Reference = aliasReference };

                while (parser.Current is not MappingEnd)
                {
                    var propScalar = parser.Consume<Scalar>();
                    var prop = propScalar.Value;
                    _ = parser.TryConsume<Scalar>(out var value);

                    switch (prop)
                    {
                        case "prefix":
                            if (value!.Value == "true" || value.Value == "false")
                            {
                                alp.Prefix = value.Value == "true";
                            }
                            else
                            {
                                alp.Prefix = new LocatedString(value);
                            }
                            break;
                        case "suffix":
                            if (value!.Value == "true" || value.Value == "false")
                            {
                                alp.Suffix = value.Value == "true";
                            }
                            else
                            {
                                alp.Suffix = new LocatedString(value);
                            }
                            break;
                        case "label":
                            alp.Label = value!.Value;
                            break;
                        case "domain":
                            alp.DomainReference = parser.ConsumeDomain(fileChecker, value);
                            break;
                        case "composition":
                            alp.CompositionReference = new ClassReference(value!);
                            break;
                        case "required":
                            alp.Required = value!.Value == "true";
                            break;
                        case "primaryKey":
                            alp.PrimaryKey = value!.Value == "true";
                            break;
                        case "paramLocation":
                            alp.ParamLocation = fileChecker.Deserialize<ParamLocation>(value!.Value);
                            break;
                        case "preservePrimaryKey":
                            alp.PreservePrimaryKey = value!.Value == "true";
                            break;
                        case "preserveTrigram":
                            alp.PreserveTrigram = value!.Value == "true";
                            break;
                        case "discardAssociations":
                            alp.DiscardAssociations = value!.Value == "true";
                            break;
                        case "readonly":
                            alp.Readonly = value!.Value == "true";
                            break;
                        case "comment":
                            alp.Comment = value!.Value;
                            break;
                        case "as":
                            alp.As = value!.Value;
                            break;
                        case "useClass":
                            alp.UseClass = value!.Value == "true";
                            break;
                        case "name":
                            alp.OwnName = new LocatedString(value!);
                            break;
                        case "trigram":
                            alp.Trigram = new LocatedString(value!);
                            break;
                        case "defaultValue":
                            alp.DefaultValue = value!.Value;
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

                                        alp.AnnotationReferences.Add(annotation);
                                    });
                                }
                                else
                                {
                                    alp.AnnotationReferences.Add(new AnnotationReference(parser.Consume<Scalar>()));
                                }
                            });
                            break;
                        case "excludedAnnotations":
                            parser.ConsumeSequence(() =>
                            {
                                alp.ExcludedAnnotationReferences.Add(new AnnotationReference(parser.Consume<Scalar>()));
                            });
                            break;
                        case "customProperties":
                            var customProperties = new Dictionary<string, string>();
                            parser.ConsumeMapping(prop =>
                                customProperties.Add(prop.Value, parser.Consume<Scalar>().Value)
                            );
                            alp.CustomProperties = customProperties;
                            break;
                        case "tags":
                            alp.Tags = fileChecker.Deserialize<IList<string>>(parser);
                            break;
                        default:
                            throw ModelException.From(
                                CoreMessage.PropertyInvalidForProperty,
                                container,
                                new Declaration(propScalar),
                                prop
                            );
                    }
                }

                if (alp.PrimaryKey)
                {
                    alp.Required = true;
                }

                parser.Consume<MappingEnd>();
                return alp;
            case Scalar sc:
                throw ModelException.From(
                    CoreMessage.FirstPropertyAttributeInvalid,
                    container,
                    new Declaration(sc),
                    sc.Value
                );
            default:
                throw ModelException.From(CoreMessage.PropertyTypeUnknown, container, container.Declaration);
        }
    }
}
