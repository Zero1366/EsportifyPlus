# CRUD - FriendlyMatchesController

Source : D:\A retravailler\esportify-plus-main\esportify-plus-main\backend\Controllers\FriendlyMatchesController.cs

```mermaid
flowchart TD
    U["Utilisateur"] --> I["Interface"]
    I --> C["FriendlyMatchesController"
    C --> Create["Create - POST"]
    Create --> DB[("Persistance des donnees")]
    C --> Read["Read - GET"]
    Read --> DB[("Persistance des donnees")]
    C --> Update["Update - PUT / PATCH"]
    Update --> DB[("Persistance des donnees")]
    C --> Delete["Delete - DELETE"]
    Delete --> DB[("Persistance des donnees")]
```
