# Changelog OpenApi

## 5.0.0

- Ajout du module de générateur OpenAPI (`openapi`) : génération d'une spécification OpenAPI 3.0 YAML à partir des endpoints du modèle et des classes DTO associées.
  - Chemin de la spécification configurable (`specFilePath`) avec finesse par `{module}` ou `{fileName}`.
  - Paramètres (route/query/header), corps de requête JSON et multipart (ignorés avec un avertissement sur GET et HEAD, interdits par OpenAPI 3.0), réponses 200/204, schémas de composants (compositions, associations, enums), support de `allOf` pour l'héritage.
  - Mapping des types via l'implémentation `openapi` des domaines, avec support des types et formats OpenAPI natifs.
