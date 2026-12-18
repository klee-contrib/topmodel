using System.Runtime.Serialization;

namespace TopModel.Core.Model.Implementation;

public enum AnnotationConstraint
{
    /// <summary>
    /// Objet non persisté.
    /// </summary>
    [EnumMember(Value = "non-persisted")]
    NonPersisted,

    /// <summary>
    /// Objet persisté.
    /// </summary>
    [EnumMember(Value = "persisted")]
    Persisted,

    /// <summary>
    /// Propriété de classe.
    /// </summary>
    [EnumMember(Value = "class-property")]
    ClassProperty,

    /// <summary>
    /// Paramètre d'endpoint.
    /// </summary>
    [EnumMember(Value = "endpoint-param")]
    EndpointParam,

    /// <summary>
    /// Endpoint généré en mode client.
    /// </summary>
    [EnumMember(Value = "client-endpoint")]
    ClientEndpoint,

    /// <summary>
    /// Endpoint généré en mode serveur.
    /// </summary>
    [EnumMember(Value = "server-endpoint")]
    ServerEndpoint,

    /// <summary>
    /// Clé primaire (hors association).
    /// </summary>
    [EnumMember(Value = "primary-key")]
    PrimaryKey,
}
