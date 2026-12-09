namespace TopModel.Generator.OpenApi;

using System.Globalization;
using System.Net.Http;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi;
using TopModel.Core.FileModel;
using TopModel.Core.Model;
using TopModel.Core.Utils;
using TopModel.Generator.Core;
using TopModel.Utils;

/// <summary>
/// Générateur de spécification OpenAPI à partir des endpoints du modèle.
/// </summary>
public class OpenApiSpecGenerator(
    ILogger<OpenApiSpecGenerator> logger,
    IFileWriterProvider writerProvider
) : EndpointsGeneratorBase<OpenApiConfig>(logger, writerProvider)
{
    public override string Name => "OpenApiSpecGen";

    protected override string GetFilePath(ModelFile file, string tag)
    {
        return Config.GetSpecFilePath(tag, file);
    }

    protected override async Task HandleFile(
        string filePath,
        string fileName,
        string tag,
        IList<Endpoint> endpoints,
        CancellationToken ct = default
    )
    {
        if (endpoints.Count == 0)
        {
            return;
        }

        var doc = new OpenApiDocument
        {
            Info = new OpenApiInfo
            {
                Title = Config.InfoTitle,
                Version = Config.InfoVersion,
            },
            Paths = [],
            Tags = new HashSet<OpenApiTag>(),
        };

        var schemas = new Dictionary<string, IOpenApiSchema>(StringComparer.Ordinal);
        doc.Components = new OpenApiComponents { Schemas = schemas };
        var operationIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var endpoint in endpoints)
        {
            var method = ToHttpMethod(endpoint.Method);
            if (method == null)
            {
                logger.LogWarning(Config.GetMessage(OpenApiMessage.UnsupportedMethod, endpoint.Name, endpoint.Method));
                continue;
            }

            var path = $"/{endpoint.FullRoute}";
            if (!doc.Paths.TryGetValue(path, out var pathItem))
            {
                pathItem = new OpenApiPathItem { Operations = [] };
                doc.Paths[path] = pathItem;
            }

            var tagName = endpoint.ModelFile.Options.Endpoints.FileName;
            var operations = ((OpenApiPathItem)pathItem).Operations ??= [];
            operations[method] = new OpenApiOperation
            {
                OperationId = GetOperationId(endpoint, operationIds),
                Tags = new HashSet<OpenApiTagReference> { new(tagName) },
                Summary = string.IsNullOrWhiteSpace(endpoint.Description) ? null : endpoint.Description,
                Parameters = BuildParameters(endpoint, tag, doc, schemas),
                RequestBody = BuildRequestBody(endpoint, tag, doc, schemas, method),
                Responses = BuildResponses(endpoint, tag, doc, schemas),
            };

            doc.Tags.Add(new OpenApiTag { Name = tagName });
        }

        var yaml = await doc.SerializeAsYamlAsync(OpenApiSpecVersion.OpenApi3_0, ct);

        await using var writer = OpenFileWriter(filePath, new() { EnableHeader = false });
        writer.Write(yaml);
    }

    private static void ApplyType(OpenApiSchema schema, string? type, IProperty prop)
    {
        var clean = (type ?? string.Empty).Trim();
        var paren = clean.IndexOf('(');
        var baseType = (paren > 0 ? clean[..paren] : clean).Trim().ToLowerInvariant();

        var (openApiType, format) = MapType(baseType);
        if (openApiType != null)
        {
            schema.Type = openApiType;
        }

        if (format != null)
        {
            schema.Format = format;
        }

        if (openApiType == JsonSchemaType.String && prop.Domain?.Length is { } length)
        {
            schema.MaxLength = length;
        }
    }

    private static string GetOperationId(Endpoint endpoint, HashSet<string> operationIds)
    {
        var operationId = endpoint.NameCamel;
        if (operationIds.Contains(operationId))
        {
            var suffix = endpoint.ModelFile.Options.Endpoints.FileName.ToKebabCase();
            var candidate = $"{operationId}-{suffix}";
            var index = 2;
            while (operationIds.Contains(candidate))
            {
                candidate = $"{operationId}-{suffix}-{index++}";
            }

            operationId = candidate;
        }

        operationIds.Add(operationId);
        return operationId;
    }

    private static (JsonSchemaType? Type, string? Format) MapType(string sqlType)
    {
        return sqlType switch
        {
            // Types OpenAPI natifs.
            "integer" => (JsonSchemaType.Integer, null),
            "number" => (JsonSchemaType.Number, null),
            "string" => (JsonSchemaType.String, null),
            "boolean" => (JsonSchemaType.Boolean, null),
            "array" => (JsonSchemaType.Array, null),
            "object" => (JsonSchemaType.Object, null),
            "null" => (JsonSchemaType.Null, null),

            // Types entiers.
            "int" or "int2" or "int4" or "serial" or "smallint" => (JsonSchemaType.Integer, "int32"),
            "int8" or "bigint" or "bigserial" => (JsonSchemaType.Integer, "int64"),

            // Types numériques.
            "decimal" or "numeric" => (JsonSchemaType.Number, null),
            "double" or "float8" => (JsonSchemaType.Number, "double"),
            "real" or "float" or "float4" => (JsonSchemaType.Number, "float"),

            // Types chaînes.
            "varchar" or "character varying" or "char" or "character" or "text" or "citext" or "name" => (JsonSchemaType.String, null),

            // Types date/heure.
            "timestamp" or "timestamptz" or "timestamp without time zone" or "timestamp with time zone" => (JsonSchemaType.String, "date-time"),
            "date" => (JsonSchemaType.String, "date"),
            "time" or "timetz" or "time without time zone" or "time with time zone" => (JsonSchemaType.String, "time"),

            // Types binaires.
            "blob" or "bytea" or "binary" or "varbinary" => (JsonSchemaType.String, "binary"),

            // Autres.
            "bool" => (JsonSchemaType.Boolean, null),
            "uuid" => (JsonSchemaType.String, "uuid"),
            "json" or "jsonb" => (JsonSchemaType.Object, null),
            _ => (JsonSchemaType.String, null),
        };
    }

    private static HttpMethod? ToHttpMethod(string method)
    {
        return method.ToUpperInvariant() switch
        {
            "GET" => HttpMethod.Get,
            "POST" => HttpMethod.Post,
            "PUT" => HttpMethod.Put,
            "DELETE" => HttpMethod.Delete,
            "PATCH" => HttpMethod.Patch,
            "HEAD" => HttpMethod.Head,
            "OPTIONS" => HttpMethod.Options,
            _ => null,
        };
    }

    private static ParameterLocation? ToLocation(ParamLocation location)
    {
        return location switch
        {
            ParamLocation.Route => ParameterLocation.Path,
            ParamLocation.Query => ParameterLocation.Query,
            _ => null,
        };
    }

    private static IOpenApiSchema WrapArray(IOpenApiSchema items)
    {
        return new OpenApiSchema { Type = JsonSchemaType.Array, Items = items };
    }

    private void ApplyDefault(OpenApiSchema schema, IProperty prop)
    {
        if (Config.IgnoreDefaultValues)
        {
            return;
        }

        var value = prop.DefaultValue;
        if (
            string.IsNullOrWhiteSpace(value)
            || value == ClassValue.Null
            || value == ClassValue.Undefined
        )
        {
            return;
        }

        switch (schema.Type)
        {
            case JsonSchemaType.Integer when long.TryParse(value, out var integer):
                schema.Default = JsonValue.Create(integer);
                break;
            case JsonSchemaType.Number when double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number):
                schema.Default = JsonValue.Create(number);
                break;
            case JsonSchemaType.Boolean when bool.TryParse(value, out var boolean):
                schema.Default = JsonValue.Create(boolean);
                break;
            case JsonSchemaType.String when schema.Enum == null || schema.Enum.Count == 0 || schema.Enum.Any(e => e?.ToString() == value):
                schema.Default = JsonValue.Create(value);
                break;
        }
    }

    private IOpenApiSchema BuildClassSchema(
        Class classe,
        string tag,
        OpenApiDocument doc,
        Dictionary<string, IOpenApiSchema> schemas,
        HashSet<Class> stack
    )
    {
        // Classe avec valeurs : enum de type string.
        if (classe.Enum != null)
        {
            return new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Description = string.IsNullOrWhiteSpace(classe.Comment) ? null : classe.Comment,
                Enum = GetEnumValues(classe).Select(v => (JsonNode)JsonValue.Create(v)).ToList(),
            };
        }

        var properties = new Dictionary<string, IOpenApiSchema>(StringComparer.Ordinal);
        var required = new HashSet<string>(StringComparer.Ordinal);
        foreach (var prop in Config.GetProperties(classe))
        {
            var name = prop.PropertyNameCamel;
            properties[name] = BuildPropertySchema(prop, tag, doc, schemas);
            if (prop.Required)
            {
                required.Add(name);
            }
        }

        var self = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Description = string.IsNullOrWhiteSpace(classe.Comment) ? null : classe.Comment,
            Properties = properties,
            Required = required,
        };

        if (classe.Extends is { } extends)
        {
            CollectClassSchema(extends, tag, doc, schemas, stack);
            if (Config.AvailableClasses.Contains(extends))
            {
                return new OpenApiSchema
                {
                    AllOf =
                    [
                        new OpenApiSchemaReference(extends.NamePascal, doc),
                        self,
                    ],
                };
            }

            logger.LogWarning(Config.GetMessage(OpenApiMessage.UnavailableParentClass, extends.Name, classe.Name));
        }

        return self;
    }

    /// <summary>
    /// Construit le schéma d'une classe non disponible dans la configuration, sans le référencer dans les composants.
    /// </summary>
    private IOpenApiSchema BuildInlineClassSchema(
        Class classe,
        string tag,
        OpenApiDocument doc,
        Dictionary<string, IOpenApiSchema> schemas
    )
    {
        if (classe.Enum != null)
        {
            return new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Description = string.IsNullOrWhiteSpace(classe.Comment) ? null : classe.Comment,
                Enum = GetEnumValues(classe).Select(v => (JsonNode)JsonValue.Create(v)).ToList(),
            };
        }

        var properties = new Dictionary<string, IOpenApiSchema>(StringComparer.Ordinal);
        var required = new HashSet<string>(StringComparer.Ordinal);
        foreach (var prop in classe.ExtendedProperties.Where(p => p.Tags == null || p.Tags.Intersect(Config.Tags).Any()))
        {
            var name = prop.PropertyNameCamel;
            properties[name] = BuildPropertySchema(prop, tag, doc, schemas);
            if (prop.Required)
            {
                required.Add(name);
            }
        }

        return new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Description = string.IsNullOrWhiteSpace(classe.Comment) ? null : classe.Comment,
            Properties = properties,
            Required = required,
        };
    }

    private List<IOpenApiParameter> BuildParameters(
        Endpoint endpoint,
        string tag,
        OpenApiDocument doc,
        Dictionary<string, IOpenApiSchema> schemas
    )
    {
        var parameters = new List<IOpenApiParameter>();

        foreach (
            var param in Config
                .GetParams(endpoint)
                .Where(p => p.ParamLocation is ParamLocation.Route or ParamLocation.Query)
        )
        {
            var location = ToLocation(param.ParamLocation!.Value);
            parameters.Add(
                new OpenApiParameter
                {
                    Name = location == ParameterLocation.Path ? param.GetParamName() : param.NameCamel,
                    In = location,
                    Required = location == ParameterLocation.Path || param.Required,
                    Description = string.IsNullOrWhiteSpace(param.Comment) ? null : param.Comment,
                    Schema = BuildPropertySchema(param, tag, doc, schemas),
                }
            );
        }

        return parameters;
    }

    private IOpenApiSchema BuildPropertySchema(
        IProperty prop,
        string tag,
        OpenApiDocument doc,
        Dictionary<string, IOpenApiSchema> schemas
    )
    {
        var isCollection = prop.Domain?.Collection == true;

        // Composition (y compris alias de composition) : référence à la classe.
        if (prop.Composition is { } composition)
        {
            var schema = GetClassSchema(composition, tag, doc, schemas);
            return isCollection ? WrapArray(schema) : schema;
        }

        // Association.
        if (prop.Association is { } association)
        {
            if (Config.UseClassForAssociation(prop) || (association.Enum != null && Config.AvailableClasses.Contains(association)))
            {
                var schema = GetClassSchema(association, tag, doc, schemas);
                return isCollection || prop.AssociationMultiple ? WrapArray(schema) : schema;
            }

            // Association "plate" : type de la propriété cible.
            return BuildScalarSchema(prop.AssociationProperty ?? prop, tag, doc, schemas);
        }

        // Alias "as: list".
        if (isCollection)
        {
            return WrapArray(BuildScalarSchema(prop, tag, doc, schemas, skipChain: 1));
        }

        return BuildScalarSchema(prop, tag, doc, schemas);
    }

    private IOpenApiRequestBody? BuildRequestBody(
        Endpoint endpoint,
        string tag,
        OpenApiDocument doc,
        Dictionary<string, IOpenApiSchema> schemas,
        HttpMethod method
    )
    {
        var jsonParam = endpoint.GetJsonBodyParam(Config);
        var formParams = endpoint.GetFormDataParams(Config).ToList();
        if (jsonParam == null && formParams.Count == 0)
        {
            return null;
        }

        // La spécification OpenAPI 3.0 n'autorise pas de corps de requête sur GET et HEAD.
        if (ReferenceEquals(method, HttpMethod.Get) || ReferenceEquals(method, HttpMethod.Head))
        {
            logger.LogWarning(Config.GetMessage(OpenApiMessage.BodyIgnoredOnGetHead, endpoint.Name, endpoint.Method));
            return null;
        }

        if (jsonParam != null)
        {
            return new OpenApiRequestBody
            {
                Required = jsonParam.Required,
                Description = string.IsNullOrWhiteSpace(jsonParam.Comment) ? null : jsonParam.Comment,
                Content = new Dictionary<string, IOpenApiMediaType>
                {
                    ["application/json"] = new OpenApiMediaType { Schema = BuildPropertySchema(jsonParam, tag, doc, schemas) },
                },
            };
        }

        var properties = new Dictionary<string, IOpenApiSchema>(StringComparer.Ordinal);
        var required = new HashSet<string>(StringComparer.Ordinal);
        foreach (var param in formParams)
        {
            properties[param.NameCamel] = BuildPropertySchema(param, tag, doc, schemas);
            if (param.Required)
            {
                required.Add(param.NameCamel);
            }
        }

        return new OpenApiRequestBody
        {
            Required = true,
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                ["multipart/form-data"] = new OpenApiMediaType
                {
                    Schema = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = properties,
                        Required = required,
                    },
                },
            },
        };
    }

    private OpenApiResponses BuildResponses(
        Endpoint endpoint,
        string tag,
        OpenApiDocument doc,
        Dictionary<string, IOpenApiSchema> schemas
    )
    {
        var returns = Config.GetReturns(endpoint);

        if (returns == null)
        {
            return new OpenApiResponses
            {
                ["204"] = new OpenApiResponse { Description = Config.GetMessage(OpenApiMessage.NoContent) },
            };
        }

        var mediaType = returns.Domain?.MediaType;
        if (string.IsNullOrWhiteSpace(mediaType))
        {
            mediaType = "application/json";
        }

        return new OpenApiResponses
        {
            ["200"] = new OpenApiResponse
            {
                Description = string.IsNullOrWhiteSpace(returns.Comment) ? Config.GetMessage(OpenApiMessage.Ok) : returns.Comment,
                Content = new Dictionary<string, IOpenApiMediaType>
                {
                    [mediaType] = new OpenApiMediaType { Schema = BuildPropertySchema(returns, tag, doc, schemas) },
                },
            },
        };
    }

    private IOpenApiSchema BuildScalarSchema(
        IProperty prop,
        string tag,
        OpenApiDocument doc,
        Dictionary<string, IOpenApiSchema> schemas,
        int skipChain = 0
    )
    {
        // Propriété enum : référence à la classe, ou enum en ligne.
        var enumProperty = prop.EnumProperty;
        if (enumProperty != null)
        {
            if (Config.AvailableClasses.Contains(enumProperty.Class))
            {
                return GetClassSchema(enumProperty.Class, tag, doc, schemas);
            }

            var enumSchema = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Enum = GetEnumValues(enumProperty.Class).Select(v => (JsonNode)JsonValue.Create(v)).ToList(),
            };
            if (!string.IsNullOrWhiteSpace(prop.Comment))
            {
                enumSchema.Description = prop.Comment;
            }

            ApplyDefault(enumSchema, prop);
            return enumSchema;
        }

        var schema = new OpenApiSchema();
        ApplyType(schema, Config.GetType(prop, tag, skipChain: skipChain), prop);

        if (!string.IsNullOrWhiteSpace(prop.Comment))
        {
            schema.Description = prop.Comment;
        }

        if (prop.Readonly)
        {
            schema.ReadOnly = true;
        }

        ApplyDefault(schema, prop);
        return schema;
    }

    private void CollectClassSchema(
        Class classe,
        string tag,
        OpenApiDocument doc,
        Dictionary<string, IOpenApiSchema> schemas,
        HashSet<Class> stack
    )
    {
        var name = classe.NamePascal;
        if (schemas.ContainsKey(name) || !stack.Add(classe))
        {
            return;
        }

        schemas[name] = BuildClassSchema(classe, tag, doc, schemas, stack);
        stack.Remove(classe);
    }

    private IOpenApiSchema GetClassSchema(Class classe, string tag, OpenApiDocument doc, Dictionary<string, IOpenApiSchema> schemas)
    {
        if (!Config.AvailableClasses.Contains(classe))
        {
            return BuildInlineClassSchema(classe, tag, doc, schemas);
        }

        if (!schemas.ContainsKey(classe.NamePascal))
        {
            CollectClassSchema(classe, tag, doc, schemas, []);
        }

        return new OpenApiSchemaReference(classe.NamePascal, doc);
    }

    private IEnumerable<string> GetEnumValues(Class classe)
    {
        var referenceKey = classe.ReferenceKey;
        if (referenceKey == null)
        {
            yield break;
        }

        foreach (var value in Config.GetAllValues(classe))
        {
            if (value.Value.TryGetValue(referenceKey, out var enumValue) && !string.IsNullOrWhiteSpace(enumValue))
            {
                yield return enumValue;
            }
        }
    }
}
