# OpenAPI Generator

## Présentation

Le module de générateurs `openapi` produit une **spécification OpenAPI 3.0** (YAML) à partir des endpoints du modèle et des classes de données (DTO) associées. Elle peut être consommée par n'importe quel outil compatible OpenAPI : documentation interactive (Swagger UI, Redoc, Stoplight...), génération de clients ou de serveurs (OpenAPI Generator, NSwag, etc.), ou validation de contrats d'API.

Il est composé d'un générateur :

| Nom             | Objets ciblés | Fichiers générés                                                                                                                                                                                                                                       |
| --------------- | ------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `OpenApiSpecGen` | Endpoints     | Un ou plusieurs fichiers YAML contenant la **spécification OpenAPI** : routes, opérations, paramètres, corps de requête, réponses et schémas de composants. La granularité dépend des variables présentes dans `specFilePath`. |

Le générateur est activé par défaut et peut être désactivé via la propriété [`disable`](../configuration.md#propriétés-communes), en utilisant son **nom court** (`OpenApiSpecGen`).

## Découpage des fichiers générés

La granularité est **déduite automatiquement** des variables présentes dans le chemin configuré (`specFilePath`).

| Variables présentes                  | Mode     | Comportement                                                                        |
| ------------------------------------ | -------- | ----------------------------------------------------------------------------------- |
| `...{fileName}...`                   | `File`   | Un fichier **par fichier de modèle**. Le nom du fichier est transformé en kebab-case. |
| `...{module}...` (sans `{fileName}`) | `Module` | Un fichier **par module**. Le nom du module est transformé en kebab-case.            |
| Ni `{module}` ni `{fileName}`        | `All`    | Un **unique fichier global** contenant l'ensemble des endpoints.                     |

## Contenu de la spécification

### Paths et opérations

Chaque endpoint du modèle devient une opération (`get`, `post`, `put`, `patch`, `delete`) sur le chemin `paths` correspondant à sa route complète (préfixe d'endpoints du fichier de modèle inclus). Plusieurs opérations (de verbes différents) peuvent partager le même chemin.

- L'`operationId` est le nom de l'endpoint en camel-case (un suffixe `-kebab` est ajouté en cas de collision).
- La section `tags` regroupe les opérations par fichier de modèle d'endpoints, et la section globale `tags` liste ces fichiers.
- Le `summary` reprend la description de l'endpoint, et les `description` des paramètres et réponses reprennent les commentaires du modèle.

### Paramètres

- Les paramètres de **route** deviennent des paramètres `path` (toujours `required`), nommés comme dans la route (ex. `{comId}`).
- Les paramètres de **query** deviennent des paramètres `query`, nommés d'après la propriété du modèle en camel-case.
- Le type, la description, la contrainte `required` et la valeur par défaut éventuelle sont portés par le schéma du paramètre.

### Corps de requête

- Un paramètre de type **JSON** (`json-body`) produit un `requestBody` `application/json` (avec `required` selon la contrainte de la propriété).
- Des paramètres de type **form data** produisent un `requestBody` `multipart/form-data` dont le schéma liste chaque partie.
- La spécification OpenAPI 3.0 n'autorise pas de corps de requête sur les opérations **GET** et **HEAD** : les paramètres de corps d'un tel endpoint sont ignorés avec un avertissement. Pour **DELETE** (et les autres verbes), un corps de requête est produit si le modèle le déclare.

### Réponses

- Si l'endpoint a un `returns`, une réponse `200` est produite avec le schéma de la valeur retournée. Le type de média est déduit du domain de la propriété de retour (ex. `application/octet-stream` pour un binaire, `application/json` par défaut).
- Sinon, une réponse `204` (sans contenu) est produite.

### Schémas de composants

Les classes de données référencées par les paramètres, corps de requête et réponses sont regroupées dans `components.schemas` :

- les **compositions** et les **associations** traitées comme des classes deviennent des schéma objet référencés par `$ref` ;
- les **classes de valeurs** (enums) deviennent des schémas `string` avec la liste des valeurs possibles ;
- l'**héritage** de classes est traduit en `allOf` ;
- les **listes** (`DO_LISTE` et propriétés collection) deviennent des schémas `array` ;
- les propriétés de longueur limitée reçoivent `maxLength`, et les propriétés `readonly` reçoivent `readOnly`.

> Les types des propriétés sont récupérés via l'implémentation du domain pour le langage de la configuration : `openapi` par défaut. Les types et formats OpenAPI natifs sont supportés (`integer`, `number`, `string`, `boolean`, `int32`, `int64`, `float`, `double`, `byte`, `binary`, `date`, `date-time`, `time`, `password`, `uuid`).

## Configuration

### `infoTitle`

Titre de la spécification (`info.title`).

_Valeur par défaut_ : `{app} API`

_Templating_ : `{module}`, `{fileName}`

_Variables par tag_ : **oui**

### `infoVersion`

Version de la spécification (`info.version`).

_Valeur par défaut_ : `1.0.0`

### `specFilePath`

Chemin de génération du fichier de spécification, relatif au répertoire de génération. La finesse de génération est déduite des variables présentes : un fichier par fichier de modèle si `{fileName}` est présent, un fichier par module si `{module}` est présent, un unique fichier global sinon.

_Valeur par défaut_ : `openapi.yaml`

_Templating_ : `{module}`, `{fileName}`

_Variables par tag_ : **oui**

### Exemple

Configuration typique pour générer une spécification globale :

```yaml
openapi:
  - tags:
      - api-client
    outputDirectory: ./api
    infoTitle: "API de démonstration"
    infoVersion: "1.0.0"
```

Pour générer une spécification par module :

```yaml
openapi:
  - tags:
      - api-client
    outputDirectory: ./api
    specFilePath: "{module}.yaml"
```

Pour un découpage fin par fichier de modèle :

```yaml
openapi:
  - tags:
      - api-client
    outputDirectory: ./api
    specFilePath: "{module}/{fileName}.yaml"
```
