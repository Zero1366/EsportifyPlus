# # Esportify+ — Inventaire des routes HTTP

**Document technique — relevé du code source fourni (`Esportify-Sources.xml`).**\
**Mise à jour :** 25 novembre 2026.\
**Périmètre :** contrôleurs et Razor Pages du projet `backend/`.\
**Statut :** inventaire statique ; réponses non rejouées lors de cette revue.

---

## Sommaire

- [1. Périmètre et conventions](#1-périmètre-et-conventions)
- [2. Routes des contrôleurs API](#2-routes-des-contrôleurs-api)
- [3. Routes Razor Pages](#3-routes-razor-pages)
- [4. Protections transversales](#4-protections-transversales)
- [5. Codes HTTP et lecture des résultats](#5-codes-http-et-lecture-des-résultats)
- [6. Vérification et preuves](#6-vérification-et-preuves)
- [7. Sources et limites](#7-sources-et-limites)

---

## 1. Périmètre et conventions

Cet inventaire distingue les endpoints JSON des pages HTML. Une route est identifiée par le couple méthode HTTP et chemin ; les méthodes différentes sur un même chemin sont comptées séparément.

| Méthode       | Nombre |
| ------------- | ------ |
| GET           | 21     |
| POST          | 16     |
| PUT           | 5      |
| DELETE        | 10     |
| **Total API** | **52** |

**9 contrôleurs API ; 13 pages Razor portant `@page`.** Les pages et OpenAPI ne sont pas inclus dans le total des 52 endpoints.

### Lecture des tableaux

- Le préfixe de chaque tableau est à ajouter au chemin relatif. `—` désigne le préfixe seul.
- `Public` signifie qu’aucune autorisation explicite n’est relevée sur l’action ou le contrôleur ; `Connecté` exige une identité authentifiée ; `A/P` accepte `Admin` ou `Player`.
- Les rôles ne dispensent pas des vérifications de propriété, de visibilité et de cycle de vie effectuées dans les actions ou services.
- CSRF : validation explicite par `[ValidateAntiForgeryToken]` sur les actions de modification. Les GET n’ont pas cet attribut.
- Les codes indiquent les retours applicatifs principaux : succès puis refus (après `/`). Ils n’incluent pas systématiquement les réponses transversales du pipeline.
- `{id:int}`, `{tournamentId:int}` et `{id:guid}` sont des contraintes de routage, non des valeurs littérales à envoyer.

---

## 2. Routes des contrôleurs API

### 2.1 AuthController

**Préfixe :** `/api/auth` — **4 endpoints.**

| HTTP | Chemin relatif | Action C#   | Accès    | CSRF | Codes     | Fonction                                            |
| ---- | -------------- | ----------- | -------- | ---- | --------- | --------------------------------------------------- |
| POST | `/Login`       | `Login`     | Public   | Oui  | 200 / 401 | Connexion et cookie Identity.                       |
| POST | `/logout`      | `Logout`    | Connecté | Oui  | 200       | Déconnexion et suppression du cookie.               |
| GET  | `/me`          | `Me`        | Connecté | Non  | 200 / 401 | Profil courant et rôles ; contrôle du verrouillage. |
| GET  | `/admin-test`  | `AdminTest` | Admin    | Non  | 200       | Vérification de l’accès administrateur.             |

### 2.2 AuthRegistrationController

**Préfixe :** `/api/auth` — **2 endpoints.**

| HTTP | Chemin relatif         | Action C#            | Accès  | CSRF | Codes     | Fonction                                           |
| ---- | ---------------------- | -------------------- | ------ | ---- | --------- | -------------------------------------------------- |
| POST | `/register`            | `Register`           | Public | Oui  | 201 / 400 | Création de compte ; confirmation par e-mail.      |
| POST | `/resend-confirmation` | `ResendConfirmation` | Public | Oui  | 202 / 400 | Demande de renvoi du courriel ; réponse générique. |

### 2.3 SecurityController

**Préfixe :** `/api/security` — **1 endpoint.**

| HTTP | Chemin relatif | Action C#      | Accès  | CSRF | Codes | Fonction                         |
| ---- | -------------- | -------------- | ------ | ---- | ----- | -------------------------------- |
| GET  | `/csrf`        | `GetCsrfToken` | Public | Non  | 200   | Délivrance du jeton antiforgery. |

### 2.4 TournamentsController

**Préfixe :** `/api/tournaments` — **10 endpoints.**

| HTTP   | Chemin relatif         | Action C#             | Accès | CSRF | Codes                         | Fonction                                                                     |
| ------ | ---------------------- | --------------------- | ----- | ---- | ----------------------------- | ---------------------------------------------------------------------------- |
| POST   | —                      | `Create`              | A/P   | Oui  | 201 / 400, 401, 403           | Créer un tournoi ; simulation réservée à Admin.                              |
| POST   | `/demo-immediate`      | `CreateImmediateDemo` | Admin | Oui  | 201 / 401, 503                | Créer et exécuter une démonstration immédiate.                               |
| POST   | `/demo-quick`          | `CreateQuickDemo`     | Admin | Oui  | 201 / 401                     | Créer une démonstration rapide.                                              |
| GET    | —                      | `GetAll`              | A/P   | Non  | 200 / 400                     | Lister les tournois accessibles ; pagination page, pageSize.                 |
| GET    | `/{id:int}`            | `GetById`             | A/P   | Non  | 200 / 404                     | Consulter un tournoi accessible.                                             |
| PUT    | `/{id:int}`            | `Update`              | A/P   | Oui  | 200 / 400, 401, 403, 404, 409 | Modifier un tournoi selon les droits et le cycle de vie.                     |
| PUT    | `/{id:int}/visibility` | `SetVisibility`       | A/P   | Oui  | 200 / 400, 401, 403, 404      | Modifier la visibilité (Admin ou propriétaire).                              |
| DELETE | `/{id:int}`            | `Delete`              | A/P   | Oui  | 204 / 401, 403, 404, 409, 429 | Supprimer un tournoi non verrouillé ; contrôle des inscriptions et du quota. |
| DELETE | `/{id:int}/archive`    | `DeleteArchived`      | A/P   | Oui  | 204 / 401, 403, 404, 409, 429 | Supprimer une archive terminée selon les droits.                             |
| POST   | `/{id:int}/complete`   | `Complete`            | A/P   | Oui  | 200 / 400, 401, 403, 404, 409 | Clôturer un tournoi classique avec résultats validés.                        |

### 2.5 TournamentRegistrationsController

**Préfixe :** `/api/tournaments/{tournamentId:int}/registrations` — **4 endpoints.**

| HTTP   | Chemin relatif | Action C#    | Accès  | CSRF | Codes               | Fonction                                               |
| ------ | -------------- | ------------ | ------ | ---- | ------------------- | ------------------------------------------------------ |
| POST   | —              | `Register`   | Player | Oui  | 201 / 401, 404, 409 | Inscription réelle ; verrou, doublon, capacité, délai. |
| DELETE | —              | `Unregister` | Player | Oui  | 204 / 401, 404, 409 | Retirer sa propre inscription avant verrouillage.      |
| GET    | `/count`       | `GetCount`   | A/P    | Non  | 200 / 404           | Nombre d’inscriptions selon visibilité.                |
| GET    | `/mine`        | `GetMine`    | Player | Non  | 200 / 401, 404      | Consulter sa propre inscription.                       |

### 2.6 FriendlyMatchesController

**Préfixe :** `/api/friendly-matches` — **9 endpoints.**

| HTTP   | Chemin relatif                 | Action C#             | Accès  | CSRF | Codes                         | Fonction                                              |
| ------ | ------------------------------ | --------------------- | ------ | ---- | ----------------------------- | ----------------------------------------------------- |
| GET    | —                              | `GetAll`              | A/P    | Non  | 200                           | Lister les matchs amicaux.                            |
| GET    | `/{id:int}`                    | `GetById`             | A/P    | Non  | 200 / 404                     | Consulter un match.                                   |
| POST   | —                              | `Create`              | Player | Oui  | 201 / 400, 401                | Créer un match et inscrire son créateur.              |
| PUT    | `/{id:int}`                    | `Update`              | Player | Oui  | 204 / 400, 401, 403, 404, 409 | Modifier son match avant verrouillage.                |
| DELETE | `/{id:int}`                    | `Delete`              | Player | Oui  | 204 / 401, 403, 404, 409      | Supprimer son match avant verrouillage.               |
| POST   | `/{id:int}/join`               | `Join`                | Player | Oui  | 201 / 401, 404, 409           | Rejoindre un match ; délai, doublon, capacité.        |
| DELETE | `/{id:int}/leave`              | `Leave`               | Player | Oui  | 204 / 401, 404, 409           | Quitter un match ; créateur exclu de cette opération. |
| GET    | `/{id:int}/participants/count` | `GetParticipantCount` | A/P    | Non  | 200 / 404                     | Compter les participants.                             |
| GET    | `/{id:int}/participants/mine`  | `GetMyParticipation`  | Player | Non  | 200 / 401, 404                | Consulter sa participation.                           |

### 2.7 CommunityEventsController

**Préfixe :** `/api/community-events` — **11 endpoints.**

| HTTP   | Chemin relatif                | Action C#            | Accès  | CSRF | Codes                         | Fonction                                              |
| ------ | ----------------------------- | -------------------- | ------ | ---- | ----------------------------- | ----------------------------------------------------- |
| GET    | —                             | `GetAll`             | A/P    | Non  | 200                           | Lister les événements accessibles ; filter, status.   |
| GET    | `/{id:int}`                   | `GetById`            | A/P    | Non  | 200 / 404                     | Consulter un événement accessible.                    |
| POST   | —                             | `Create`             | A/P    | Oui  | 201 / 400, 401                | Créer un événement ; validation selon le rôle.        |
| PUT    | `/{id:int}`                   | `Update`             | A/P    | Oui  | 204 / 400, 401, 403, 404, 409 | Modifier selon droits, dates et règles de simulation. |
| PUT    | `/{id:int}/visibility`        | `SetVisibility`      | A/P    | Oui  | 200 / 400, 401, 403, 404      | Modifier la visibilité (Admin ou créateur).           |
| DELETE | `/{id:int}`                   | `Delete`             | A/P    | Oui  | 204 / 401, 403, 404, 409, 429 | Supprimer avant verrouillage ; quota et participants. |
| DELETE | `/{id:int}/archive`           | `DeleteArchived`     | A/P    | Oui  | 204 / 401, 403, 404, 409, 429 | Supprimer un événement archivé selon les droits.      |
| GET    | `/{id:int}/participants`      | `GetParticipants`    | A/P    | Non  | 200 / 401, 404                | Compter les participants réels.                       |
| GET    | `/{id:int}/participants/mine` | `GetMyParticipation` | Player | Non  | 200 / 401, 404                | Consulter sa participation.                           |
| POST   | `/{id:int}/participants`      | `Register`           | Player | Oui  | 201 / 401, 404, 409           | Participer à un événement communautaire.              |
| DELETE | `/{id:int}/participants`      | `Unregister`         | Player | Oui  | 204 / 401, 404, 409           | Retirer sa participation selon le cycle de vie.       |

### 2.8 AdminController

**Préfixe :** `/api/admin` — **8 endpoints.**

| HTTP   | Chemin relatif           | Action C#        | Accès | CSRF | Codes               | Fonction                                                    |
| ------ | ------------------------ | ---------------- | ----- | ---- | ------------------- | ----------------------------------------------------------- |
| GET    | `/users`                 | `GetUsers`       | Admin | Non  | 200 / 409           | Lister les comptes ; limite de la liste non paginée.        |
| GET    | `/users/paged`           | `GetPagedUsers`  | Admin | Non  | 200 / 400           | Rechercher et paginer les comptes (search, page, pageSize). |
| GET    | `/users/{id}`            | `GetUser`        | Admin | Non  | 200 / 400, 404      | Consulter un compte.                                        |
| POST   | `/users/{id}/suspend`    | `SuspendUser`    | Admin | Oui  | 200 / 400, 404, 409 | Suspendre un compte selon les protections administratives.  |
| POST   | `/users/{id}/reactivate` | `ReactivateUser` | Admin | Oui  | 200 / 400, 404, 409 | Réactiver un compte suspendu.                               |
| DELETE | `/users/{id}`            | `DeleteUser`     | Admin | Oui  | 204 / 400, 404, 409 | Supprimer un compte selon les protections et dépendances.   |
| GET    | `/players`               | `GetPlayers`     | Admin | Non  | 200                 | Lister les joueurs.                                         |
| GET    | `/players/{id}`          | `GetPlayer`      | Admin | Non  | 200 / 400, 404      | Consulter un joueur.                                        |

### 2.9 ProjectNotesController

**Préfixe :** `/api/project-notes` — **3 endpoints.**

| HTTP   | Chemin relatif | Action C# | Accès | CSRF | Codes          | Fonction                                                      |
| ------ | -------------- | --------- | ----- | ---- | -------------- | ------------------------------------------------------------- |
| GET    | —              | `GetAll`  | Admin | Non  | 200            | Lister les notes internes LiteDB.                             |
| POST   | —              | `Create`  | Admin | Oui  | 201 / 400      | Créer une note (titre 100, contenu 5 000 caractères maximum). |
| DELETE | `/{id:guid}`   | `Delete`  | Admin | Oui  | 204 / 400, 404 | Supprimer une note par GUID.                                  |

---

## 3. Routes Razor Pages

Les routes ci-dessous sont dérivées des directives `@page` et des gestionnaires `OnGet` / `OnPost` relevés. Les méthodes indiquées correspondent aux parcours fonctionnels, et non à une liste exhaustive des méthodes acceptées par le moteur.

| Route                      | Parcours                       | Accès    | Fonction                                   |
| -------------------------- | ------------------------------ | -------- | ------------------------------------------ |
| `/` (Index)                | GET                            | Public   | Accueil.                                   |
| `/a-propos`                | GET                            | Public   | Présentation.                              |
| `/AccesRefuse`             | GET                            | Public   | Page de refus.                             |
| `/Connexion`               | GET / POST                     | Public   | Connexion.                                 |
| `/Inscription`             | GET / POST                     | Public   | Création du compte.                        |
| `/ConfirmerEmail`          | GET / POST (`handler=Confirm`) | Public   | Confirmation du courriel.                  |
| `/RenvoyerConfirmation`    | GET / POST                     | Public   | Renvoi du courriel.                        |
| `/MotDePasseOublie`        | GET / POST                     | Public   | Demande de réinitialisation.               |
| `/ReinitialiserMotDePasse` | GET / POST                     | Public   | Réinitialisation du mot de passe.          |
| `/Deconnexion`             | POST                           | Connecté | Déconnexion.                               |
| `/Tournois`                | GET                            | A/P      | Liste des compétitions.                    |
| `/Evenements/{filter?}`    | GET                            | A/P      | Liste des événements et filtre facultatif. |
| `/Administration`          | GET                            | Admin    | Administration.                            |

Les formulaires Razor bénéficient de la protection antiforgery du framework. Les opérations déclenchées par JavaScript vers les contrôleurs sont recensées en section 2.

---

## 4. Protections transversales

### 4.1 Authentification, autorisation et CSRF

`Program.cs` configure Identity, le cookie applicatif sécurisé et le jeton `X-CSRF-TOKEN`. Les refus avant l’action peuvent produire 400 (validation ou antiforgery), 401 (absence d’authentification) ou 403 (droits insuffisants), selon le contexte. Les chemins de redirection des cookies sont `/Connexion` et `/AccesRefuse`. Le comportement exact de challenge et de refus doit être vérifié par des requêtes réelles ; il ne faut pas assimiler les redirections des pages aux réponses de l’API.

### 4.2 Limitation des requêtes

| Politique                | Limite de POST par IP       | Application                      |
| ------------------------ | --------------------------- | -------------------------------- |
| `Login`                  | 10 / 5 min (500 en Testing) | API Login et page Connexion      |
| `register`               | 5 / 10 min                  | API register et page Inscription |
| `resend-confirmation`    | 5 / 10 min                  | API et page de renvoi            |
| `password-reset-request` | 5 / 10 min                  | Page MotDePasseOublie            |
| `password-reset-confirm` | 10 / 10 min                 | Page ReinitialiserMotDePasse     |

Le dépassement produit 429. Les politiques sont partitionnées par IP et nom de politique, sans file d’attente ; les méthodes autres que POST ne sont pas limitées par ces politiques.

### 4.3 Quota métier de suppression

`DeletionQuotaService` limite les suppressions réussies de tournois et événements par les joueurs à trois par minute, cumulées entre les deux domaines. Admin est exempté. Les actions concernées renvoient 429 avec `Retry-After` lorsque le quota est atteint. Cette règle est distincte du rate limiter HTTP.

### 4.4 Autres routes techniques

`MapOpenApi()` est activé uniquement en développement (`/openapi/v1.json` selon la convention par défaut du framework). Les fichiers statiques sont servis par le middleware ; ils ne constituent pas des endpoints métier.

---

## 5. Codes HTTP et lecture des résultats

| Code | Sens dans ce projet                                                     |
| ---- | ----------------------------------------------------------------------- |
| 200  | Consultation ou opération réussie avec réponse.                         |
| 201  | Ressource ou participation créée.                                       |
| 202  | Demande de renvoi de confirmation acceptée, sans garantie de livraison. |
| 204  | Opération réussie sans corps de réponse.                                |
| 400  | Données invalides, validation du modèle ou antiforgery.                 |
| 401  | Identité absente, invalide ou refusée.                                  |
| 403  | Droits insuffisants.                                                    |
| 404  | Ressource absente ou non accessible ; route non reconnue.               |
| 405  | Méthode HTTP non prise en charge pour une route.                        |
| 409  | Conflit métier, état incompatible, doublon ou dépendance.               |
| 429  | Limitation des requêtes ou quota métier.                                |
| 500  | Exception non gérée (réponse générique hors développement).             |
| 503  | Démonstration immédiate indisponible dans le cas traité.                |

---

## 6. Vérification et preuves

| Contrôle                                             | État                                           |
| ---------------------------------------------------- | ---------------------------------------------- |
| Préfixes et attributs HTTP des 52 actions            | Relevés et comparés au code source.            |
| Rôles, antiforgery et politiques                     | Relevés statiquement.                          |
| Retours principaux des actions et branches métier    | Relevé statique ; pas une garantie exhaustive. |
| Routage réel, réponses HTTP, cookies et redirections | Non rejoués pendant cette revue.               |

Les preuves d’exécution peuvent être rattachées au dossier de tests existant : requêtes anonymes et authentifiées, rôle insuffisant, jeton CSRF absent, inscription réussie puis doublon, et suppression soumise au quota. Aucune capture supplémentaire n’est nécessaire pour établir le relevé statique lui-même.

---

## 7. Sources et limites

- `Esportify-Sources.xml` : fichiers `backend/Controllers/*Controller.cs`, `backend/Program.cs`, `backend/Pages/*.cshtml` et `*.cshtml.cs`, services métier concernés.
- `docs.zip` : `docs/01_CSharp/02_Controllers/Esportify.Api.xml` (documentation XML native complémentaire).
- `Architecture_backend.md` : cartographie des composants.

Le code source prévaut sur les commentaires générés. Cet inventaire ne constitue ni un export OpenAPI exécuté ni une preuve d’absence de vulnérabilité. Les réponses automatiques du framework et les exceptions techniques ne sont pas exhaustivement énumérées dans les tableaux par action.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
