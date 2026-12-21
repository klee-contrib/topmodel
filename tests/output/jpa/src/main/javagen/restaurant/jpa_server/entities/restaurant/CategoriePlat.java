////
//// ATTENTION CE FICHIER EST GENERE AUTOMATIQUEMENT !
////

package restaurant.jpa_server.entities.restaurant;

import java.math.BigDecimal;
import java.util.List;

import org.hibernate.annotations.Cache;
import org.hibernate.annotations.CacheConcurrencyStrategy;
import org.hibernate.annotations.Immutable;

import jakarta.annotation.Generated;
import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Enumerated;
import jakarta.persistence.EnumType;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import jakarta.persistence.UniqueConstraint;

import restaurant.jpa_server.enums.restaurant.CategoriePlatCode;
import restaurant.jpa_server.enums.restaurant.CategoriePlatOrdre;

/**
 * Catégorie de plat.
 */
@Entity
@Immutable
@Cache(usage = CacheConcurrencyStrategy.READ_ONLY)
@Generated("TopModel : https://github.com/klee-contrib/topmodel")
@Table(
	name = "categorie_plat",
	uniqueConstraints = {
		@UniqueConstraint(columnNames = {"cat_ordre"})
	}
)
public class CategoriePlat {

	public static final CategoriePlat AUTRE = new CategoriePlat(CategoriePlatCode.AUTRE, "restaurant.categoriePlat.values.Autre", CategoriePlatOrdre.Autre, null);

	public static final CategoriePlat BOISSON = new CategoriePlat(CategoriePlatCode.BOISSON, "restaurant.categoriePlat.values.Boisson", CategoriePlatOrdre.Boisson, new BigDecimal(2));

	public static final CategoriePlat DESSERT = new CategoriePlat(CategoriePlatCode.DESSERT, "restaurant.categoriePlat.values.Dessert", CategoriePlatOrdre.Dessert, null);

	public static final CategoriePlat ENTREE = new CategoriePlat(CategoriePlatCode.ENTREE, "restaurant.categoriePlat.values.Entree", CategoriePlatOrdre.Entree, null);

	public static final CategoriePlat PRINCIPAL = new CategoriePlat(CategoriePlatCode.PRINCIPAL, "restaurant.categoriePlat.values.Principal", CategoriePlatOrdre.Principal, new BigDecimal(10));

	/**
	 * Liste de toutes les valeurs de l'énumération 'CategoriePlat'.
	 */
	public static final List<CategoriePlat> VALUES = List.of(BOISSON, ENTREE, PRINCIPAL, DESSERT, AUTRE);

	/**
	 * Code de catégorie de plat.
	 */
	@Id
	@Enumerated(EnumType.STRING)
	@Column(name = "cat_code", nullable = false, length = 10, columnDefinition = "varchar")
	private CategoriePlatCode code;

	/**
	 * Libellé de catégorie de plat.
	 */
	@Column(name = "cat_libelle", nullable = false, length = 100, columnDefinition = "varchar")
	private String libelle;

	/**
	 * Ordre d'affichage dans le menu.
	 */
	@Column(name = "cat_ordre", nullable = false, columnDefinition = "int")
	private Integer ordre;

	/**
	 * Prix moyen de la catégorie, à titre indicatif.
	 */
	@Column(name = "cat_prix_moyen", scale = 2, columnDefinition = "decimal")
	private BigDecimal prixMoyen;

	/**
	 * Constructeur sans argument.
	 */
	public CategoriePlat() {
		// Constructeur sans argument
	}

	/**
	 * Constructeur tout arguments pour 'CategoriePlat'.
	 * @param code Code de catégorie de plat.
	 * @param libelle Libellé de catégorie de plat.
	 * @param ordre Ordre d'affichage dans le menu.
	 * @param prixMoyen Prix moyen de la catégorie, à titre indicatif.
	 */
	private CategoriePlat(CategoriePlatCode code, String libelle, Integer ordre, BigDecimal prixMoyen) {
		this.code = code;
		this.libelle = libelle;
		this.ordre = ordre;
		this.prixMoyen = prixMoyen;
	}

	/**
	 * Accesseur de 'code'.
	 *
	 * @return Valeur de {@link #code code}.
	 */
	public CategoriePlatCode getCode() {
		return this.code;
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

	/**
	 * Accesseur de 'prixMoyen'.
	 *
	 * @return Valeur de {@link #prixMoyen prixMoyen}.
	 */
	public BigDecimal getPrixMoyen() {
		return this.prixMoyen;
	}

	/**
	 * Retourne la valeur de l'énumération pour la clé spécifiée.
	 * @param code La clé de l'énumération pour laquelle obtenir la valeur.
	 *
	 * @return La valeur de l'énumération correspondant à la clé 'Code'.
	 */
	public static CategoriePlat getValue(CategoriePlatCode code) {
		return switch (code) {
			case AUTRE -> AUTRE;
			case BOISSON -> BOISSON;
			case DESSERT -> DESSERT;
			case ENTREE -> ENTREE;
			case PRINCIPAL -> PRINCIPAL;
		};
	}

	/**
	 * Énumération des champs de la classe {@link restaurant.jpa_server.entities.restaurant.CategoriePlat CategoriePlat}.
	 */
	public enum Fields {
		CODE(CategoriePlatCode.class),
		LIBELLE(String.class),
		ORDRE(Integer.class),
		PRIX_MOYEN(BigDecimal.class);

		private final Class<?> type;

		Fields(Class<?> type) {
			this.type = type;
		}

		/**
		 * Accesseur de 'type'.
		 *
		 * @return Valeur de {@link #type type}.
		 */
		public Class<?> getType() {
			return this.type;
		}
	}
}
