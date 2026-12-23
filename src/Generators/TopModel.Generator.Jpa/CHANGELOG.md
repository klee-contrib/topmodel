# Changelog JPA

## 5.0.2

- [`928756d`](https://github.com/klee-contrib/topmodel/commit/928756d940ac78891b83f4144be5a3d0debafd50) - Support des templates dans les commentaires

## 5.0.1

Résolution breaking changes sur les values héritées de TopModel 5.1

- [`3f754f2`](https://github.com/klee-contrib/topmodel/commit/3f754f28a053f448877edad6ea7d9deced523a0d) - [JPA] Paramètre `usePostgresEnums` pour le typage des enums PostgreSQL

  Les propriétés persistées vers une classe `enum: true` sont annotées avec `@JdbcTypeCode(SqlTypes.NAMED_ENUM)` et leur `columnDefinition` est le nom du type enum SQL. Nécessite Hibernate 6.2+, sans effet avec `useJdbc: true`.

- [`a9e18da`](https://github.com/klee-contrib/topmodel/commit/a9e18dae256614ce3b3b414d3f51841635f2d313) - [JPA] Échappement des mots-clés SQL réservés dans les noms de tables et de colonnes (hors mode `useJdbc`)

  **impact génération** : les identifiants qui sont des mots-clés réservés (ex : `table`, `user`) sont désormais entourés de backticks.

- [`a1e8647`](https://github.com/klee-contrib/topmodel/commit/a1e864733e58341dd40c6147be3a914b7a8bb7a7) - [JPA] Meilleure prise en compte de `useClassForAssociation` pour les clés primaires composites

  **impact génération** : une association n'est traitée comme une relation vers l'entité que si `useClassForAssociation` est activé.

## 5.0.0

Compatibilité avec TopModel 5.0

**impacts génération**

- Les commentaires sont désormais tous écrits dans la même langue (au lieu de mélanger anglais et français).
- Les enums sont désormais générées dans l'ordre alphabétique (conformément à ce que font les autres générateurs).
- Les commentaires sont générés sur les propriétés de records.
- Des annotations @Generated manquantes ont été ajoutées.

## 4.8.3

- [`7f4a82c`](https://github.com/klee-contrib/topmodel/commit/7f4a82cbf82767a5296a1efdd2adeb69a9185b98) - [Core/C#/JPA] Fix mauvais tag utilisé pour les sous mappers

## 4.8.2

- [`faa64c`](https://github.com/klee-contrib/topmodel/commit/faa64ccf363c435e695bb5bedc8ac64827de4979) - [JPA] Fix génération mapper pour les cas mapperTagsOverrides

## 4.8.1

- [`3bb5947`](https://github.com/klee-contrib/topmodel/commit/3bb5947d592b6011c1e9fe95ce18d109d48574fa) - [JPA] Records : gestion des champs statiques

- [`dad5f15`](https://github.com/klee-contrib/topmodel/commit/dad5f1588f1a952b192a8035acadd3f430cede0f) - [JPA] Gestion du cas ConstOnly dans la méthode getValue, pour récupérer l'instance d'une entité non persistée dont les valeurs sont générées en constOnly

## 4.8.0

- [`#597`](https://github.com/klee-contrib/topmodel/pull/597) - [JPA] Suppression du mode "mappersInClass" inutilisé
  Ajout du mode "useRecords"

**Breaking change** : Suppression du mode mappersInClass. Cette option était inutilisée, à priori cela ne dérange personne du coup 😉. Historiquement elle permettait la projection hibernate par des constructeurs dans les Dtos. Mais cela nécessitait que les dtos aient une dépendance vers les entités, ce que personne ne voulait / ne faisait

**UseRecords** : Le générateur JPA peut désormais générer des records. Plus d'info dans la [documentation](https://klee-contrib.github.io/topmodel/generator/jpa/classes#g%C3%A9n%C3%A9ration-en-record-userecords)

## 4.7.1

- [`44009cf`](https://github.com/klee-contrib/topmodel/commit/44009cf6f808a1eb21f3896273d5b52a1c7a589a) - Fix imports pour les valeurs (par défaut).

## 4.7.0

- [`6c99eab`](https://github.com/klee-contrib/topmodel/commit/6c99eab393440838ade979c057e2502b8795ed1a) - `i18n.allowPropertyLabelFallback`, pour uniformiser le fallback du label vers le nom

  **impact génération** : Le générateurs de traductions de propriétés inclut désormais par défaut toutes les propriétés, même celles qui n'ont pas de libellé en utilisant leur nom à la place. Il s'agit du même comportement que celui qu'à toujours eu le générateur JS équivalent.

  Vous pouvez revenir au comportement précédent en renseignant `i18n.allowPropertyLabelFallback: false` dans la configuration globale TopModel, mais cela s'appliquera pour tous les générateurs.

## 4.6.4

- [817647](https://github.com/klee-contrib/topmodel/commit/8176476c447504be5321d1555dfbec76927e7ad7) - [JPA] Gestion du cas où une pk composite référence une classe qui n'est pas disponible. Ajout des cas de tests correspondants

## 4.6.3

- [4d5448](https://github.com/klee-contrib/topmodel/commit/4d544863f0db2f0265304db771f87d79beeaf4c5) - Default value des queryParams dans les controllers
- [ca24c2](https://github.com/klee-contrib/topmodel/commit/ca24c2cd2c24ea9a1a98f787251b562ab9dadd51) - Ajout de check sur les api deprecated utilisées par le générateur, et les imports inutiles. Correction des bugs remontés ainsi

## 4.6.2

- [35fc1](https://github.com/klee-contrib/topmodel/commit/35fc15413c163565b372a0feaa772be532e05a72) - Gestion des commentaires multi-lignes : les commentaires qui contiennent des retours à la lignes sont maintenant ajoutés ligne par ligne (pour les classes)

## 4.6.1

- [312d0](https://github.com/klee-contrib/topmodel/commit/312d0758d1e8390d81c9f7351fe2f08626431488) - Gestion des commentaires multi-lignes : les commentaires qui contiennent des retours à la lignes sont maintenant ajoutés ligne par ligne

## 4.6.0

Compatibilité avec TopModel 4.7 (support pour `paramLocation` sur les propriétés).

## 4.4.1

- [`284312b`](https://github.com/klee-contrib/topmodel/commit/284312b525db1345da4b2829ef8282666d27a044) - [c#/jpa/sql/js] Fix '\n' en dur qui restaient

## 4.4.0

Compatibilité avec TopModel 4.6 (tags de propriétés).

- [`5567db1`](https://github.com/klee-contrib/topmodel/commit/5567db1d9c1549796e23b30a9a979e12edf79473) - [JPA] Fix #579 (import en trop metamodel)

## 4.3.0

Compatibilité avec TopModel 4.5 (stratégies d'héritage persistées, classes abstraites/interfaces, et config de séquence dans le domaine).

**breaking change** : La configuration `identity` n'existe plus : il faut désormais spécifier la configuration de séquence dans le `autoGeneratedValue` de vos domaines de clé primaires (là où vous avez déjà `autoGeneratedValue: true`). Utilisez `SEQ_{class.sqlName}` comme valeur pour `sequenceName`. De plus, le mode `uuid` n'existe plus, si vous l'utilisiez, vous pouvez simplement ajouter l'annotation `@GeneratedValue` correspondante sur le domaine (qui peut avoir une target `primary-key` si besoin).

## 4.2.6

- [`7b5b1e7`](https://github.com/klee-contrib/topmodel/commit/7b5b1e7f3f2bb881eb07b0f0a6aa5d31416c911f) - [JPA] Check génération mapping de property param dans un mapper from

## 4.2.5

- [`3fb4d72`](https://github.com/klee-contrib/topmodel/commit/3fb4d72e) - [JPA] Feign client : replace `@ModelAttribute` by `@SpringQueryMap`

  Fix [#574](https://github.com/klee-contrib/topmodel/issues/574)

## 4.2.4

- [`e379f0b`](https://github.com/klee-contrib/topmodel/commit/e379f0b3c44faa070072dd3404ad6bd67ac06677) - [JPA] Ne pas générer le allArgConstructor s'il n'a pas de paramètre.

  Cela concerne en particulier les classes `enum: true` qui n'ont qu'une seule propriété.

## 4.2.3

- [`6917bf`](https://github.com/klee-contrib/topmodel/commit/6917bf9abfeddccf949f2482ab5a16c4a24c6f29) - Trie des valeurs selon la defaultProperty ou la orderProperty

## 4.2.2

- [`7d0d91`](https://github.com/klee-contrib/topmodel/commit/7d0d913c94ba07a3c01781af4bc2833472f0a7d7) - [JPA] Ajoute le champ contenant la liste de toutes les valeurs

## 4.2.1

- [`63d8bd0`](https://github.com/klee-contrib/topmodel/commit/63d8bd0265e33b65b731ce986e6f2103b8b29776) - [C#/JPA] Fixes sur les valeurs par défaut générées pour associations

  Les valeurs par défaut pour les associations de classes enums readonly utilisent désormais directement les instances statiques (au lieu de les récupérer avec `getValue`).

## 4.2.0

- ['486'](https://github.com/klee-contrib/topmodel/pull/558)
  - [JPA] Unification de la génération des classes enum (`enum: class`) : `JavaEnumDtoGenerator` et `JpaEnumEntityGenerator` sont supprimés, leur logique est désormais portée directement par `JavaDtoGen` et `JpaEntityGen`.
  - [JPA] Les constantes statiques (`public static final`) représentant les valeurs de référence des classes `enum: class` sont désormais initialisées via le **constructeur tout argument** de la classe (chaque propriété est passée explicitement).
  - [JPA] Génération d'une nouvelle méthode statique `getValue(code)` sur les classes `enum: class` permettant de récupérer l'instance correspondant à une valeur de clé.
  - [JPA] Harmonisation du formatage des enums :
    Les classes qui ont `enum: true` sont maintenant générées dans le même format que les autres enums du module. Les modifications sont :
    - Le commentaire de chaque propriété est maintenant correctement repris
    - Le constructeur est explicitement privé
    - Les arguments du constructeur n'ont plus `final`
    - Les getter ont désormais le commentaire `@returns`
      Les enum des classes `enum: class` ont maintenant des sauts de lignes entre les valeurs, si `defaultProperty` est renseigné. Si pas de commentaire, pas de saut de ligne

### :warning: Breaking change

- Le constructeur à un seul argument (la clé) généré jusqu'ici sur les classes `enum: class` **n'est plus généré**. Le constructeur sans argument ne l'est plus non plus.

  Tout code qui instanciait ces classes via `new MaClasse(MaClasseCode.XXX)` pour obtenir l'instance correspondant à une clé doit désormais utiliser la méthode statique `MaClasse.getValue(MaClasseCode.XXX)`.

  Exemple de migration :

  ```java
  // Avant
  CategoriePlat cat = new CategoriePlat(CategoriePlatCode.BOISSON);

  // Après
  CategoriePlat cat = CategoriePlat.getValue(CategoriePlatCode.BOISSON);
  ```

## 4.1.1

- [`96ff409`](https://github.com/klee-contrib/topmodel/commit/96ff40992602c7ad031b77a9666e101ca68be6e8) - [JPA] Fixes régression ordre paramètres annotation et génération `enum: true`

## 4.1.0

Compatibilité avec TopModel 4.1 (annotations d'endpoint client ou serveur, indexes non uniques et des enums sans PK)

## 4.0.0

Compatibilité avec TopModel 4.0, les impacts propres aux générateurs JPA sont détaillés dans le changelog général de la version.

- Les attributs des annotations sont maintenant triés par ordre alphabatique
- La valeur par défaut de mappersInClass est maintenant `false`
- Nouvelle configuration `mapperTagsOverrides` : Si un mapper contient au moins une classe de ces tags, alors il sera généré avec les tags de cette classe (au lieu du comportement par défaut qui priorise les tags de la classe persistée puis de celle qui définit le mapper).
- Nouvelle configuration `cascadeTypes` : Permet de configurer les types de cascade JPA à ajouter par type d'association (`oneToOne`, `oneToMany`, `manyToOne`). Les valeurs possibles sont `all`, `persist`, `merge`, `remove`, `refresh`, `detach`, et `lock`.

  _Remarque : La position du paramètre `cascadeType` dans l'annotation généré peut avoir changé suite à cette évolution._

## 3.5.7

- [`1e4be`](https://github.com/klee-contrib/topmodel/commit/1e4be6011aabe29a4ed8308206172dd11b496216) - [JPA] Suite de [#542](https://github.com/klee-contrib/topmodel/issues/542) : l'annotation JoinColumn ne doit pas être générée pour les oneToOne reverse

## 3.5.6

- [`5ee5e5`](https://github.com/klee-contrib/topmodel/commit/ba4169efb0c0554246b5298197bf46fa4232d9f8) - [JPA] Ajout du mappedBy dans le cas reverse OneToOne (non recommandé)
  Fix [#542](https://github.com/klee-contrib/topmodel/issues/542)

## 3.5.5

- [`ba4169efb0`](https://github.com/klee-contrib/topmodel/commit/ba4169efb0c0554246b5298197bf46fa4232d9f8) - [JPA] Ajout annotations manquantes dans le cas MapsId

## 3.5.4

- [`88dda9c`](https://github.com/klee-contrib/topmodel/commit/88dda9cf83d6d158e34f0f29f587c1f62147219f) - [JPA] Include type type imports in MapId property
  Fix [#538](https://github.com/klee-contrib/topmodel/issues/538)

## 3.5.3

- [`79fee2e`](https://github.com/klee-contrib/topmodel/commit/79fee2ea912304c4538158e80b278e9c12894a6c) - [Jpa] Update property handling for reverse associations in JpaModelPropertyGenerator

## 3.5.2

- [`83fc853`](https://github.com/klee-contrib/topmodel/commit/83fc853f9e64abcd980b66c9168e87557775367e) - [JPA] Désactive la génération du métamodèle en mode JDBC
- [`e3766ce`](https://github.com/klee-contrib/topmodel/commit/e3766ce51f44b7e8f5acfadea8f521a6601a9d4c) - [JPA] Fix import PK FK en trop dans les DAOs

## 3.5.1

- [`02c41bf`](https://github.com/klee-contrib/topmodel/commit/02c41bfd719b7fa8de48714a0fff4a181dd4c82d) - [JPA] Gestion package vide
- [`7aaf564`](https://github.com/klee-contrib/topmodel/commit/7aaf5643e377568d762dcb43d7b89f3832d31fe0) - [JPA] Fix génération mapper association => composition
- [`60ed209`](https://github.com/klee-contrib/topmodel/commit/60ed20949a84d7f835203e65563526b1827db924) - [JPA] Retrait génération mappers composition pour JDBC
- [`14ad65f`](https://github.com/klee-contrib/topmodel/commit/14ad65fbfa5ab36309556ff4cac18b3e30de6d38) - [JPA] Fix mapper vers PK association oneToOne

## 3.5.0

Compatibilité avec TopModel 3.8

- [`06bfc01`](https://github.com/klee-contrib/topmodel/commit/06bfc01e6589e5e6090f46443a35ab72024c52f4) - Remove persistence mode, hardcode Jakarta.
- [`61b7dc6`](https://github.com/klee-contrib/topmodel/commit/61b7dc6526d3aaaaf7284ccdb6997412d31fdd4f) - [JPA] Fix calcul nom package

### **breaking changes**

- La config `persistenceMode` a été retirée, elle vaut toujours `jakarta` maintenant.
- La casse des modules est respectée dans les chemins de fichiers (attention à bien mettre des `:lower` si besoin dans vos variables `module` dans vos configs du coup)
- Les alias d'association persistés en EnumsAsEnums sur des enums sont bien des enums
- Les alias de composition ont bien l'annotation @Valid comme les compositions classiques
- Le commentaire qui référence la propriété originale d'un alias référence désormais la propriété parente directe dans le cas d'un alias d'alias.
- En mode JDBC, les associations obligatoires ont bien une annotation @NotNull comme les autres propriétés

## 3.4.5

- [`ae31dd`](https://github.com/klee-contrib/topmodel/commit/ae31ddf9114f897234cf8bfdbc55bb697bdf6859) - [JPA] Support des variables par tag dans apisName

## 3.4.4

- [`fe155bf`](https://github.com/klee-contrib/topmodel/commit/fe155b2e859c3610bf249ae873f1d3acd7cbe6a5) - [JPA] Donne la possibilité de personnaliser le nom des apis clientes et serveur

## 3.4.3

- [`8fa96aa`](https://github.com/klee-contrib/topmodel/commit/8fa96aa786bf5d0fd6ff8b104c307a691df68be0) - [JPA] Fix mauvais tag pris en compte dans un import d'enum as enum

## 3.4.2

- [`c4f026`](https://github.com/klee-contrib/topmodel/commit/c4f0263546f2324457c53e004d2e87977adaaf01) - [JPA] Enums : les enums ne doivent pas avoir leur case modifiée (sinon dans le cas de code généré avec tmdgen on perd la case originale)
- [`84b53b`](https://github.com/klee-contrib/topmodel/commit/84b53b00174de91b95c08e57395e6b44550a4fbe) - [JPA] Fix nom setter dans le cas preservePropertyCasing

## 3.4.1

- [`543a7a`](https://github.com/klee-contrib/topmodel/commit/543a7a953f359c524142d45b0b351bb974cc69a7) - [JPA]
  - Dans le cas d'une enum, correction du nom référencé dans le cas où celui-ci n'est pas en constant Case
  - Correction du nom du getter dans le cas `preservePropertyCasing`
  - Ajout d'une erreur dans le cas d'alias vers oneToMany d'association reverse de classe avec pk composite

- [`b4b754`](https://github.com/klee-contrib/topmodel/commit/b4b754dbcb51da93e1719efba25ea44a02741624) - [JPA] Restreindre la génération des traductions des valeurs aux seules classes avec reference: true

## 3.4.0

- [`509`](https://github.com/klee-contrib/topmodel/pull/509) - [JPA] Met en place la génération du métamodèle

  Le metamodèle est une représentation typée et statique des entités, leurs attributs et relations.

  Il permet notamment de faciliter l'utilisation des criteria builder en évitant l'utilisation de chaînes de caractères pour spécifier des entités.

  Le metamodèle devant respecter des règles de nommage et de localisation dans les fichiers sources (entre autres), des solutions existent pour le générer automatiquement (voir hibernate-jpamodelgen). La génération de code étant le coeur de topmodel, nous avons fait le choix d'inclure aussi les métamodèles afin de réduire les dépendances des projets à des librairies.

  Documentation:
  - Spec (Voir le chapitre 5): <https://download.oracle.com/otndocs/jcp/persistence-2.0-fr-eval-oth-JSpec/>
  - Exemple d'utilisation: <https://www.baeldung.com/hibernate-criteria-queries-metamodel>

- Compatibilité avec `preservePrimaryKey: true` de TopModel 3.6

## 3.3.10

- [`897874`](https://github.com/klee-contrib/topmodel/commit/89787487c8ef32aabe4126d3bf22fbfd8e70159e) - [JPA] Ne pas écrire les getter ni les setter dans le cas où l'annotation Data a été posée

## 3.3.9

- [`9d8418`](https://github.com/klee-contrib/topmodel/commit/9d8418e6b36c6a84d4aebc71c363a4f0bfcd0ca5) - [JPA] Ordonner par ordre alphabétique les annotations des paramètres des méthodes

## 3.3.8

- [`bc8803a`](https://github.com/klee-contrib/topmodel/commit/bc8803a50db86437fe87116931d63b2ad531a8fc) - [JPA] Fix Respect de l'ordre de déclaration des paramètres dans les endpoints d'api server

## 3.3.7

- [`2fcb8d7`](https://github.com/klee-contrib/topmodel/commit/2fcb8d789d38b8a9bda1ea35d644f871f412245d) -[JPA] Respect de l'ordre de déclaration des paramètres dans les endpoints d'api server
  Fix [#506](https://github.com/klee-contrib/topmodel/issues/506)

## 3.3.6

- [`01e502e`](https://github.com/klee-contrib/topmodel/commit/01e502e4557d7f365e0b27edcae50d9133f25a2f) - [JPA] Fix imports et nom des getters dans les mappers

## 3.3.5

- [`4b17b5f`](https://github.com/klee-contrib/topmodel/commit/4b17b5f88eb2eca970a37662d4f7eef8c16378b2) - [JPA] Fix régression getter "boolean" avec "get" au lieu du "is" attendu

## 3.3.4

- [`69bdc57`](https://github.com/klee-contrib/topmodel/commit/69bdc5797ea6917cb0291509d947ea34e01d8a1e) - [JPA] URLs d'API incohérentes entre Spring et FeignClient Fix [#505](https://github.com/klee-contrib/topmodel/issues/505)

## 3.3.3

- [`2c9b38b`](https://github.com/klee-contrib/topmodel/commit/2c9b38b8e122e5182121437ec8cd17845eaf12f5) - [JPA] Fix disparition des extends

## 3.3.2

- [`621c637`](https://github.com/klee-contrib/topmodel/commit/621c637d89f37cea2473219dd3d6c122a2694729) - [All] Fix gestion langage par défaut

## 3.3.1

- [`247c52c`](https://github.com/klee-contrib/topmodel/commit/247c52c3a131603ef7175c77db21773380349e78) - [JPA] Fix ignorer les propriétés non accessibles dans le cas alias

## 3.3.0

Compatibilité avec TopModel 3.3

- [`d529c36`](https://github.com/klee-contrib/topmodel/commit/d529c36d06685af01c17bef50a11f50ccec12b16) - [JPA] Le commentaire dans une interface doit être celui de la property
- [`40e873a`](https://github.com/klee-contrib/topmodel/commit/40e873a97c12f57a1547b07f392f5e3ecc93a50f) - [JPA] Fix résolution variables resourcesPath. Suppression du noArgConstructor dans le cas extends
- [`5608767`](https://github.com/klee-contrib/topmodel/commit/5608767f480de928feb120a3e4d09105720d292d) - [JPA] Fix espaces en trop dans la génération enumsAsEnums
- [`613a307`](https://github.com/klee-contrib/topmodel/commit/613a3070c812b8b18bb0a0cbc35b359906dbddd9) - [JPA] Gestion du cas où il y a des '.' dans le rootModule
- [`cf672ca`](https://github.com/klee-contrib/topmodel/commit/cf672ca8953e51bf9e6243ffd65649c4c7456a47) - [JPA] Tri des propriétés par ordre alphabétique pour obtenir un ordre déterministe

Ces évolutions vont impacter le code généré, mais la plupart d'entre-elles ne sont que de la mise en forme (corrigée). Cette mise à jour peut être faite sans crainte 😉

## 3.2.1

- [`0637de6`](https://github.com/klee-contrib/topmodel/commit/0637de6e18cc64f5cce07897574517feafbc8dcb) - [JPA] Uniformisation cascade=ALL sur le oneToMany et reverse ManyToOne

## 3.2.0

Compatibilité avec Topmodel 3.2

- [`f38a662`](https://github.com/klee-contrib/topmodel/commit/f38a662c9aa7cb4b1c2835a178b5d1d6de4377b7) - [JPA] Fix imports extends

## 3.1.0

Support pour `rootModule` dans la config.

## 3.0.1

- [`ad3e477`](https://github.com/klee-contrib/topmodel/commit/c7707e66eaefc0c016c403beab6030df8b1e4d1c) - [JPA] Fix mauvais imports annotations
- [`e1563e1`](https://github.com/klee-contrib/topmodel/commit/c7707e66eaefc0c016c403beab6030df8b1e4d1c) - [JPA] Ne pas générer les getter & setters si les annotations lombok sont présentes

## 3.0.0

Compatibilité avec TopModel 3

La propriété `fieldsEnum` est désormais une liste, dont les éléments peuvent être `persisted` et/ou `non-persisted`.

## 1.11.0

- [#488](https://github.com/klee-contrib/topmodel/pull/488) - In java mapper for list set target to null if source is null
- [`42c8290`](https://github.com/klee-contrib/topmodel/commit/42c8290e904853149a80dfc3010582830988ccfe) - [JPA] Mapper "from" sources/target en public, nommé "mapXXX"

  La méthode `mapXXX` remplace la méthode `createXXX` avec target qui existait déjà.
  - Avec `mapperInClass: false`, elle était privée, donc aucun breaking change
  - Avec `mapperInClass: true`, elle était publique, donc c'est un **petit breaking change** puisqu'elle change de nom.

## 1.10.4

- [5b875](https://github.com/klee-contrib/topmodel/commit/5b87549c1c2adc67e0ac8aba3cd97713ee493608) [JPA] Fix appel mapper avec null

## 1.10.3

- [0eebf](https://github.com/klee-contrib/topmodel/commit/bfb755568ab7314daca369cf7e893866d9a2fdea) [JPA] Correction de la génération de mappers dans le cas Set

## 1.10.2

- [0ee4d3](https://github.com/klee-contrib/topmodel/commit/0ee4d349c7db207cf7003f117cf9942acc58b7a8) [JPA] Fix default value openApiAnnotations

## 1.10.1

- [f6bd96](https://github.com/klee-contrib/topmodel/commit/f6bd9633f14aac0df62825038b28ed020544a6bc) [JPA] OpenApiAnnotations : le request body nécessite l'annotation RequestBody

## 1.10.0

- [f61389](https://github.com/klee-contrib/topmodel/commit/f61389d0660b6a67051769d3eb22a89f850b59fb) [JPA] Ajout de l'option `openApiAnnotations`
- [ffe32e](https://github.com/klee-contrib/topmodel/commit/ffe32e982c09818a0bc23cc43b598895cfff7ccb) [JPA] Trim end "/" pour les routes

## 1.9.7

- [63834f](https://github.com/klee-contrib/topmodel/commit/63834f3068347784ee9d8db3122318e526113c95) [JPA] Ordre déterministe sur les annotations : de la plus courte à la plus longue. Cette évolution permet d'éviter les modifications d'ordre entre deux versions

- ['486'](https://github.com/klee-contrib/topmodel/pull/486) [JPA] Ajout de l'anotation valid si le parameter est de type ModelAttribute

## 1.9.6

- [ab2775](https://github.com/klee-contrib/topmodel/commit/ab27750932461a677faa08638f08b95d3c30e70d) [JPA]Fix annotation Id Enums as Enums dans le cas d'une PK composite

## 1.9.5

- [8ff538](https://github.com/klee-contrib/topmodel/commit/8ff538c2e8c5cf43b3eaf2a4b5bef9298660da7e) [JPA] Gestion Enums as Enums dans le cas d'une PK composite

## 1.9.4

- [7d8ab0a](https://github.com/klee-contrib/topmodel/commit/7d8ab0a512e2fe6afb2485f8ad9e126e027416f6) [JPA] Les décorateurs ne sont pas pris en compte pour les enums dans le mode EnumsAsEnums

## 1.9.3

- [b0990cf](https://github.com/klee-contrib/topmodel/commit/b0990cf5c38e056728f0454082e4ecf2090153fa) [JPA] Fix annotation Enum pour cas EnumsAsEnum pour un association

## 1.9.2

- [56b67f](https://github.com/klee-contrib/topmodel/commit/56b67f6d2148bcaf5a97357b97f76d2965dac65b) [Générateur JPA] Problème dans la génération d'enums simples en mode enumsAsEnums
  Fix [#485](https://github.com/klee-contrib/topmodel/issues/485)
- [0e4b82](https://github.com/klee-contrib/topmodel/commit/0e4b82d549594a3ac380fb6e1bfd83b8a4a88c01) [JPA] Fix commentaires & ajout annotation @Serial

## 1.9.1

- ['484'](https://github.com/klee-contrib/topmodel/pull/484) [JPA] décalage entre le nom du package dans l'import et l'emplacement pour les enumerations

## 1.9.0

- [`a2eddb`](https://github.com/klee-contrib/topmodel/commit/a2eddb5ad2f70481c9de7c07d3d0c2be20cb8935) - [JPA] Mappers : polymorphisme des méthodes générées
  Fix: [#477](https://github.com/klee-contrib/topmodel/issues/477)

## 1.8.3

- [480](https://github.com/klee-contrib/topmodel/pull/480) Ajoute annotation dans le cadre d'un alias sur une enum pour une clé composite
  fix #478

## 1.8.2

Prise en compte correcte des `extends` de décorateurs de décorateurs (modgen 2.8).

## 1.8.1

- [`2fb8b73`](https://github.com/klee-contrib/topmodel/commit/2fb8b73ba4487b94628116d001ef2478406584da) - Fix breaking change involontaire sur les générateurs suite à modgen 2.7

## 1.8.0

Compatibilité avec les fallbacks de langage d'implémentation de TopModel 2.7

## 1.7.2

- [3d36a6](https://github.com/klee-contrib/topmodel/commit/3d36a6360c7514e43ed959e673ba7dae8ac00247) [JPA] Fix Check source null dans les cas de mappings de compositions

## 1.7.1

- [19e63c](https://github.com/klee-contrib/topmodel/commit/19e63c6b7bffaa554f87dacd67c429aede256ba7) [JPA] Check source null dans les cas de mappings de compositions

## 1.7.0

- [e2b8](https://github.com/klee-contrib/topmodel/commit/e2b89422256eb8c58f3718229f2258f6d74b6d09) [JPA] Donner la possibilité de définir le nom du dao généré

- [948ae](https://github.com/klee-contrib/topmodel/commit/948aeaab3170a452d58e594a38fa8bc9df7ff4e6) [JPA] Protection contre la nullité dans le cas de certains mappers

## 1.6.10

- [f750d](https://github.com/klee-contrib/topmodel/commit/f750de99be706336c994f209870feaa3450f777a) [JPA] Fix imports enums

## 1.6.9

- [65e08](https://github.com/klee-contrib/topmodel/commit/65e0872c0190bb93f779405f8254c58962d6ad4f) [JPA] Corrections imports & jdbc mode

## 1.6.8

- [42efb3](https://github.com/klee-contrib/topmodel/commit/42efb3828c66486244ee715194aebb1d7b72abcc) [JPA] Fix import manquant dans le cadre d'une association persistée vers une classe d'un autre module

## 1.6.7

- [c1a3b2](https://github.com/klee-contrib/topmodel/commit/c1a3b24fc33fc741676fdecb1126e8d9adfabd62) [JPA] Fix import alias d'association d'enum

## 1.6.6

- [ccc854](https://github.com/klee-contrib/topmodel/commit/ccc85468600ee0c698ec7fce6b77580b093b7caf) Fix : [JPA] Association non persistée [#459](https://github.com/klee-contrib/topmodel/issues/459)

## 1.6.5

- [d3ed6a](https://github.com/klee-contrib/topmodel/commit/d3ed6ae2aec14dfee9a179661d4ff69ad1de9945) [JPA] Support pour la génération d'id en mode UUID
  Fixes [#457](https://github.com/klee-contrib/topmodel/issues/457)

## 1.6.4

- [3b194](https://github.com/klee-contrib/topmodel/commit/a90ecffa2b93af5244d4ee2d5ca24c0756b0f8a4) [JPA] Fix imports enum dans les controllers

- [a90ec](https://github.com/klee-contrib/topmodel/commit/a90ecffa2b93af5244d4ee2d5ca24c0756b0f8a4) [JPA] Ajout des espaces entre le if et sa parenthèse.
  Fix enumAsEnum dans le cas manyToMany explicites

## 1.6.3

- [a100a](https://github.com/klee-contrib/topmodel/commit/a100aa225259ce2a71564f95f8b97193c0e5f2b5s) [JPA] Ajout de l'annotation 204 si le controller renvoie void ou Void

## 1.6.2

- [cf7bb0](https://github.com/klee-contrib/topmodel/commit/cf7bb01c78ca15ac9a965fd3b78aec6b312d6299) [JPA] EnumsAsEnums fix génération constructeur

## 1.6.1

- [3133a](https://github.com/klee-contrib/topmodel/commit/3133a91296e0ce50ded4e4b5e60cfa64f50175f7) [JPA] Fix génération mappers

## 1.6.0

- [bfce6](https://github.com/klee-contrib/topmodel/commit/bfce65f7f62e47a5c43fc2759ab11b9194fec928) Implémentation JPA utilisation de :path

**Breaking change**: Les configuration de chemin (`EntitiesPath`, `dtosPath`, `apiPath` etc) qui contiennent des `.` doivent maintenant être remplacées par des `/`. La partie du chemin après le `:` est toujours le nom du package cible.

Exemple : `javagen:topmodel.jpa.sample.demo.entities` devient `javagen:topmodel/jpa/sample/demo/entities`

Par ailleurs, il est possible de définir des variables dans la configuration de la génération. Ces variables peuvent être utilisées dans les chemins de sortie. Si ces variables contiennent des `.`, ils peuvent automatiquement être remplacés par des `/` avec l'opérateur `:path`. De même, si un path contenait le mot réservé `module`, il faut désormais le remplacer par `{module:path}`, encore une fois pour remplacer les `.` par des `/`.

Exemple : `javagen:{app:path}/entities/{module:path}`

## 1.5.6

- [32c1e](https://github.com/klee-contrib/topmodel/commit/32c1e21f1a20940a25670fda12ab1c080f7366db) [JPA] : Erreur lors de l'ajout d'un prefix sur une interface FeignClient

Fix [#447](https://github.com/klee-contrib/topmodel/issues/447)

## 1.5.5

- [06a1a](https://github.com/klee-contrib/topmodel/commit/06a1a02dbfb8361e918744f588d82de084805b13) [JPA] Erreur lorsqu'on génère une entité persistée alors que le type sql n'est pas défini
  Fix [#446](https://github.com/klee-contrib/topmodel/issues/446)

## 1.5.4

Release technique

## 1.5.3

- [4add3](https://github.com/klee-contrib/topmodel/commit/4add3156138fae8612ff1f511a4c460d929c00ea) [JPA] Incompatibilité entre décorator et référence Fix [#441](https://github.com/klee-contrib/topmodel/issues/441)

> **Attention** : Nécessite modgen v2.4.2

## 1.5.2

- [af781](https://github.com/klee-contrib/topmodel/commit/af7812819384051ca347c2c207fdc4f26ea7fb5a) [JPA] annotation @Digits incomplète. Fix [#440](https://github.com/klee-contrib/topmodel/issues/440)

## 1.5.1

- [f54d39](https://github.com/klee-contrib/topmodel/commit/f54d3932d6cf316ed6d49b0f006fd4572bf826a8) [JPA] Fix annotation digits && size

## 1.5.0

- [e48e5a](https://github.com/klee-contrib/topmodel/commit/e48e5a0e1ec3ab5634cb0ac4d5af78c55c8bfae7) [JPA] Ajouter les annotations de validations @Size ou @Digits aux Dtos des propriétés dont les domains définissent Length ou Scale
  Fix #437

> BREAKING CHANGE : Certaines api risquent de renvoyer des erreurs `400`

## 1.4.0

Compatibilité avec `ignoredFiles` de TopModel 2.4

## 1.3.0

- [#434](https://github.com/klee-contrib/topmodel/pull/434) - Enumérations représentant totalement l'entité. Ajout du mode `enumsAsEnums`

## 1.2.5

- [48855](https://github.com/klee-contrib/topmodel/commit/48855ffee1a89e8157770b720c3dbc72aa563241) [JPA] Fix api client génériques

## 1.2.4

- [afbcb](https://github.com/klee-contrib/topmodel/commit/afbcbd1801f334cf660dfceba430ec0090eb8bbd) [JPA] Amélioration typage méthode, annotation et paramètre Fix #429, #430

## 1.2.3

- [deeed](https://github.com/klee-contrib/topmodel/commit/deeed8d1703ee0009d642b681469f01a65abcabb) [JPA] annotation @NotNull non générée Fix #428

## 1.2.2

- [90a2c](https://github.com/klee-contrib/topmodel/commit/90a2c757fd7580dddd0bce938374db702db853a2) [JPA] Fix génération séquence

## 1.2.0

- [4e3b6b](https://github.com/klee-contrib/topmodel/commit/4e3b6b7072937a40aa0717b585c0bf231908d5e7) [JPA] Le spring client doit retourner un ResponseEntity (pour gérer les différents codes Http)

> BREAKING CHANGE: Les api clientes générées avec `SpringClient` ne renvoient plus l'objet `D` directement, mais un objet `ResponseEntity<D>`.

## 1.1.3

- [8e6c7e](https://github.com/klee-contrib/topmodel/commit/8e6c7e91211edf29108254fc0aef630157c69c90) [JPA] Fix annotation Column sur association manyToMany
- [a8cfea](https://github.com/klee-contrib/topmodel/commit/a8cfea155d4bcfe6d196cd9e8de2e529d16dea98) [JPA] Fix import alias de composition dans un module distant

## 1.1.2

- [429ffe](https://github.com/klee-contrib/topmodel/commit/429ffe4fc8c135fa4b13d36300b7875b7568206d) [JPA] Suppression de l'initialisation des newable types pour les dtos

## 1.1.1

- [95ebd](https://github.com/klee-contrib/topmodel/commit/95ebd7e79a6e482aaa6b7268fd6efe3084a26ff1) [JPA] Suite refacto

## 1.1.0

- [5849b8](https://github.com/klee-contrib/topmodel/commit/5849b8a30aa2a69954bc9fd2a6d2957ae1c52a82) [JPA] Créer un mode FeignClient dans le générateur d'API client
  Fix #419

- [db1f14](https://github.com/klee-contrib/topmodel/commit/db1f14fd5aa5e71f9667a448f419dfa5838b42dc) [JAVA] annotation absente sur un champ issu d'une composition #414

Breaking changes :

- Suppression du mode `enumShortcut`
- Les DAO des listes de références ne sont plus générés. La première génération risque de les supprimer
  - Annuler la suppression des DAO utilisés. Normalement, il y en a peu, d'où la suppression de la génération automatique...

## 1.0.11

- [d31beb](https://github.com/klee-contrib/topmodel/commit/d31beb5e0d42178e62f6b19316abcbbccde8884d) Fix Initialisation enum dans le cas d'alias ou d'association : cas null

## 1.0.10

- [acddcfe](https://github.com/klee-contrib/topmodel/commit/acddcfe1ed07577a7188768d674ee805764da6d4) Fix Initialisation enum dans le cas d'alias ou d'association

## 1.0.9

- [`e01da3f`](https://github.com/klee-contrib/topmodel/commit/e01da3f1d3b8c0dc39fe1eb8e206b953efb4b882) Problème import java entre deux classes générées Fix #398

## 1.0.8

- [`ab967cd`](https://github.com/klee-contrib/topmodel/commit/ab967cd621e914618d141d62d5182f113fbc306c) Correction converter dans le cas de composition

## 1.0.7

- [#395](https://github.com/klee-contrib/topmodel/pull/395) - Accolades sur le "if liste null".

## 1.0.6

- [`e0f01b8e`](https://github.com/klee-contrib/topmodel/commit/e0f01b8ea3d404aa196cfacd85f85564462bf581) Correction régression nullable

## 1.0.5

- [`97bc094a`](https://github.com/klee-contrib/topmodel/commit/97bc094a94e52167fd0bb86d1aca5308dbfc0593)
  - Enums :
    - Les setters ne sont plus générés
    - Les valeurs sont placés en premier
    - Ajout de l'annotation `@Transiant`
    - Les DAOS ne sont plus générés
    - Les `;` en fin d'enum ne sont plus générés lorsqu'ils sont inutiles
  - L'attribut `nullable` n'est plus renseigné lorsqu'il s'agit de la valeur par défaut

BREAKING CHANGES : - Les setters ne sont plus générés - les DAOS n'étant plus générés, ceux existant seront supprimés à la première génération

## 1.0.4

- [`aafe5e0c`](https://github.com/klee-contrib/topmodel/commit/aafe5e0c0b286a610e783d41d06da9ff74232c6a) - Fix formattage hashcode

## 1.0.3

Version initiale.
