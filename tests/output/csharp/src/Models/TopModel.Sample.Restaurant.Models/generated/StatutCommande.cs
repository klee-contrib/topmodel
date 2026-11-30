////
//// ATTENTION CE FICHIER EST GENERE AUTOMATIQUEMENT !
////

using System.ComponentModel.DataAnnotations;

namespace TopModel.Sample.Restaurant.Models;

/// <summary>
/// Statut d'une commande.
/// </summary>
public enum StatutCommande
{
    /// <summary>
    /// Annulée.
    /// </summary>
    [Display(Name = "restaurant.statutCommande.values.Annulee", Order = 5)]
    ANNULE,

    /// <summary>
    /// En attente.
    /// </summary>
    [Display(Name = "restaurant.statutCommande.values.EnAttente", Order = 1)]
    EN_ATT,

    /// <summary>
    /// En préparation.
    /// </summary>
    [Display(Name = "restaurant.statutCommande.values.EnPreparation", Order = 2)]
    EN_PREP,

    /// <summary>
    /// Prête.
    /// </summary>
    [Display(Name = "restaurant.statutCommande.values.Prete", Order = 3)]
    PRETE,

    /// <summary>
    /// Servie.
    /// </summary>
    [Display(Name = "restaurant.statutCommande.values.Servie", Order = 4)]
    SERVIE
}
