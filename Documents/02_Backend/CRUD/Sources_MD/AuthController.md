# CRUD - AuthController

Source : D:\A retravailler\esportify-plus-main\esportify-plus-main\backend\Controllers\AuthController.cs

```mermaid
flowchart TD
    U["Utilisateur"] --> I["Interface"]
    I --> C["AuthController"
    C --> Create["Create - POST"]
    Create --> DB[("Persistance des donnees")]
    C --> Read["Read - GET"]
    Read --> DB[("Persistance des donnees")]
```
