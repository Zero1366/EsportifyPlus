# CRUD - ProjectNotesController

Source : D:\A retravailler\esportify-plus-main\esportify-plus-main\backend\Controllers\ProjectNotesController.cs

```mermaid
flowchart TD
    U["Utilisateur"] --> I["Interface"]
    I --> C["ProjectNotesController"
    C --> Create["Create - POST"]
    Create --> DB[("Persistance des donnees")]
    C --> Read["Read - GET"]
    Read --> DB[("Persistance des donnees")]
    C --> Delete["Delete - DELETE"]
    Delete --> DB[("Persistance des donnees")]
```
