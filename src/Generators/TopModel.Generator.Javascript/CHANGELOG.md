# Changelog Javascript

## 5.0.4

- [`928756d`](https://github.com/klee-contrib/topmodel/commit/928756d940ac78891b83f4144be5a3d0debafd50) - Support des templates dans les commentaires

## 5.0.3

Résolution breaking changes sur les values héritées de TopModel 5.1

## 5.0.2

- [`6b6e68c`](https://github.com/klee-contrib/topmodel/commit/6b6e68c98e8d7752003106faa6159492983688e6) - [JS] Fix génération définition référence si readonly reference pas enum

## 5.0.1

- [`c430250`](https://github.com/klee-contrib/topmodel/commit/c430250033ef6c63e747c527765ecc09a1299bb3) - [JS] Fix tri traductions références

## 5.0.0

Compatibilité avec TopModel 5.0

## 4.5.2

- [`9a5c8d7`](https://github.com/klee-contrib/topmodel/commit/9a5c8d7d5dbb085d7e4894ed2b78498b20b74297) - [Javascript] Fix génération du fichier de commentaire ne tenant pas compte de la langue

## 4.5.1

- [`6c99eab`](https://github.com/klee-contrib/topmodel/commit/6c99eab393440838ade979c057e2502b8795ed1a) - `i18n.allowPropertyLabelFallback`, pour uniformiser le fallback du label vers le nom

  Le générateur JS respecte la nouvelle option `i18n.allowPropertyLabelFallback: false`, pour ne plus générer des clés de resources pour des propriétés sans libellé (en utilisant leur nom à la place). Avec cette option, les libellés manquants ne seront donc plus générés dans les entités non plus.

- [`f84d376`](https://github.com/klee-contrib/topmodel/commit/f84d376540494b3cdb8429949493d08ab2937e83) - `i18n.defaultLang: null`

  Le générateur JS de ressources de commentaires ignore `defaultLang: null` et le considère comme `defaultLang: ""`, puisque les commentaires ne sont générés que pour la langue par défaut.

## 4.5.0

Compatibilité avec TopModel 4.7 (support pour `paramLocation` sur les propriétés).

**breaking changes**

- Dans les clients d'API, les paramètres obligatoires sont désormais toujours générés comme non nullables (auparavant, les params `query` étaient toujours facultatifs).
- Le générateur d'API Nuxt a été retiré.

## 4.4.1

- [`8fc7bcb`](https://github.com/klee-contrib/topmodel/commit/8fc7bcb4c4dc842eccaffea12151ef0ba2edb880) - [JS] Fix génération interface simple qui prenait pas en compte optionalPrimaryKeys

## 4.4.0

- [#592](https://github.com/klee-contrib/topmodel/pull/592) - Propriétés required non optionnelles dans les interfaces + `optionalPrimaryKeys`

  **breaking changes** :
  - Pour `entityMode` `none` et `untyped`, les propriétés obligatoires sont désormais générées avec des propriétés non optionnelles. Le comportement est aligné sur ce que fait `@focus4/entities` utilisé par le mode typé depuis sa 12.13.
  - Les (alias de) clés primaires ne sont plus générées comme étant facultatives (ce qui a un impact sur le point précédent). Vous pouvez restaurer le comportement précédent en utilisant `optionalPrimaryKeys: true`.

## 4.3.1

- [`284312b`](https://github.com/klee-contrib/topmodel/commit/284312b525db1345da4b2829ef8282666d27a044) - [c#/jpa/sql/js] Fix '\n' en dur qui restaient

## 4.3.0

Compatibilité avec TopModel 4.6 (tags de propriétés).

## 4.2.5

- [`67daa99`](https://github.com/klee-contrib/topmodel/commit/67daa99638450a72db864eafb465c43d7bcdd586) - [js/csharp] Fix retours à la ligne \r\n restants en dur

## 4.2.4

- [`b7e0953`](https://github.com/klee-contrib/topmodel/commit/b7e095352b94eb7c105ab2b936f93602a17a9f0e) - [JS] Fix bug import de types pour la génération des enums

## 4.2.3

- [`5d0b5ce`](https://github.com/klee-contrib/topmodel/commit/5d0b5ce0e4fe60ca22ff13efbfcc5856651a0b66) - [JS] Fix génération liste récursive en mode focus

## 4.2.2

- [`6917bf`](https://github.com/klee-contrib/topmodel/commit/6917bf9abfeddccf949f2482ab5a16c4a24c6f29) - Trie des valeurs selon la defaultProperty ou la orderProperty

## 4.2.1

- [`d6ca9ac`](https://github.com/klee-contrib/topmodel/commit/d6ca9ace2aac80df42b8e1c82d7e20ca93a408be) - Fix association enum class readonly vers enum class readonly

  Corrige le type des associations classes générées dans les enums.

## 4.2.0

- [`4a2d7cc`](https://github.com/klee-contrib/topmodel/commit/4a2d7ccbfc2dbd932f56f0bcb8f8cd3cb32e95a8) - [JS] references => enums

  **breaking changes**:
  - Les fichiers `references.ts` ont été renommés en `enums.ts` et ne comportent désormais plus que les enums (il pouvait y avoir certaines listes de références dedans également aussi). Le nom est configurable via le nouveau paramètre `enumsFileName` (vous pouvez donc mettre `enumsFileName: references` pour minimiser les impacts)
  - Le paramètre `referenceMode` a été supprimé : les listes de valeurs seront générées si la classe enum est readonly (ou `enum: true`) comme en JPA ou en C#, et non généres sinon. Une classe `reference: true` aura toujours (et c'est la seule chose que cette propriété fait désormais) son objet de définition de liste de référence (`{type, valueKey, labelKey}`) de généré. Si on génère les valeurs, alors cet objet sera maintenant de la forme `{list, valueKey, labelKey}` (cet objet pourra être utilisé dans le store de référence Focus à partir de la 12.11).

## 4.1.1

- [`99f8bf8`](https://github.com/klee-contrib/topmodel/commit/99f8bf8a2da4468b3f3c3124d7a3e3596cd571bd) - [JS Client] Fix gestion des réponses primitives dans les retours d'API

## 4.1.0

Compatibilité avec TopModel 4.1 (enums sans PK)

## 4.0.0

Compatibilité avec TopModel 4.0, les impacts propres aux générateurs Javascript sont détaillés dans le changelog général de la version.

## 3.6.1

- [`4cf51`](https://github.com/klee-contrib/topmodel/commit/4cf5171f36027b3f9cac860799bf4591d4b9753f) - [Angular] Fix requête delete avec body

## 3.6.0

Compatibilité avec Topmodel 3.8

## 3.5.1

- [`963d963`](https://github.com/klee-contrib/topmodel/commit/963d96319f4727a67ad40b7dbdabda483837ef62) - [JS / Fetch] Fix type de retour pour arrays

## 3.5.0

- [`#518`](https://github.com/klee-contrib/topmodel/pull/518) - Mode `fetch`, par défaut, pour la génération des endpoints

  **breaking changes** : La valeur par défaut de `apiMode` est désormais `fetch` (le nouveau mode de génération introduit dans la PR), au lieu de `vanilla`, maintenant renommé `legacy`.

## 3.4.0

Compatibilité avec `preservePrimaryKey: true` de TopModel 3.6

## 3.3.1

- [`c6f28d9`](https://github.com/klee-contrib/topmodel/commit/c6f28d9ca2490e03eb1457baec14528872b5eeac) - [JS] Fix régression regroupement import domaine + entityTypesPath
- [`cdbc565`](https://github.com/klee-contrib/topmodel/commit/cdbc5654f785cb559e75cdef9cbb6f9c3af21fac) - [JS] Génération du nom de propriété à la place du label si non traduit

## 3.3.0

- [`be78f05`](https://github.com/klee-contrib/topmodel/commit/be78f056081d47e76b87b9cb6a1a7dd6f9b4c5d6) - [JS] `entityMode: focus`, pour cibler `@focus4/entities`
- [`c0605fb`](https://github.com/klee-contrib/topmodel/commit/c0605fbbd5315fc422991f9346ab5f89615ddf78) - [JS] Regroupe les imports des domaines et des types si nécessaire (fix #499)
- [`343e7d2`](https://github.com/klee-contrib/topmodel/commit/343e7d24ab02baab73a08a331e2812a41d5c826d) - [AngularApiClient] `observe: "response"` si `responseType: "blob"` (fix #508)

## 3.2.1

- [`621c637`](https://github.com/klee-contrib/topmodel/commit/621c637d89f37cea2473219dd3d6c122a2694729) - [All] Fix gestion langage par défaut

## 3.2.0

Compatibilité avec TopModel 3.3

## 3.1.0

Support pour `rootModule` dans la config.

## 3.0.0

Compatibilité avec TopModel 3

## 1.4.4

- [`82e531a`](https://github.com/klee-contrib/topmodel/commit/82e531a78dc114ed4112ce48c6b6a16fc1e26119) - [JS] Fix groupby submodule dans les traductions sans camelCase

## 1.4.3

- [`d4a16e9`](https://github.com/klee-contrib/topmodel/commit/d4a16e9a45cede8403cbaf9d71c1e9da2f2f1983) - [JS] Fix régression fillFormData client angular

## 1.4.2

- [`76cd1c8`](https://github.com/klee-contrib/topmodel/commit/76cd1c868e45828d729d39eeb0c859fb5b4dbb02) - [JS] Génération de fillFormData avec un for...of au lieu de data.forEach

## 1.4.1

- [`2fb8b73`](https://github.com/klee-contrib/topmodel/commit/2fb8b73ba4487b94628116d001ef2478406584da) - Fix breaking change involontaire sur les générateurs suite à modgen 2.7

## 1.4.0

- Compatibilité avec les fallbacks de langage d'implémentation de TopModel 2.7
- [#472](https://github.com/klee-contrib/topmodel/pull/472) - Fix résolution des variables dans FetchPath

## 1.3.2

- [`6c6f2`](https://github.com/klee-contrib/topmodel/commit/6c6f24213f125a88b8a683b5116093faef2825ad) - [JS] {lang} ajouté en trop sur index.ts : Fix [#451](https://github.com/klee-contrib/topmodel/issues/451)

## 1.3.1

- [`da591`](https://github.com/klee-contrib/topmodel/commit/8f9b2535d25ca7918176e7f0c3b62c441612a877) -[JS] Manque `reportProgress`

## 1.3.0

- [`9ad2e0`](https://github.com/klee-contrib/topmodel/commit/8f9b2535d25ca7918176e7f0c3b62c441612a877) - [Angular] : Permettre l'ajout d'un `HttpOptions` lors de la génération d'un service d'upload de fichier
  Fix [#448](https://github.com/klee-contrib/topmodel/issues/448)

- [`e4614`](https://github.com/klee-contrib/topmodel/commit/e4614c7206e701f937cdf17e7fcbfc0d2178280b) - [Angular] Utilisation des nouvelles api inject() dans la génération des services
  Fix [#413](https://github.com/klee-contrib/topmodel/issues/413)

## 1.2.0

Compatibilité avec `ignoredFiles` de TopModel 2.4

## 1.1.7

- [`8f9b253`](https://github.com/klee-contrib/topmodel/commit/8f9b2535d25ca7918176e7f0c3b62c441612a877) - [JS] Config javascript entityTypesPath ne créée pas des imports relatifs : Fix #426

## 1.1.6

- [`f3e4479`](https://github.com/klee-contrib/topmodel/commit/f3e447955bdb11c30deb6c3d55fa51bb0b3890f1) - [JSResourceGen] Fix génération libellés de classes avec le même nom qu'un sous module (...)

## 1.1.5

- [`4037be2`]([Core/JS] Fix "strictIfUppercase" manquant sur camel/pascal case des noms de propriétés) - [Core/JS] Fix "strictIfUppercase" manquant sur camel/pascal case des noms de propriétés

## 1.1.4

- [`437fc7b`](https://github.com/klee-contrib/topmodel/commit/437fc7b20114047d51f6b5100f3214f483920324) - [JS] Support de {module} (et {lang}) dans modelRootPath et resourceRootPath

## 1.1.3

- [ec2934d](https://github.com/klee-contrib/topmodel/commit/ec2934d07f8ddcc64992d0f436212e2a190d6a6f) [Angular] problème check nullité dans le cas d'un boolean en paramètre d'un endPoint Fix #418

## 1.1.1

- [7183e6d](https://github.com/klee-contrib/topmodel/commit/7183e6dfc6261e7e096ebc24f0ebb6b70b819442) Ne pas prendre le chemin relatif si le `fetchPath` ne commence pas par '.' (conformément à la documentation)

## 1.1.0

- [#400](https://github.com/klee-contrib/topmodel/pull/400) - Ajout entityMode "none"

## 1.0.7

- [#389](https://github.com/klee-contrib/topmodel/pull/389) - Prise en compte des returnType Blob et ArrayBuffer Hot fix x3

## 1.0.6

- [#389](https://github.com/klee-contrib/topmodel/pull/389) - Prise en compte des returnType Blob et ArrayBuffer Hot fix x2

## 1.0.5

- [#389](https://github.com/klee-contrib/topmodel/pull/389) - Prise en compte des returnType Blob et ArrayBuffer Hot fix

## 1.0.4

- [#389](https://github.com/klee-contrib/topmodel/pull/389) - Prise en compte des returnType Blob et ArrayBuffer

## 1.0.3

Version initiale.
