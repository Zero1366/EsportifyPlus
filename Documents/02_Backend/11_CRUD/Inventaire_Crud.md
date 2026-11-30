# Esportify+ — Inventaire des opérations CRUD

**Document technique — sources :** `Esportify-Sources.xml` et `Inventaire_Routes_HTTP.md`.\
**Mise à jour :** 25 novembre 2026.\
**Périmètre :** neuf contrôleurs API, avec rappel des parcours Razor Pages et des stockages.\
**Statut :** revue statique ; aucune requête ni modification de données exécutée pendant cette revue.

---

## Sommaire

- [1. Présentation et conventions](#1-présentation-et-conventions)
- [2. Synthèse des opérations](#2-synthèse-des-opérations)
- [3. Inventaire par contrôleur](#3-inventaire-par-contrôleur)
- [4. Règles métier et sécurité](#4-règles-métier-et-sécurité)
- [5. Persistance et intégrité](#5-persistance-et-intégrité)
- [6. Parcours Razor et traitements automatiques](#6-parcours-razor-et-traitements-automatiques)
- [7. Diagramme et preuves](#7-diagramme-et-preuves)
- [8. Vérification et limites](#8-vérification-et-limites)

---

## 1. Présentation et conventions

CRUD désigne les quatre opérations élémentaires sur des données persistantes. La classification ci-dessous décrit l'intention principale des actions, non leur verbe HTTP ni le nombre de requêtes SQL exécutées.

| Code | Opération          | Exemple Esportify+                 |
| ---- | ------------------ | ---------------------------------- |
| C    | Create — créer     | Inscription à un tournoi           |
| R    | Read — consulter   | Liste des compétitions             |
| U    | Update — modifier  | Visibilité ou clôture d'un tournoi |
| D    | Delete — supprimer | Désinscription                     |
| H    | Hors CRUD métier   | Connexion, déconnexion, jeton CSRF |

Une action POST peut modifier une ressource existante (suspension, clôture) ; un GET technique n'est pas nécessairement une lecture de données métier. Les effets secondaires Identity, tels que les compteurs d'échecs de connexion, ne sont pas comptés comme des endpoints CRUD distincts.

`A/P` signifie Admin ou Player, `Connecté` signifie authentifié et `Public` indique l'absence d'exigence d'authentification explicite. Les rôles sont nécessaires mais ne suffisent pas : les contrôles métier restent applicables.

## 2. Synthèse des opérations

| Contrôleur                          | C   | R   | U   | D   | H   | Total  |
| ----------------------------------- | --- | --- | --- | --- | --- | ------ |
| `AuthController`                    | 0   | 1   | 0   | 0   | 3   | 4      |
| `AuthRegistrationController`        | 1   | 0   | 0   | 0   | 1   | 2      |
| `SecurityController`                | 0   | 0   | 0   | 0   | 1   | 1      |
| `TournamentsController`             | 3   | 2   | 3   | 2   | 0   | 10     |
| `TournamentRegistrationsController` | 1   | 2   | 0   | 1   | 0   | 4      |
| `FriendlyMatchesController`         | 2   | 4   | 1   | 2   | 0   | 9      |
| `CommunityEventsController`         | 2   | 4   | 2   | 3   | 0   | 11     |
| `AdminController`                   | 0   | 5   | 2   | 1   | 0   | 8      |
| `ProjectNotesController`            | 1   | 1   | 0   | 1   | 0   | 3      |
| **Total**                           | 10  | 19  | 8   | 10  | 5   | **52** |

Les 47 actions classées CRUD et les 5 actions techniques couvrent les 52 endpoints des neuf contrôleurs. Les routes et codes HTTP détaillés figurent dans `Inventaire_Routes_HTTP.md`.

---

## 3. Inventaire par contrôleur

### 3.1 AuthController

**Source :** `backend/Controllers/AuthController.cs`\
**Préfixe API :** `/api/auth`

| CRUD | Action C#   | Accès    | Fonction principale                                 |
| ---- | ----------- | -------- | --------------------------------------------------- |
| H    | `Login`     | Public   | Connexion et cookie Identity.                       |
| H    | `Logout`    | Connecté | Déconnexion et suppression du cookie.               |
| R    | `Me`        | Connecté | Profil courant et rôles ; contrôle du verrouillage. |
| H    | `AdminTest` | Admin    | Vérification de l’accès administrateur.             |

### 3.2 AuthRegistrationController

**Source :** `backend/Controllers/AuthRegistrationController.cs`\
**Préfixe API :** `/api/auth`

| CRUD | Action C#            | Accès  | Fonction principale                                |
| ---- | -------------------- | ------ | -------------------------------------------------- |
| C    | `Register`           | Public | Création de compte ; confirmation par e-mail.      |
| H    | `ResendConfirmation` | Public | Demande de renvoi du courriel ; réponse générique. |

### 3.3 SecurityController

**Source :** `backend/Controllers/SecurityController.cs`\
**Préfixe API :** `/api/security`

| CRUD | Action C#      | Accès  | Fonction principale              |
| ---- | -------------- | ------ | -------------------------------- |
| H    | `GetCsrfToken` | Public | Délivrance du jeton antiforgery. |

### 3.4 TournamentsController

**Source :** `backend/Controllers/TournamentsController.cs`\
**Préfixe API :** `/api/tournaments`

| CRUD | Action C#             | Accès | Fonction principale                                                          |
| ---- | --------------------- | ----- | ---------------------------------------------------------------------------- |
| C    | `Create`              | A/P   | Créer un tournoi ; simulation réservée à Admin.                              |
| C    | `CreateImmediateDemo` | Admin | Créer et exécuter une démonstration immédiate.                               |
| C    | `CreateQuickDemo`     | Admin | Créer une démonstration rapide.                                              |
| R    | `GetAll`              | A/P   | Lister les tournois accessibles ; pagination page, pageSize.                 |
| R    | `GetById`             | A/P   | Consulter un tournoi accessible.                                             |
| U    | `Update`              | A/P   | Modifier un tournoi selon les droits et le cycle de vie.                     |
| U    | `SetVisibility`       | A/P   | Modifier la visibilité (Admin ou propriétaire).                              |
| D    | `Delete`              | A/P   | Supprimer un tournoi non verrouillé ; contrôle des inscriptions et du quota. |
| D    | `DeleteArchived`      | A/P   | Supprimer une archive terminée selon les droits.                             |
| U    | `Complete`            | A/P   | Clôturer un tournoi classique avec résultats validés.                        |

### 3.5 TournamentRegistrationsController

**Source :** `backend/Controllers/TournamentRegistrationsController.cs`\
**Préfixe API :** `/api/tournaments/{tournamentId:int}/registrations`

| CRUD | Action C#    | Accès  | Fonction principale                                    |
| ---- | ------------ | ------ | ------------------------------------------------------ |
| C    | `Register`   | Player | Inscription réelle ; verrou, doublon, capacité, délai. |
| D    | `Unregister` | Player | Retirer sa propre inscription avant verrouillage.      |
| R    | `GetCount`   | A/P    | Nombre d’inscriptions selon visibilité.                |
| R    | `GetMine`    | Player | Consulter sa propre inscription.                       |

### 3.6 FriendlyMatchesController

**Source :** `backend/Controllers/FriendlyMatchesController.cs`\
**Préfixe API :** `/api/friendly-matches`

| CRUD | Action C#             | Accès  | Fonction principale                                   |
| ---- | --------------------- | ------ | ----------------------------------------------------- |
| R    | `GetAll`              | A/P    | Lister les matchs amicaux.                            |
| R    | `GetById`             | A/P    | Consulter un match.                                   |
| C    | `Create`              | Player | Créer un match et inscrire son créateur.              |
| U    | `Update`              | Player | Modifier son match avant verrouillage.                |
| D    | `Delete`              | Player | Supprimer son match avant verrouillage.               |
| C    | `Join`                | Player | Rejoindre un match ; délai, doublon, capacité.        |
| D    | `Leave`               | Player | Quitter un match ; créateur exclu de cette opération. |
| R    | `GetParticipantCount` | A/P    | Compter les participants.                             |
| R    | `GetMyParticipation`  | Player | Consulter sa participation.                           |

### 3.7 CommunityEventsController

**Source :** `backend/Controllers/CommunityEventsController.cs`\
**Préfixe API :** `/api/community-events`

| CRUD | Action C#            | Accès  | Fonction principale                                   |
| ---- | -------------------- | ------ | ----------------------------------------------------- |
| R    | `GetAll`             | A/P    | Lister les événements accessibles ; filter, status.   |
| R    | `GetById`            | A/P    | Consulter un événement accessible.                    |
| C    | `Create`             | A/P    | Créer un événement ; validation selon le rôle.        |
| U    | `Update`             | A/P    | Modifier selon droits, dates et règles de simulation. |
| U    | `SetVisibility`      | A/P    | Modifier la visibilité (Admin ou créateur).           |
| D    | `Delete`             | A/P    | Supprimer avant verrouillage ; quota et participants. |
| D    | `DeleteArchived`     | A/P    | Supprimer un événement archivé selon les droits.      |
| R    | `GetParticipants`    | A/P    | Compter les participants réels.                       |
| R    | `GetMyParticipation` | Player | Consulter sa participation.                           |
| C    | `Register`           | Player | Participer à un événement communautaire.              |
| D    | `Unregister`         | Player | Retirer sa participation selon le cycle de vie.       |

### 3.8 AdminController

**Source :** `backend/Controllers/AdminController.cs`\
**Préfixe API :** `/api/admin`

| CRUD | Action C#        | Accès | Fonction principale                                         |
| ---- | ---------------- | ----- | ----------------------------------------------------------- |
| R    | `GetUsers`       | Admin | Lister les comptes ; limite de la liste non paginée.        |
| R    | `GetPagedUsers`  | Admin | Rechercher et paginer les comptes (search, page, pageSize). |
| R    | `GetUser`        | Admin | Consulter un compte.                                        |
| U    | `SuspendUser`    | Admin | Suspendre un compte selon les protections administratives.  |
| U    | `ReactivateUser` | Admin | Réactiver un compte suspendu.                               |
| D    | `DeleteUser`     | Admin | Supprimer un compte selon les protections et dépendances.   |
| R    | `GetPlayers`     | Admin | Lister les joueurs.                                         |
| R    | `GetPlayer`      | Admin | Consulter un joueur.                                        |

### 3.9 ProjectNotesController

**Source :** `backend/Controllers/ProjectNotesController.cs`\
**Préfixe API :** `/api/project-notes`

| CRUD | Action C# | Accès | Fonction principale                                           |
| ---- | --------- | ----- | ------------------------------------------------------------- |
| R    | `GetAll`  | Admin | Lister les notes internes LiteDB.                             |
| C    | `Create`  | Admin | Créer une note (titre 100, contenu 5 000 caractères maximum). |
| D    | `Delete`  | Admin | Supprimer une note par GUID.                                  |

---

## 4. Règles métier et sécurité

| Domaine                   | Contrôles principaux                                                                                                                      |
| ------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------- |
| Comptes                   | Identity, confirmation du courriel, vérification des rôles, verrouillage et protections administratives.                                  |
| Tournois                  | Propriété, visibilité, capacité, dates UTC, cycle de vie, simulation réservée aux administrateurs.                                        |
| Inscriptions aux tournois | Tournoi accessible, non simulé, non terminé, délai de cinq minutes, absence de doublon et capacité disponible.                            |
| Matchs amicaux            | Créateur inscrit automatiquement ; modification et suppression selon propriété et délai ; départ du créateur interdit par l'action Leave. |
| Événements                | Catégorie, dates, droits, visibilité, cycle de vie, participation personnelle et règles de simulation.                                    |
| Notes                     | Administration uniquement ; titre limité à 100 caractères et contenu à 5 000 caractères.                                                  |

Les actions d'écriture API utilisent la validation antiforgery selon les déclarations des contrôleurs ; le cookie Identity et les autorisations sont configurés dans `Program.cs`. Les contrôles de propriété et de visibilité sont appliqués côté serveur, indépendamment des boutons affichés. Les limites HTTP de connexion et d'inscription sont distinctes du quota métier de suppression.

### 4.1 Quota de suppression

`DeletionQuotaService`, enregistré comme singleton dans `Program.cs`, partage un compteur entre les suppressions de tournois et d'événements soumises au quota. Il autorise trois suppressions réussies par utilisateur Player dans une fenêtre glissante de 60 secondes ; Admin est exempté. Un verrou `SemaphoreSlim` par utilisateur sérialise le contrôle et l'enregistrement des réussites. Les horodatages sont en UTC ; les réussites âgées de 60 secondes ou plus sont retirées du compteur. Lorsque le quota est atteint, les contrôleurs concernés renvoient HTTP 429 avec l'en-tête `Retry-After` en secondes. Seules les suppressions réussies sont comptabilisées.

Le compteur est conservé en mémoire dans un `ConcurrentDictionary` : il est propre à une instance applicative et perdu au redémarrage. Un déploiement multi-instance nécessiterait un stockage partagé, par exemple PostgreSQL ou Redis, et une coordination des accès. Ce mécanisme distribué n'est pas implémenté.

La suppression d'une archive désigne la suppression d'une compétition terminée, et non la création d'une archive externe. La fermeture d'un tournoi est une mise à jour, même lorsqu'elle est déclenchée par POST.

## 5. Persistance et intégrité

| Ressource                             | Stockage         | Accès principal                                               |
| ------------------------------------- | ---------------- | ------------------------------------------------------------- |
| Comptes et rôles                      | PostgreSQL       | ASP.NET Core Identity et EF Core                              |
| Tournois, matchs, événements          | PostgreSQL       | `AppDbContext`, services métier et contrôleurs selon l'action |
| Inscriptions et participations        | PostgreSQL       | Services de participation et EF Core                          |
| Activités communautaires et résultats | PostgreSQL       | Services métier et simulation                                 |
| Notes internes                        | LiteDB           | `ProjectNotesService`                                         |
| Jeton CSRF                            | Hors CRUD métier | ASP.NET Core Antiforgery                                      |

### 5.1 Exemple : inscription à un tournoi

`TournamentRegistrationService.RegisterAsync` utilise une transaction relationnelle ReadCommitted et verrouille le tournoi par `SELECT ... FOR UPDATE`. Après les vérifications de visibilité, de simulation, du délai, des doublons et de la capacité, le service ajoute l'inscription, appelle `SaveChangesAsync` et valide la transaction. Un refus ne doit pas créer d'inscription. L'index unique du couple joueur-tournoi complète les contrôles applicatifs.

### 5.2 Intégrité des données

Le modèle EF Core définit des clés primaires, relations, contraintes et index. Les relations et comportements de suppression doivent être lus dans `AppDbContext.cs` et le dictionnaire des données : une suppression ne se réduit pas toujours à une ligne isolée. Les notes LiteDB n'utilisent pas les migrations EF Core. Aucun endpoint de modification de note n'est recensé ; il ne faut pas inventer un CRUD complet pour cette ressource.

## 6. Parcours Razor et traitements automatiques

L'API ne représente pas toutes les écritures possibles. Les pages Razor prennent également en charge la création du compte, la confirmation du courriel et la réinitialisation du mot de passe. Ces parcours utilisent Identity et les services associés ; ils ne sont pas inclus dans les 52 actions API. Les services hébergés de simulation peuvent modifier les compétitions et générer des résultats ou activités sans requête utilisateur directe. Les opérations internes ne sont pas comptées comme des routes supplémentaires.

## 7. Diagramme et preuves

Le diagramme global regroupe les neuf contrôleurs et leurs domaines fonctionnels. Il constitue une synthèse des responsabilités, pas un graphe exhaustif des appels C#.

| Fichier associé        | Utilité                                            |
| ---------------------- | -------------------------------------------------- |
| `Crud.png`             | Diagramme général des neuf contrôleurs.            |
| `OpenMermaid_CRUD.png` | Capture de l’éditeur OpenMermaid et de son aperçu. |

La capture OpenMermaid atteste la manipulation de l'outil et la génération du diagramme ; elle ne constitue pas un test fonctionnel de l'API. Les anciens diagrammes individuels et leur index sont remplacés par cette synthèse et le présent inventaire.

## 8. Vérification et limites

| Contrôle                                   | Statut                                                              |
| ------------------------------------------ | ------------------------------------------------------------------- |
| Neuf contrôleurs présents dans l'export C# | Vérifié                                                             |
| 52 actions et noms de méthodes             | Comparés aux déclarations HTTP du code et à l'inventaire des routes |
| Classification CRUD                        | Classification fonctionnelle des actions recensées                  |
| Résultats HTTP et parcours réels           | Non rejoués pendant cette revue                                     |
| Autorisations et règles métier             | Relevé documentaire ; pas de nouvelle campagne de tests             |
| Diagramme                                  | Rendu OpenMermaid observé ; synthèse non exhaustive des dépendances |

**Sources :** `backend/Controllers/` (neuf fichiers Controller), `backend/Data/AppDbContext.cs`, `backend/Program.cs`, `backend/Services/` (notamment `DeletionQuotaService.cs`), `backend/Pages/` et `Inventaire_Routes_HTTP.md`. Voir également `Dictionnaire_Donnees.md`, `PostgreSQL_Migrations.md` et `Sauvegarde_Restauration.md` pour le modèle et sa maintenance.

La classification porte sur les actions principales et ne recense pas individuellement toutes les écritures secondaires, les requêtes SQL, les tâches de fond ou les opérations internes d'Identity. Aucune modification du code, des données ou du diagramme n'a été réalisée pour cet inventaire.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
