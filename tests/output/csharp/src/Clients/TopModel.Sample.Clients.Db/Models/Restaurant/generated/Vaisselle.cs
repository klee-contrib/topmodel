////
//// ATTENTION CE FICHIER EST GENERE AUTOMATIQUEMENT !
////

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TopModel.Sample.Clients.Db.Models.Restaurant;

/// <summary>
/// Vaisselle de restaurant.
/// </summary>
public abstract partial record Vaisselle
{
    /// <summary>
    /// Id de la vaisselle.
    /// </summary>
    [Column("vsl_id")]
    [Key]
    public int? Id { get; set; }

    /// <summary>
    /// Description de la vaisselle.
    /// </summary>
    [Column("vsl_description")]
    [Required]
    [StringLength(100)]
    public string? Description { get; set; }

    /// <summary>
    /// Restaurant auquel appartient la table.
    /// </summary>
    public Restaurant? Restaurant { get; set; }
}
