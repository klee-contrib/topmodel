////
//// ATTENTION CE FICHIER EST GENERE AUTOMATIQUEMENT !
////

package restaurant.jpa_server.entities.restaurant;

import jakarta.annotation.Generated;
import jakarta.persistence.metamodel.SingularAttribute;
import jakarta.persistence.metamodel.StaticMetamodel;

@StaticMetamodel(Vaisselle.class)
@Generated("TopModel : https://github.com/klee-contrib/topmodel")
public class Vaisselle_ {

	public static volatile SingularAttribute<Vaisselle, Integer> id;

	public static volatile SingularAttribute<Vaisselle, String> description;

	public static volatile SingularAttribute<Vaisselle, Restaurant> restaurant;

	public static final String ID = "id";

	public static final String DESCRIPTION = "description";

	public static final String RESTAURANT = "restaurant";
}
