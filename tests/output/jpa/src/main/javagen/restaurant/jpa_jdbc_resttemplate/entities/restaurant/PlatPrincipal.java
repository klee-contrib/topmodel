////
//// ATTENTION CE FICHIER EST GENERE AUTOMATIQUEMENT !
////

package restaurant.jpa_jdbc_resttemplate.entities.restaurant;

import org.springframework.data.relational.core.mapping.Column;
import org.springframework.data.relational.core.mapping.Table;

import jakarta.annotation.Generated;
import jakarta.validation.constraints.NotNull;

/**
 * Plat principal.
 */
@Table(name = "plat_principal")
@Generated("TopModel : https://github.com/klee-contrib/topmodel")
public class PlatPrincipal extends Plat {

	/**
	 * Si le plat est végétarien.
	 */
	@NotNull
	@Column("ppr_vegetarien")
	private Boolean vegetarien;

	/**
	 * Catégorie du plat originale.
	 */
	@NotNull
	@Column("cat_code_original")
	private String categoriePlatOriginal;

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
	public String getCategoriePlatOriginal() {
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
	public void setCategoriePlatOriginal(String categoriePlatOriginal) {
		this.categoriePlatOriginal = categoriePlatOriginal;
	}
}
