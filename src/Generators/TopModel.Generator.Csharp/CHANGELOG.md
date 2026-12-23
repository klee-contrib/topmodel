# Changelog C#

## 5.1.2

- [`928756d`](https://github.com/klee-contrib/topmodel/commit/928756d940ac78891b83f4144be5a3d0debafd50) - Support des templates dans les commentaires
- [`5be5c5f`](https://github.com/klee-contrib/topmodel/commit/5be5c5f11adec64a4822b2fa5c1c218c7f0b7806) - [csharp] Fix génération fk de traduction si la propriété de label vient d'un décorateur
- [`2aa1e04`](https://github.com/klee-contrib/topmodel/commit/2aa1e048da07734b365d87558ac262e5ee975990) - [C#] Fix DatabaseGenerated.None à tort pour les classes non persistées

## 5.1.1

- [`8819567`](https://github.com/klee-contrib/topmodel/commit/8819567d9275156491c8f75dc45249a00cf33101) - [C#] Fix annotation `[Key]` désormais posée pour `ReferenceKey`

  L'évol précédente avait impacté la génération de l'annotation pour ne la mettre que sur les classes persistées (alors qu'avant elle était aussi sur tous les alias de PK simples). Ce correctif clarifie cette génération pour la mettre sur la `ReferenceKey` de la propriété (la clé d'une classe de référence, donc une clé primaire simple, aliasée ou non, ou la première propriété unique d'une classe non persistée), ce qui est cohérent avec son usage effectif dans le code.

## 5.1.0

- [`ba5a50d`](https://github.com/klee-contrib/topmodel/commit/ba5a50d5d2dcc4bf55fe23378a40cee3ae0b7158) - [C#] `noSchemaAttributes` et retrait de `useEFMigrations`

  **impacts** :
  - Les configurations de propriétés dans le DbContext généré ont été regroupées au même endroit (après les FK et les PK)
  - Si vous utilisez `useEFMigrations: false` (qui n'était plus la valeur par défaut depuis longtemps), vous aurez donc du code généré en plus dans le DbContext (avec l'évol précédente, il était devenu trop compliqué de distinguer ce qui n'était utilisé que pour les migrations).

## 5.0.4

Résolution breaking changes sur les values héritées de TopModel 5.1

## 5.0.3

- [`f87e83b`](https://github.com/klee-contrib/topmodel/commit/f87e83b6ef8291a5dde383c2f642f141f1159dd1) - [C#] Fix ";" manquant sur DbContext HasDiscriminator sans sous classes.

## 5.0.2

- [`8b37491`](https://github.com/klee-contrib/topmodel/commit/8b3749178fd0860c0f64b903a5a2aefac8c309dd) - [C#] Ajout annotation [Display] sur les classes enum: true générées

## 5.0.1

- [`85a8a92`](https://github.com/klee-contrib/topmodel/commit/85a8a92d64eaf362dd5778d856737fe6782cf2fc) - [C#] Unification de la résolution des usings + fix de qualification manquante sur le HasData statique du DbContext

## 5.0.0

- Compatibilité avec TopModel 5.0
- Le switch dans le `GetValue` d'une classe enum readonly est désormais généré dans le même ordre que l'enum.

## 4.6.4

- [#607](https://github.com/klee-contrib/topmodel/pull/607) - Gestion du templating {module} pour les variables apiRootPath, dbContextPath et dbContextName- #607

## 4.6.3

- [`4d97444`](https://github.com/klee-contrib/topmodel/commit/4d9744426790f47785ac0b9bba14ecd2fa247f44) - [C#] Fix génération reference accessors async avec kinetix legacy, et cancellation tokens en trop avec noAsyncControllers

## 4.6.2

- [`3509a36`](https://github.com/klee-contrib/topmodel/commit/3509a36fa8de78d7db4c8cbaa0da612d5beee4d7) - [C#] Fix génération enum readonly avec références vers des constantes

## 4.6.1

- [`bff3d79`](https://github.com/klee-contrib/topmodel/commit/bff3d7942ab71c2a670e328ae5e6163ab70b3460) - [C#] Fix imports d'annotations ajoutés à tort pour les valeurs de discriminateurs

## 4.6.0

- [`5e3f159e`](https://github.com/klee-contrib/topmodel/commit/5e3f15902969ef86587d468f402e3be8d0569ed2) - [C#] Modes kinetix references et legacy, pour ne plus générer d'annotations de domaines

  **breaking change** : `kinetix: true/false` a été remplacé par `kinetix: none/references/legacy`. `none` est équivalent à `false`, `legacy` à `true`. Le nouveau mode `references` (**qui est sélectionné par défaut**) ne génère plus que les annotations et les accesseurs pour les listes de référence. En particulier, il ne génère plus les annotations de domaine.

  (Le mode `references` ne génère également plus `[Reference(true)]` pour les listes "statiques" et renseigne juste `[Reference]` partout. Il n'y avait aucune différence entre les deux depuis un moment déjà).

  Remarque : La version 10.1 de Kinetix ne supportera plus que le mode `references`.

## 4.5.12

- [`528d856`](https://github.com/klee-contrib/topmodel/commit/528d856adbc4bd217a8f91e5e3dfd0ce01962b30) - [C#] else

## 4.5.11

- [`5796b61`](https://github.com/klee-contrib/topmodel/commit/5796b613ac769dfa322a8f7a24ef9d5a80cf6334) - [C#] Fix génération DbContext association useClass avec rôle

## 4.5.10

- [`7f4a82c`](https://github.com/klee-contrib/topmodel/commit/7f4a82cbf82767a5296a1efdd2adeb69a9185b98) - [Core/C#/JPA] Fix mauvais tag utilisé pour les sous mappers

## 4.5.9

- [`290a8af`](https://github.com/klee-contrib/topmodel/commit/290a8afc186690bbf3b4bbe6a9b7ec79a706e855) - [C#] Fix évol précédente

## 4.5.8

- [`21abec9`](https://github.com/klee-contrib/topmodel/commit/21abec908a8f15b486f855630acb2d53b2fb1eb4) - [C#] Gestion des appels de mappers to avec référence vers la classe cible dans un mapper pour les associations réciproques.

## 4.5.7

- [`692115d`](https://github.com/klee-contrib/topmodel/commit/692115d7e3471b442480b9bb7c72677776c380a9) - [C#] Fix check de nullabilité en double sur mapper class => class avec sous mapper

## 4.5.6

- [`0c36451`](https://github.com/klee-contrib/topmodel/commit/0c36451188f8b6e7247e2c490f14fc2ca69125d1) - [C#] Fixes génération mapper useClass facultatif + [Required] en trop

## 4.5.5

- [`be7b56a`](https://github.com/klee-contrib/topmodel/commit/be7b56aab63e7a029315e34b4a18e9750aacd542) - [C#] Ajout AsNoTracking() sur les accesseurs de liste de références sans traduction

## 4.5.4

- [`8dcae32`](https://github.com/klee-contrib/topmodel/commit/8dcae32b54ead2bf66bf270f774615ea42e804a7) - [C#] Fix génération MapEnums avec instance statique de nameTranslator

## 4.5.3

- [`235e739`](https://github.com/klee-contrib/topmodel/commit/235e7390c1eb391c198f653df97c2c81e1e9fdf6) - [C#] DBContext : génération des complex properties nestées

## 4.5.2

- [`a50f905`](https://github.com/klee-contrib/topmodel/commit/a50f905b63370666d6d8b742e444d5fd58052888) - [C#] Fix HasDiscriminator avec requiredNonNullable: true
- [`c9629c6`](https://github.com/klee-contrib/topmodel/commit/c9629c60cd62c66c6c68a2334a3d01af53974bf3) - [C#] Fix génération discriminateurs avec classe de base abstraite
- [`05e6d04`](https://github.com/klee-contrib/topmodel/commit/05e6d04c411ba7dfd489986ef7f1155ddab88838) - [C#] Compositions persistées => fix commentaire en trop + migration vers complex property

## 4.5.1

- [`1599d8c`](https://github.com/klee-contrib/topmodel/commit/1599d8ccd5d353f49f5be0c1b37ac3aff41df7a0) - [C#] Génération de la valeur du discriminant dans les héritages + fix useClass quand la classe est pas disponible.

## 4.5.0

- [`6c99eab`](https://github.com/klee-contrib/topmodel/commit/6c99eab393440838ade979c057e2502b8795ed1a) - `i18n.allowPropertyLabelFallback`, pour uniformiser le fallback du label vers le nom

  **impact génération** : Les générateurs de traductions de propriétés (dans le DbContext ou en ResX) incluent désormais par défaut toutes les propriétés, même celles qui n'ont pas de libellé en utilisant leur nom à la place. Il s'agit du même comportement que celui qu'à toujours eu le générateur JS équivalent.

  Vous pouvez revenir au comportement précédent en renseignant `i18n.allowPropertyLabelFallback: false` dans la configuration globale TopModel, mais cela s'appliquera pour tous les générateurs.

## 4.4.3

- [`b636a47`](https://github.com/klee-contrib/topmodel/commit/b636a4746cac2979efd35414569b379b6561d732) - [C#] Fix using manquant pour association `useClass: true`

## 4.4.2

- [`8176476`](https://github.com/klee-contrib/topmodel/commit/8176476c447504be5321d1555dfbec76927e7ad7) - [JPA/C#] Gestion du cas où une pk composite référence une classe qui n'est pas disponible. Ajout des cas de tests correspondants

## 4.4.1

- [`d2fdcae`](https://github.com/klee-contrib/topmodel/commit/d2fdcae78daa7168442e6b2f5788dc8ef95e117c) - [C#] Ajout `base.OnModelCreating(modelBuilder)` dans le DbContext
- [`073932c`](https://github.com/klee-contrib/topmodel/commit/073932ce60d170c8f270c38a980fe3462e32e062) - [C#] Fix conditions de génération des traductions DbContext et/ou ResX

## 4.4.0

Compatibilité avec TopModel 4.7 (support pour `paramLocation` sur les propriétés).

Le générateur client C# gère proprement les paramètres en `form-data`.

**breaking changes**

- Dans le générateur client, les paramètres obligatoires sont désormais toujours générés comme non nullables (auparavant, les params `query` étaient toujours facultatifs).
- Dans le générateur serveur, les paramètres obligatoires `query` et `form-data` n'ont désormais plus de valeur par défaut à 'null'.

## 4.3.4

Support des tags pour `useLowerCaseSqlNames` (par utilisation du socle commun).

## 4.3.3

- [`11b931a`](https://github.com/klee-contrib/topmodel/commit/11b931ae1fc093b8d5c650d25d6d1b25462c9ae5) - [csharp] Fix annotations sur PK association simple

## 4.3.2

- [`b424907`](https://github.com/klee-contrib/topmodel/commit/b424907ae962f78336674a0b12fec2582f7c11c7) - [C#] `usePostgresEnums`

  Cette nouvelle option permet d'utiliser des enums Postgres pour les classes `enum: true`, en générant une méthode d'extension pour configurer la connexion Npgsql.

## 4.3.1

- [`284312b`](https://github.com/klee-contrib/topmodel/commit/284312b525db1345da4b2829ef8282666d27a044) - [c#/jpa/sql/js] Fix '\n' en dur qui restaient

## 4.3.0

Compatibilité avec TopModel 4.6 (tags de propriétés).

- [`845b4e5`](https://github.com/klee-contrib/topmodel/commit/845b4e59fb01aa1c0e235fa6e3fbd6a050b14172) - [C#] `noBaseDbContext`

  **impacts génération** : La génération de la déclaration de classe du DbContext a été normalisée avec les autres classe (il y a un retour à la ligne en plus et la classe de base n'est plus répétée sur tous les partials)

## 4.2.0

Compatibilité avec TopModel 4.5 (stratégies d'héritage persistées, classes abstraites/interfaces, séquences).

## 4.1.5

- [`67daa99`](https://github.com/klee-contrib/topmodel/commit/67daa99638450a72db864eafb465c43d7bcdd586) - [js/csharp] Fix retours à la ligne \r\n restants en dur

## 4.1.4

- [`d600829`](https://github.com/klee-contrib/topmodel/commit/d600829c1e511a83e497f75abab25120aeca964a) - [C#] Fixes `[ReferencedType]` manquants et values dans DbContext avec association `useClass: true`

  **impacts génération** : Vous devriez voir des annotations `[ReferencedType]` générées en plus pour des listes de références non persistées (l'annotation n'était auparavant posée que pour les liste de références persistées, alors qu'il n'y avait pas de raison à ça), et sur des alias de clés primaires multiples (l'annotation n'est pas posée sur des alias de clé primaire puisque cela équivaudrait à ce référencer soi-même, le DTO en question étant un DTO de la classe de référence, mais si la clé est multiple alors c'est une autre classe qui est référencée, qui était une possibilité qui avait été oubliée).

## 4.1.3

- [`63d8bd0`](https://github.com/klee-contrib/topmodel/commit/63d8bd0265e33b65b731ce986e6f2103b8b29776) - [C#/JPA] Fixes sur les valeurs par défaut générées pour associations

  Les valeurs par défaut pour les associations classes sont désormais générées.

## 4.1.2

- [#559](https://github.com/klee-contrib/topmodel/pull/559) - Fix ReferenceAccessorGenerator with translations

## 4.1.1

- [`d632416`](https://github.com/klee-contrib/topmodel/commit/d6324164d4d97e1c9b93aaf8cf9e7071b05fe363) - [C#] Ajout propriété statique `Values` avec toutes les instances des classes enums readonly

## 4.1.0

Compatibilité avec TopModel 4.1 (annotations d'endpoint client ou serveur, indexes non uniques et des enums sans PK)

- [`2b8dfe4`](https://github.com/klee-contrib/topmodel/commit/2b8dfe41bb1ac80bf162ccea38dfaeda3cbdbaa5) - [C#] N'utilise pas les instances readonly si les libellés sont traduits en base de données dans les accesseurs de liste de référence.
- [`ca1dae4`](https://github.com/klee-contrib/topmodel/commit/ca1dae4845322186b1aab8423ef131820e8a2c26) - [C#] Override de `enumCols` dans la config.

## 4.0.0

Compatibilité avec TopModel 4.0, les impacts propres aux générateurs C# sont détaillés dans le changelog général de la version.

## 3.7.0

- [`02e9ea7`](https://github.com/klee-contrib/topmodel/commit/02e9ea73e8b0bb11cbe8721dcb2a6b7854d90217) - [C#] `usePrimaryConstructors` => `dotnetVersion`, et utilisation d'initialiseurs de collections

  **impacts** :
  - L'option `usePrimaryConstructors` (qui était déjà par défaut à `true`) a été remplacée par une option `dotnetVersion`, qui vaut `10` par défaut. Avoir `dotnetVersion` >= 8 est équivalent à avoir l'ancienne option à `true`. De plus, les DataFlows sont désormais également générés avec des constructeurs principaux.
  - Dans les classes, les initialisations de compositions simples sont désormais toujours générées avec un `new()` (qui existe depuis .NET 5...), et les initialisations de composition avec collection sont générées avec un `[]` si `dotnetVersion` > 8.

- [`a4dde22`](https://github.com/klee-contrib/topmodel/commit/a4dde22dbed87a927e64d30552859b5a82970e47) - [C#] ClientApi : Fixes génération query string

  **impacts** :
  - Les query params ne sont désormais générés avec des `.ToString(CurrentCulture.InvariantCulture)` que pour `decimal`, `double` et `float`. Ce n'était en particulier par nécessaire pour `int`, `bool` et les enums.
  - Les dates sont désormais correctement sérialisées en ISO String (avec un `ToString("o")` au lieu de la culture invariante, qui ne génèrerait pas un format standard)
  - En `nullableEnable`/`requiredNonNullable`, la nullabilité des différents paramètres et objets créés dans l'appel est désormais correctement respectée.

- [`8d8764c`](https://github.com/klee-contrib/topmodel/commit/8d8764ce25ad42c8d5d031f02582e3eee9fc0951) - [C#] DbContext : Fix quand la classe a le même nom que le module.
- [`c3a2953`](https://github.com/klee-contrib/topmodel/commit/c3a2953e7c285529ee2304fea296a8a98346723f) - [C#] Class : Fix option "DatabaseGeneratedOption.None"

## 3.6.0

Compatibilité avec Topmodel 3.8

## 3.5.1

- [`f303a99`](https://github.com/klee-contrib/topmodel/commit/f303a99c2957a9aae7efe08e4980c4a196f9cc33) - [C#] Fix '!' manquant en nullable enable avec client sur IAsyncEnumerable

## 3.5.0

- [`865bc42`](https://github.com/klee-contrib/topmodel/commit/865bc4243af20d80b189c1ff0e2356f41f6e9c42) - [C#] `useAsyncReferenceAccessors` (pour Kinetix 10+)
- [`2d17ce6`](https://github.com/klee-contrib/topmodel/commit/2d17ce6600918de2b49d3b7d6ae419b369ee41c3) - [C#] Gestion de IAsyncEnumerable dans les clients d'API

  Ce dernier point est théoriquement un breaking change parce qu'auparavant le client C# remplaçait en douce IAsyncEnumerable en IEnumerable pour continuer à ne pas le gérer...

## 3.4.4

- [`3fb4987`](https://github.com/klee-contrib/topmodel/commit/3fb4987f0ea24cb84959702d164dee55dad9d60c) - [C#] Prise en compte `usePrimaryConstructors` pour le DbContext

  **impact génération** : C'est dans le message de commit 😉

## 3.4.3

- [`e5a0344`](https://github.com/klee-contrib/topmodel/commit/e5a03441170d77848c45a548ffb2d89f7d11b51e) - [C#] DbContext : fix #495

## 3.4.2

- [`4162042`](https://github.com/klee-contrib/topmodel/commit/41620425326d3be0a344668fb4bb2b0ad2a644b0) - [C#] Ajout gestion "customProperty" "example" pour les propriétés dans les classes

## 3.4.1

- [`f6b2234`](https://github.com/klee-contrib/topmodel/commit/f6b2234526f842e32ee523bbb987cfad1ec4cc8f) - [C#] Fix [Required] en trop sur les alias PK

## 3.4.0

Compatibilité avec `preservePrimaryKey: true` de TopModel 3.6

**breaking change** : Le générateur de classe (si on utilise EF Core) ajoute désormais l'annotation `[DatabaseGenerated(DatabaseGeneration.None)]` sur les clés primaires `int`/`Guid` dont le domaine n'a **pas** `autoGeneratedValue: true`. EF Core pose implicitement `[DatabaseGenerated(DatabaseGeneration.Identity)]` sur ces clés primaires, donc globalement ça faisait ce qu'on voulait mais ça ne respectait pas ce qui était écrit dans TopModel à ce sujet 😉.

## 3.3.1

- [`353b306`](https://github.com/klee-contrib/topmodel/commit/353b306187785139b5fcdd6bbbfc1efb46b604de) - [C#] Génération des traductions dans des resx (à choisir avec en BDD)

## 3.3.0

- [`4c8cfb2`](https://github.com/klee-contrib/topmodel/commit/4c8cfb2c9bc1938150a8142bd1f4decf6dd37ea5) - [C#] Génération des inserts de traductions dans le DbContext
- [`c5c042e`](https://github.com/klee-contrib/topmodel/commit/c5c042e5012058db7189edaaedb8e8d100a6ff1a) - [C#] Accesseurs de liste de références qui utilisent la table de traduction, si configurée

  Les générateurs C# respectent désormais la valeur de `translateProperties` et `translateReferences` : ils peuvent générer les inserts de traductions en SQL via EF Core, et générer des accesseurs de listes de référence qui traduisent les libellés s'ils sont dans le DbContext.

  **petit breaking change** : La valeur de `translateReferences` étant à `true` par défaut (récupérée depuis la configuration i18n globale), les libellés des valeurs de listes de références seront générés avec la clé de traduction dans les inserts du DbContext par défaut. Vous pouvez renseigner `false` globalement ou sur la configuration C# pour retrouver le comportement précédent.

## 3.2.1

- [`621c637`](https://github.com/klee-contrib/topmodel/commit/621c637d89f37cea2473219dd3d6c122a2694729) - [All] Fix gestion langage par défaut

## 3.2.0

Compatibilité avec TopModel 3.3

- [`58803dc`](https://github.com/klee-contrib/topmodel/commit/58803dcb1d838471e883143e5615c483bb413bc0) - [C#] Auto-préfixage des variables générées dans les clients/contrôleurs d'API

## 3.1.3

- [`f7b3475`](https://github.com/klee-contrib/topmodel/commit/f7b347537de55e0359c27053c9d461458be11f46) - [C#] Fix annotation [Column] en trop sur xxToMany

## 3.1.2

- [`08dfc43`](https://github.com/klee-contrib/topmodel/commit/08dfc43d97603ac527078e8f466fa6d209c3f9c2) - [Core/C#] Fix required en trop sur associations ToMany

## 3.1.1

- [`c7707e6`](https://github.com/klee-contrib/topmodel/commit/c7707e66eaefc0c016c403beab6030df8b1e4d1c) - [Core] Fix imports d'annotations ajoutés à tort avec les annotations de domaines/décorators

## 3.1.0

- [`5c8bb57`](https://github.com/klee-contrib/topmodel/commit/5c8bb577a7a623af452837717c1974e53c597cc0) - [C#] useCancellationTokens

  Cette nouvelle option permet de générer les clients et les contrôleurs pour les endpoints avec des CancellationTokens.

## 3.0.0

Compatibilité avec TopModel 3

La propriété `mapperLocationPriority` vaut désormais `non-persisted` ou `persisted`.
La propriété `useRecords` ne peut plus valoir que `true` ou `false`.

## 1.6.2

Fix bug de génération du DbContext pour un alias de décorateur (modgen 2.8).

## 1.6.1

- [`2fb8b73`](https://github.com/klee-contrib/topmodel/commit/2fb8b73ba4487b94628116d001ef2478406584da) - Fix breaking change involontaire sur les générateurs suite à modgen 2.7

## 1.6.0

Compatibilité avec les fallbacks de langage d'implémentation de TopModel 2.7

## 1.5.2

- [`6b2182b`](https://github.com/klee-contrib/topmodel/commit/6b2182bdb7aaa6574b684e9f5d4af149f2d382ed) - [C#] Fix usings manquants dans les mappers quand on parse une enum.

## 1.5.1

- [`8ea3a07`](https://github.com/klee-contrib/topmodel/commit/8ea3a071b1944b4f1cde1a33240c54f861ebd7a4) - [C#] Ajout `mappersName` + gestion des transforms dans `referenceAccessorsName`

  **breaking changes** : Les mappers de classes non persistées n'ont plus "DTO" dans le nom, et respecteront le nom donné dans le nouveau paramètre (qui vaut `{module}Mappers` par défaut, comme avant).

## 1.5.0

Suite à la gestion de la transformation `:path` dans TopModel 2.5, le générateur C# ne l'applique plus automatiquement sur la variable `{module}` dans les chemins de fichiers. Cela ne devrait avoir d'impact que si vous utilisiez des sous-modules, et peut se résoudre en appliquant le `:path` explicitement.

## 1.4.0

- [`50c3f6b`](https://github.com/klee-contrib/topmodel/commit/50c3f6b86a71da1e76ca1a63d4372120c788732e) - [C#] Mise au propre de la génération des accesseurs de liste de références

  **breaking changes** :
  - Les interfaces d'accesseurs de liste de références sont désormais séparés en 2, entre ceux qui sont sur des classes persistés et ceux sur des classes non-persistés. Cela permet d'arrêter d'avoir à implémenter un `partial` sur l'implémentation générée (qui n'a elle pas changé) avec les autres listes de références, vous pouvez donc simplement implémenter la deuxième interface directement, ou vous voulez.
  - Les interfaces et implémentations persistées sont générées avec un nom préfixé par `Db` (en plus du `referenceAccessorName`).
  - `referenceAccessorsInterfacePath` n'a plus de valeur par défaut et doit être renseigné pour que les accesseurs soit générés (puisqu'on ne veut plus du tout la générer à côté de l'implémentation 😉)
  - (Les commentaires générés dans les accesseurs sont désormais en français, comme le reste).

- [`b8595e4`](https://github.com/klee-contrib/topmodel/commit/b8595e4bc945c6668374985cdb4f4ace16a16623) - [C#] Plus d'options à "true" par défaut

  **breaking changes** : `enumForStaticReferences`, `usePrimaryConstructors` et `useRecords` sont désormais à `true` par défaut.

## 1.3.0

- [`cf05c8c`](https://github.com/klee-contrib/topmodel/commit/cf05c8c31d8f80179741b2c5d6a07888528207f7) - [C# ApiServer] Annotations [Required] sur les paramètres required
- [`865020e`](https://github.com/klee-contrib/topmodel/commit/865020e969ec65535f0aeaca9c7da09b61321710) - [C#] Fix détermination valueType pour enums avec genericType

**breaking change** : Le `required` est désormais correctement pris en compte sur les paramètres d'endpoint, ce qui va en particulier ajouter des annotations `[Required]` sur vos query params obligatoires. Vous devriez donc vérifier que la valeur de `required` dans le modèle correspond bien à la réalité de votre endpoint, ou alors vous pouvez simplement ajouter des `required: false` jusqu'à ce que le code généré ne change pas (mais ce n'est évidemment pas la meilleure solution 😉)

## 1.2.0

Compatibilité avec `ignoredFiles` de TopModel 2.4

## 1.1.2

- [`75ba587`](https://github.com/klee-contrib/topmodel/commit/75ba58725fcf8c3e0abb495bf60cc0d2c68ca3fa) - [C#] Ajout génération usings de converters dans les mappers

## 1.1.1

- [`c1ec016`](https://github.com/klee-contrib/topmodel/commit/c1ec01639dccc17ece05136ffe85ce1618d925fb) - [C# Server API] Fix ? et = null en trop pour bodyparam: true

## 1.1.0

- [`6aeba30`](https://github.com/klee-contrib/topmodel/commit/6aeba30068b86500e9d73b5d474f354e1e384979) - [C# Server API] Paramètres multipart toujours nullables (comme query)

  C'est un **petit breaking change** parce que tous les paramètres multipart (à priori les fichiers à upload, typés `IFormFile`) sont désormais générés nullables avec un `= null` derrière, commes les query params, ce qui nécessite de les mettre en dernier dans la liste des paramètres. La prochaine version de TopModel incluera une mise à jour du warning existant pour prendre en compte ce cas.

## 1.0.4

- [`2f1fe4a`](https://github.com/klee-contrib/topmodel/commit/2f1fe4a6b7d369b45c2b159c9e9f6b323eb225ff) - [C#] Fix using en trop si `requiredNonNullable`

## 1.0.3

Version initiale.
