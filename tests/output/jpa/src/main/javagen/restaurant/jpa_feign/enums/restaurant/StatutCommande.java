////
//// ATTENTION CE FICHIER EST GENERE AUTOMATIQUEMENT !
////

package restaurant.jpa_feign.enums.restaurant;

import jakarta.annotation.Generated;

/**
 * Statut d'une commande.
 */
@Generated("TopModel : https://github.com/klee-contrib/topmodel")
public enum StatutCommande {
	/**
	 * Annulée.
	 */
	ANNULE("Annulée", 5),

	/**
	 * En attente.
	 */
	EN_ATT("En attente", 1),

	/**
	 * En préparation.
	 */
	EN_PREP("En préparation", 2),

	/**
	 * Prête.
	 */
	PRETE("Prête", 3),

	/**
	 * Servie.
	 */
	SERVIE("Servie", 4);

	/**
	 * Libellé de statut d'une commande.
	 */
	private String libelle;

	/**
	 * Ordre d'affichage du statut.
	 */
	private Integer ordre;

	/**
	 * Constructeur tout arguments pour 'StatutCommande'.
	 * @param libelle Libellé de statut d'une commande.
	 * @param ordre Ordre d'affichage du statut.
	 */
	private StatutCommande(String libelle, Integer ordre) {
		this.libelle = libelle;
		this.ordre = ordre;
	}

	/**
	 * Accesseur de 'libelle'.
	 *
	 * @return Valeur de {@link #libelle libelle}.
	 */
	public String getLibelle() {
		return this.libelle;
	}

	/**
	 * Accesseur de 'ordre'.
	 *
	 * @return Valeur de {@link #ordre ordre}.
	 */
	public Integer getOrdre() {
		return this.ordre;
	}
}
