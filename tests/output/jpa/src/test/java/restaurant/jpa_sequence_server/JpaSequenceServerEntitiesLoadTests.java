package restaurant.jpa_sequence_server;

import static org.junit.jupiter.api.DynamicTest.dynamicTest;

import java.math.BigDecimal;
import java.time.Instant;
import java.time.LocalDate;
import java.time.LocalDateTime;
import java.time.LocalTime;
import java.time.OffsetDateTime;
import java.time.ZonedDateTime;
import java.util.Comparator;
import java.util.Map;
import java.util.UUID;
import java.util.function.Supplier;
import java.util.stream.Stream;

import org.junit.jupiter.api.Assumptions;
import org.junit.jupiter.api.DynamicTest;
import org.junit.jupiter.api.TestFactory;
import org.springframework.boot.test.context.SpringBootTest;

import jakarta.persistence.EntityManager;
import jakarta.persistence.PersistenceContext;
import jakarta.persistence.criteria.CriteriaBuilder;
import jakarta.persistence.criteria.CriteriaQuery;
import jakarta.persistence.criteria.ParameterExpression;
import jakarta.persistence.criteria.Root;
import jakarta.persistence.metamodel.Attribute;
import jakarta.persistence.metamodel.Attribute.PersistentAttributeType;
import jakarta.persistence.metamodel.EntityType;
import jakarta.persistence.metamodel.SingularAttribute;

/**
 * Exécute réellement le SQL généré par Hibernate pour chaque entité scannée, sur la base créée à partir des scripts SQL
 * générés :
 * <ul>
 * <li>chargement de quelques lignes (colonnes, jointures, discriminants, héritage) ;</li>
 * <li>filtre sur chaque attribut simple avec une valeur passée en paramètre (binding des types, ex. enums PostgreSQL).</li>
 * </ul>
 * Pas de transaction : chaque requête est exécutée isolément, une erreur SQL ne fait donc pas échouer les suivantes.
 */
@SpringBootTest(classes = JpaSequenceServerValidateApplication.class, webEnvironment = SpringBootTest.WebEnvironment.NONE)
class JpaSequenceServerEntitiesLoadTests {

	private static final Map<Class<?>, Supplier<Object>> SAMPLE_VALUES = Map.ofEntries(
			Map.entry(String.class, () -> "x"),
			Map.entry(Integer.class, () -> 0),
			Map.entry(Long.class, () -> 0L),
			Map.entry(Short.class, () -> (short) 0),
			Map.entry(Double.class, () -> 0d),
			Map.entry(Float.class, () -> 0f),
			Map.entry(BigDecimal.class, () -> BigDecimal.ZERO),
			Map.entry(Boolean.class, () -> Boolean.TRUE),
			Map.entry(LocalDate.class, LocalDate::now),
			Map.entry(LocalDateTime.class, LocalDateTime::now),
			Map.entry(LocalTime.class, LocalTime::now),
			Map.entry(Instant.class, Instant::now),
			Map.entry(OffsetDateTime.class, OffsetDateTime::now),
			Map.entry(ZonedDateTime.class, ZonedDateTime::now),
			Map.entry(UUID.class, UUID::randomUUID));

	@PersistenceContext
	private EntityManager em;

	@TestFactory
	Stream<DynamicTest> loadAllEntities() {
		return entities().map(entity -> dynamicTest(entity.getName(), () -> findAll(entity.getJavaType())));
	}

	@TestFactory
	Stream<DynamicTest> filterOnAllBasicAttributes() {
		return entities().flatMap(this::filterOnBasicAttributes);
	}

	private <T> Stream<DynamicTest> filterOnBasicAttributes(EntityType<T> entity) {
		return entity.getSingularAttributes().stream()
				.filter(attribute -> attribute.getPersistentAttributeType() == PersistentAttributeType.BASIC)
				.sorted(Comparator.comparing(Attribute::getName))
				.map(attribute -> dynamicTest(entity.getName() + "." + attribute.getName(),
						() -> filterOn(entity, attribute)));
	}

	private Stream<EntityType<?>> entities() {
		return em.getMetamodel().getEntities().stream().sorted(Comparator.comparing(EntityType::getName));
	}

	private <T> void findAll(Class<T> type) {
		CriteriaQuery<T> query = em.getCriteriaBuilder().createQuery(type);
		query.select(query.from(type));
		em.createQuery(query).setMaxResults(10).getResultList();
		em.clear();
	}

	private <T, Y> void filterOn(EntityType<T> entity, SingularAttribute<? super T, Y> attribute) {
		Class<Y> type = attribute.getJavaType();
		Y value = sampleValue(type);
		Assumptions.assumeTrue(value != null, () -> "Pas de valeur d'exemple pour le type " + type.getName());

		CriteriaBuilder cb = em.getCriteriaBuilder();
		CriteriaQuery<Long> query = cb.createQuery(Long.class);
		Root<T> root = query.from(entity);
		ParameterExpression<Y> parameter = cb.parameter(type);
		query.select(cb.count(root)).where(cb.equal(root.get(attribute), parameter));
		em.createQuery(query).setParameter(parameter, value).getSingleResult();
	}

	@SuppressWarnings("unchecked")
	private static <Y> Y sampleValue(Class<Y> type) {
		if (type.isEnum()) {
			Y[] constants = type.getEnumConstants();
			return constants.length > 0 ? constants[0] : null;
		}

		Supplier<Object> supplier = SAMPLE_VALUES.get(type);
		return supplier != null ? (Y) supplier.get() : null;
	}
}
