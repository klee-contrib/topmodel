////
//// ATTENTION CE FICHIER EST GENERE AUTOMATIQUEMENT !
////

package restaurant.jpa_server.entities.restaurant;

import jakarta.annotation.Generated;
import jakarta.persistence.Column;
import jakarta.persistence.DiscriminatorValue;
import jakarta.persistence.Entity;
import jakarta.persistence.FetchType;
import jakarta.persistence.JoinColumn;
import jakarta.persistence.ManyToOne;

/**
 * Plat principal.
 */
@Entity
@DiscriminatorValue("PRINCIPAL")
@Generated("TopModel : https://github.com/klee-contrib/topmodel")
public class PlatPrincipal extends Plat {

	/**
	 * Si le plat est végétarien.
	 */
	@Column(name = "ppr_vegetarien", nullable = false, columnDefinition = "boolean")
	private Boolean vegetarien;

	/**
	 * Catégorie du plat originale.
	 */
	@JoinColumn(name = "cat_code_original", referencedColumnName = "cat_code")
	@ManyToOne(fetch = FetchType.LAZY, optional = false, targetEntity = CategoriePlat.class)
	private CategoriePlat categoriePlatOriginal;

	/**
	 * Accesseur de 'vegetarien'.
	 *
	 * @return Valeur de {@link #vegetarien vegetarien}.
	 */
	public Boolean getVegetarien() {
		return this.vegetarien;
	}

	/**
	 * Accesseur de 'categoriePlatOriginal'.
	 *
	 * @return Valeur de {@link #categoriePlatOriginal categoriePlatOriginal}.
	 */
	public CategoriePlat getCategoriePlatOriginal() {
		return this.categoriePlatOriginal;
	}

	/**
	 * Définit la valeur de {@link #vegetarien vegetarien}.
	 * @param vegetarien Valeur à définir.
	 */
	public void setVegetarien(Boolean vegetarien) {
		this.vegetarien = vegetarien;
	}

	/**
	 * Définit la valeur de {@link #categoriePlatOriginal categoriePlatOriginal}.
	 * @param categoriePlatOriginal Valeur à définir.
	 */
	public void setCategoriePlatOriginal(CategoriePlat categoriePlatOriginal) {
		this.categoriePlatOriginal = categoriePlatOriginal;
	}

	/**
	 * Énumération des champs de la classe {@link restaurant.jpa_server.entities.restaurant.PlatPrincipal PlatPrincipal}.
	 */
	public enum Fields {
		VEGETARIEN(Boolean.class),
		CATEGORIE_PLAT_ORIGINAL(CategoriePlat.class);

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
