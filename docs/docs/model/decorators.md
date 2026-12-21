# Décorateurs

Un **décorateur** (`decorator`) est un objet spécial du modèle peut contenir un **ensemble de propriétés** et des **détails d'implémentation** (classes et interfaces hors modèle, [annotations](/model/annotations)), qui pourra ensuite être appliqué à des [classes](/model/classes), des [endpoints](/model/endpoints), et même d'autres décorateurs dans leurs définitions, sous forme de liste.

Les décorateurs non globaux ne sont pas automatiquement disponibles dans tous les fichiers comme les domaines, donc il faudra qu'ils soient soit importés, soit définis dans le même fichier (comme une classe).

A l'inverse des [classes de type interface](/model/classes#interfaces-et-classes-abstraites), qu'on ne peut d'ailleurs appliquer à d'autres classes, les décorateurs n'ont **pas d'implémentation correspondante dans le code généré**.

## Propriétés

Il n'y a aucune limitation sur les propriétés que l'on peut définir dans un décorateur (on peut mettre des alias, des compositions...).

Ces propriétés sont ensuite recopiées sur les classes, les endpoints (en tant que paramètres) ou les autres décorateurs décorés (littéralement recopiées, il n'y a pas d'alias vers la propriété du décorateur par exemple). Ce sont par la suite des propriétés à part entière de la classe, de l'endpoint, ou du décorateur, qui peuvent être référencées par la suite sans problème (par exemple dans un alias). Leur "location" est en revanche bien dans le décorateur, donc le hover + la navigation dans l'IDE pointe bien vers la déclaration dans le décorateur.

Elles sont ajoutées par défaut en dernier dans la liste des propriétés de la classe ou du décorateur, et en dernier dans les paramètres de l'endpoint (attention du coup à l'erreur de doublon de nom de propriété qui s'affichera sur la propriété du décorateur...). Cet ordre est configurable via la propriété `propertySourceOrder` sur l'objet cible.

Lorsqu'un décorateur avec d'autres décorateurs sera appliqué sur une classe ou un endpoint, l'ensemble des propriétés, des interfaces et des imports de toute la "hiérarchie" de décorateur sera bien pris en compte. Si un décorateur apparaît plusieurs fois dans la "hiérarchie", il devra être posé avec les mêmes paramètres, et sera dédupliqué à l'usage.

## Exemple pour une classe

En Java, nous pouvons ajouter le décorateur EntityListener, pour ajouter l'[annotation](/model/annotations) `EntityListeners` et les propriétés liées :

```yaml
decorator:
  name: EntityListeners
  description: Entity Listener pour suivre les évènements de création et de modification
  annotations:
    - EntityListeners
  properties:
    - name: dateCreation
      comment: Date de création de l'utilisateur
      domain: DO_DATE_CREATION
    - name: dateModification
      comment: Date de modification de l'utilisateur
      domain: DO_DATE_MODIFICATION
```

Son utilisation dans la classe `Utilisateur`

```yaml
---
class:
  name: Utilisateur
  label: Utilisateur
  comment: Utilisateur de l'application
  trigram: UTI
  decorators:
    - EntityListeners
```

Le code généré aura les annotations et les champs issus des décorateurs :

```java
/**
 * Utilisateur de l'application.
 */
@Generated("TopModel : https://github.com/klee-contrib/topmodel")
@Entity
@Table(name = "UTILISATEUR")
@EntityListeners(AuditingEntityListener.class)
public class Utilisateur {

  /**
   * Date de création de l'utilisateur.
   */
  @Column(name = "UTI_DATE_CREATION", nullable = true)
  @CreatedDate
  private DateTime dateCreation;

  /**
   * Date de modification de l'utilisateur.
   */
  @Column(name = "UTI_DATE_MODIFICATION", nullable = true)
  @LastModifiedDate
  private DateTime dateModification;
}
```

## Exemple pour un décorateur

En C#, on pourrait définir un décorateur et son utilisation dans un endpoint comme ceci par exemple :

```yaml
---
decorator:
  name: Authorize
  description: Authorize
  parameters:
    - name: policy
      required: true
      comment: Policy d'autorisation.
  annotations:
    - Authorize:
        policy: "{policy}"
  properties:
    - name: AdditionalParam
      domain: DO_BOOLEEN
      comment: Param
---
endpoint:
  name: Get
  method: GET
  route: /
  description: Get
  decorators:
    - Authorize:
        policy: interne # Les paramètres sont décrits dans la section suivante.
```

Cela générera la route suivante dans un contrôleur :

```cs
/// <summary>
/// Get
/// </summary>
/// <param name="additionalParam">Param</param>
/// <returns>Task.</returns>
[Authorize("interne")]
[HttpGet("/")]
public async Task Get(bool? additionalParam = null)
```

_Remarque : les décorateurs d'endpoints ne fonctionnent que pour la génération serveur des endpoints (C# ou Java)._

_Remarque 2 : `extends`, `implements` et `generateInterface` ne sont évidemment pas utilisés lorsqu'un endpoint est décoré_

## Ciblage des décorateurs

### `target`

Par défaut, un décorateur peut se poser sur n'importe quel objet de modèle.

Via la propriété `target` (qui est une liste) sur le décorateur, il est possible de restreindre les objets cibles possibles parmi la liste suivante :

- `class` : une classe
- `enum-class` : une classe déclarée explicitement avec `enum: class` ou `enum: true` (les enums déduits automatiquement sont exclus)
- `reference-class` : une classe de référence (avec `reference: true`)
- `endpoint` : un endpoint

Lorsqu'un décorateur est posé sur un autre décorateur, les cibles du décorateur cible doivent être incluses dans les cibles du décorateur source (on peut par exemple poser un décorateur `class` sur un décorateur `enum-class` mais pas un décorateur `endpoint` sur un décorateur sans cible).

### `when`

En plus de la `target`, il est possible d'ajouter des conditions de génération par décorateur sur chaque implémentation (la partie `extends`/`implements` du décorateur) via la propriété `when`. C'est aussi une liste qui peut prendre les valeurs suivantes :

- `client-endpoint` : l'objet doit être un endpoint généré en mode client.
- `server-endpoint` : l'objet doit être un endpoint généré en mode serveur.
- `non-persisted` : l'objet ne doit pas être une classe [persisté]e(/model/classes#classe-persistée). (Ca peut être un endpoint par exemple).
- `persisted` : l'objet doit être une classe [persisté]e(/model/classes#classe-persistée).

A l'inverse de la `target`, l'**ensemble des conditions doit être respecté**.

```yaml
decorator:
  name: BaseTechnique
  description: Héritage selon la persistance
  java:
    - extends: EntiteBase
      imports: [exemple.EntiteBase]
      when: [persisted]

    - extends: DtoBase
      imports: [exemple.DtoBase]
      when: [non-persisted]

    - implements: [Serializable]
      imports: [java.io.Serializable]
```

### `global`

Un décorateur peut également être marqué avec `global: true`, ce qui aura pour effet de le **poser automatiquement sur tous les objets ciblés par le décorateur**. Cela l'ajoute donc automatiquement dans les dépendances de tous les fichiers, à l'image des domaines. Ces décorateurs ne peuvent pas avoir de paramètres.

Cette fonctionnalité peut être utilisée à la fois pour ajouter des détails d'implémentation (interfaces implémentées par exemple) à toutes vos classes, ou ajouter des propriétés à toutes vos classes de référence par exemple.

Les décorateurs globaux sont posés avant tout décorateur local, et ne sont pas posés sur une classe qui définit un `extends` s'ils définissent un `extends` dans une implémentation également.

### Exclusion de décorateurs

La propriété `excludedDecorators` permet d'exclure un décorateur global d'une classe ou d'un endpoint. Elle peut aussi être renseignée sur un décorateur (non global) : l'exclusion s'applique alors aux classes et endpoints qui utilisent ce décorateur (y compris par l'intermédiaire d'un autre décorateur).

Par exemple :

```yaml
decorator:
  name: Audit
  description: Décorateur d'audit
  global: true
  target: [class]
---
class:
  name: SansAudit
  comment: Classe exclue de l'audit
  properties: []
  excludedDecorators: [Audit]
```

## Templating et paramètres

Comme pour les domaines et les annotations, il est possible d'utiliser du [templating](/model/templating) dans les annotations, et de définir des paramètres :

```yaml
decorator:
  name: MyDecorator
  parameters:
    - name: param1
      required: true
      comment: Premier paramètre.
    - name: param2
      defaultValue: Test
      comment: Deuxième paramètre.
  csharp:
    - implements: "I{param1}"
      imports: ["Example.{param2}"]
```

Ces paramètres pourront être passés lors de l'instanciation du décorateur :

```yaml
class:
  name: MyClass
  decorators:
    - MyDecorator:
        param1: test
        param2: hello
    - OtherDecorator
```

Tous les paramètres passés doivent être définis au préalable sur le décorateur. Les paramètres obligatoires doivent être renseignés avec le décorateur, et les paramètres non renseignés le seront avec leur `defaultValue` (qui vaut `""` si non renseignée).

Les variables et paramètres sont utilisables :

- Dans les paramètres d'annotations
- Dans les propriétés d'implémentations suivantes :
  - `implements`
  - `extends`
  - `imports`
