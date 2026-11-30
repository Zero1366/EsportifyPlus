# Esportify+ — Architecture back-end

**Document technique — état du code source : archive `EsportifyPlus-main (2).zip`, 24 novembre 2026**\
**Mise à jour documentaire :** 26 novembre 2026.\
**Périmètre audité :** `backend/` exclusivement.\
**Statut :** architecture constatée dans les sources ; exécution et déploiement non vérifiés lors de cette revue.

---

## Sommaire

- [1. Vue d’ensemble](#1-vue-densemble)
- [2. Composants et responsabilités](#2-composants-et-responsabilités)
- [3. Stockage et circulation des données](#3-stockage-et-circulation-des-données)
- [4. Interface serveur et API](#4-interface-serveur-et-api)
- [5. Sécurité — éléments constatés](#5-sécurité--éléments-constatés)
- [6. Services métier et traitements automatiques](#6-services-métier-et-traitements-automatiques)
- [7. Initialisation et exploitation](#7-initialisation-et-exploitation)
- [8. Cheminement type d’une opération](#8-cheminement-type-dune-opération)
- [9. Organisation de la documentation](#9-organisation-de-la-documentation)
- [10. Traçabilité et limites](#10-traçabilité-et-limites)

---

## 1. Vue d’ensemble

Esportify+ est une application web **ASP.NET Core 10** (`Esportify.Api.csproj`, cible `net10.0`) organisée en une application serveur unique. Le même hôte sert les **Razor Pages**, les fichiers statiques et les **contrôleurs HTTP JSON**. Le back-end implémente les fonctions liées aux comptes, aux tournois, aux matchs amicaux, aux événements communautaires, aux inscriptions, à l’administration et aux notes internes.

Le découpage est **logique**, et non une architecture de microservices : les couches de présentation, de traitement métier et de persistance coexistent dans le projet `backend/`. L’injection de dépendances native d’ASP.NET Core assure les relations entre contrôleurs/pages et services.

> **À distinguer :** le schéma décrit les dépendances présentes dans les sources, pas une mesure de disponibilité ni une preuve de fonctionnement en production.

### Lecture du schéma d’architecture

*Figure 1 — Architecture logique : client HTTPS, application ASP.NET Core 10, persistance et messagerie.*

Le diagramme représente les composants internes et les systèmes de stockage ou de communication. Le navigateur communique en HTTPS avec le pipeline HTTP ; les services hébergés fonctionnent en arrière-plan, hors de ce pipeline.

| Convention graphique | Signification                                                    |
| -------------------- | ---------------------------------------------------------------- |
| Trait continu fin    | Dépendance logicielle ou accès local.                            |
| Trait continu épais  | Communication réseau (HTTPS, PostgreSQL, SMTP).                  |
| Trait pointillé      | Accès direct à `AppDbContext` depuis les composants représentés. |
| Rectangle            | Composant logiciel.                                              |
| Cylindre             | Stockage de données.                                             |

Les flèches décrivent des dépendances possibles, et non un parcours obligatoire pour chaque requête. Le diagramme est une vue synthétique : par exemple, la page Administration utilise également `ProjectNotesService`, même si cette relation n’y est pas dessinée.

---

## 2. Composants et responsabilités

| Composant                         | Emplacement vérifié                                      | Fonction                                                                                                                              |
| --------------------------------- | -------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------- |
| Composition et pipeline           | `Program.cs`                                             | Configuration de l’hôte, services, Identity, sécurité, routage, démarrage.                                                            |
| Interfaces rendues par le serveur | `Pages/*.cshtml` et `Pages/*.cshtml.cs`                  | Vues Razor et logique des PageModels : accueil, connexion, inscription, tournois, événements, administration, récupération de compte. |
| API HTTP                          | `Controllers/*Controller.cs`                             | Endpoints JSON, vérification des rôles, validation des requêtes et orchestration des opérations.                                      |
| Services métier                   | `Services/*.cs`                                          | Règles de participation, simulation, création et gestion des événements et des comptes.                                               |
| Modèle applicatif                 | `Models/*.cs`                                            | Entités du domaine et utilisateur Identity personnalisé.                                                                              |
| Contrats d’entrée                 | `Dtos/*.cs` et quelques types placés dans `Controllers/` | Structures des requêtes et validation.                                                                                                |
| Persistance relationnelle         | `Data/AppDbContext.cs`                                   | Accès aux données et configuration des contraintes avec EF Core.                                                                      |
| Historique du schéma              | `Migrations/*.cs`                                        | Migrations EF Core vers PostgreSQL.                                                                                                   |
| Notes internes                    | `Services/ProjectNotesServices.cs`                       | Stockage LiteDB indépendant de PostgreSQL.                                                                                            |
| Distribution                      | `Dockerfile`                                             | Construction d’une image applicative.                                                                                                 |

---

## 3. Stockage et circulation des données

### 3.1 PostgreSQL / Entity Framework Core

`Program.cs` enregistre `AppDbContext` avec `UseNpgsql(DefaultConnection)` hors environnement `Testing`. La configuration exige une chaîne `ConnectionStrings:DefaultConnection` non vide. `AppDbContext` dérive d’un contexte Identity et expose notamment les ensembles suivants :

- `Tournaments` ; `TournamentRegistrations` ;
- `FriendlyMatches` ; `FriendlyMatchRegistrations` ;
- `CommunityEvents` ; `CommunityEventRegistrations` ; `CommunityEventActivities`.

Les comptes et rôles (`Admin` et `Player`) passent par **ASP.NET Core Identity** et les magasins EF Core. Les contrôleurs, les PageModels et certains services peuvent également utiliser directement `AppDbContext` : le passage par un service métier n’est pas obligatoire pour chaque opération. Le schéma relationnel est présenté dans le dossier `04_PostgreSQL_EFCore/`. Les clés étrangères, les index et les contraintes sont définis dans `AppDbContext` et les migrations EF Core.

### 3.2 LiteDB

`ProjectNotesService` utilise une collection `project_notes` dans une base documentaire locale. Le chemin de stockage est configurable avec `ProjectNotes:DatabasePath`. En l’absence de configuration, le chemin par défaut est :

`App_Data/nosql/project_notes.db`

Le chemin par défaut est résolu depuis la racine du contenu applicatif. Le stockage LiteDB est indépendant de PostgreSQL. En environnement `Testing`, le service exige un chemin absolu dans le répertoire temporaire. Les opérations observées sont lecture, création et suppression des notes. Leur API (`ProjectNotesController`) et la page `Administration.cshtml.cs` sont réservées au rôle `Admin` et utilisent toutes deux `ProjectNotesService`. Le fichier LiteDB doit être conservé sur un volume durable en cas de déploiement conteneurisé ; le code source seul ne démontre pas qu’un tel volume est configuré.

---

## 4. Interface serveur et API

Les Razor Pages sont enregistrées via `AddRazorPages()` puis `MapRazorPages()`. Les contrôleurs utilisent `AddControllersWithViews()` puis `MapControllers()`.

Principales familles de routes identifiées dans les attributs des contrôleurs :

| Préfixe HTTP                                    | Contrôleur                                     | Domaine                                                               |
| ----------------------------------------------- | ---------------------------------------------- | --------------------------------------------------------------------- |
| `/api/auth`                                     | `AuthController`, `AuthRegistrationController` | Connexion, déconnexion, identité courante, inscription, confirmation. |
| `/api/security`                                 | `SecurityController`                           | Délivrance d’un jeton anti-CSRF.                                      |
| `/api/tournaments`                              | `TournamentsController`                        | Gestion, visibilité, clôture et démonstrations de tournois.           |
| `/api/tournaments/{tournamentId}/registrations` | `TournamentRegistrationsController`            | Inscription et désinscription à un tournoi.                           |
| `/api/friendly-matches`                         | `FriendlyMatchesController`                    | Matchs amicaux et participants.                                       |
| `/api/community-events`                         | `CommunityEventsController`                    | Événements, visibilité et inscriptions.                               |
| `/api/admin`                                    | `AdminController`                              | Gestion des comptes et consultation des joueurs.                      |
| `/api/project-notes`                            | `ProjectNotesController`                       | Notes internes administrateur.                                        |

Ce tableau est une cartographie, pas un inventaire exhaustif. La documentation `CSharp_ASPNET_Core_API.md` complète cette présentation ; les attributs et méthodes des contrôleurs constituent la référence pour les paramètres, autorisations et codes de réponse exacts.

---

## 5. Sécurité — éléments constatés

### Authentification et droits

`ConfigureIdentity` utilise `AppUser`, les rôles Identity et le magasin EF Core. La configuration exige un e-mail confirmé avant connexion et des mots de passe de 12 caractères minimum comportant différents types de caractères. Le verrouillage est configuré à 5 échecs avec une durée de 15 minutes. Les contrôleurs et pages utilisent des attributs `[Authorize]` ou `[Authorize(Roles = "...")]` adaptés à leurs opérations.

Les cookies applicatifs sont définis avec `HttpOnly`, `SecurePolicy.Always`, `SameSite=Lax`, une expiration d’une heure et le renouvellement glissant. Il faut distinguer ces **paramètres configurés** de leur vérification en conditions réelles.

### Protection des requêtes

- L’antiforgery est configurée avec l’en-tête `X-CSRF-TOKEN` ; les actions de modification observées emploient `[ValidateAntiForgeryToken]`.
- Des politiques de limitation de débit sont enregistrées et utilisées, notamment sur les endpoints de connexion/inscription et plusieurs pages liées aux comptes.
- Le pipeline active la redirection HTTPS, en-têtes de sécurité personnalisés, authentification, limitation de débit et autorisation, dans l’ordre défini dans `Program.cs`.
- Le gestionnaire d’exceptions non-développement renvoie des messages génériques distincts pour `/api` et pour les pages HTML.
- HSTS est activé **uniquement en production** ; les endpoints OpenAPI sont exposés **uniquement en développement**.

### Ordre du pipeline observé

`UseHttpsRedirection` → `Use(ApplySecurityHeaders)` → `UseStaticFiles` → `UseRouting` → `UseAuthentication` → `UseRateLimiter` → `UseAuthorization` → `MapControllers` / `MapRazorPages`.

---

## 6. Services métier et traitements automatiques

Le code enregistre notamment `TournamentRegistrationService`, `FriendlyMatchRegistrationService`, `CommunityEventService`, `CommunityEventParticipationService`, `AccountRegistrationService`, `EmailConfirmationService`, `ProjectNotesService`, ainsi que les services de simulation.

Deux services hébergés sont configurés :

- `TournamentSimulationBackgroundService` ;
- `CommunityEventSimulationBackgroundService`.

Ces services sont démarrés par l’hôte ASP.NET Core et exécutent leurs traitements indépendamment des requêtes HTTP. `TournamentSimulationBackgroundService` résout directement `AppDbContext` et `TournamentSimulationService` ; `CommunityEventSimulationBackgroundService` résout `CommunityEventSimulationService`.

Ces services ne sont pas enregistrés en environnements `Testing` et `Migration`, ni lors du démarrage spécial d’initialisation administrative. Leur cadence et leurs effets exacts relèvent de l’analyse de leurs méthodes internes, à rapprocher de la documentation `Regles_Metier.md`.

Le service `EmailConfirmationService` dépend de `IEmailSender`. Le diagramme regroupe cette dépendance dans le bloc des services métier. Son implémentation `SmtpEmailSender`, configurée par la section `Email:Smtp`, communique avec le serveur SMTP.

---

## 7. Initialisation et exploitation

`IdentitySeeder.InitializeAsync` est appelé au démarrage sauf en environnements `Testing` et `Migration`. Un mode spécial `--bootstrap-admin=true` permet l’exécution de `AdminBootstrapper.InitializeAsync` **uniquement en développement**, puis interrompt le démarrage normal. Les migrations ne doivent pas être assimilées à une exécution automatique au démarrage sans vérification explicite.

Le `Dockerfile` fournit le mécanisme de construction de l’image. La présence du fichier ne constitue pas à elle seule une preuve du déploiement, des volumes persistants, du réseau ou de la gestion des secrets. Ces points sont traités dans le dossier `12_Docker/`.

---

## 8. Cheminement type d’une opération

**Exemple conceptuel — inscription à un tournoi** :

1. L’utilisateur authentifié déclenche une requête HTTP via HTTPS depuis l’interface.
2. Le routage sélectionne `TournamentRegistrationsController`.
3. L’action vérifie l’autorisation du rôle **Player** et le jeton antiforgery pour une modification.
4. `TournamentRegistrationService` applique les règles d’inscription.
5. Le contexte EF Core consulte ou modifie les enregistrements PostgreSQL.
6. Le contrôleur fournit une réponse HTTP à l’interface.

Ce chemin décrit les responsabilités identifiables dans les sources. Les variantes et erreurs métier sont à rapprocher de `Regles_Metier.md` ; les codes HTTP précis sont définis dans les contrôleurs.

---

## 9. Organisation de la documentation

Les références ci-dessous correspondent à l’arborescence documentaire du back-end.

| Document ou dossier                                                                                                      | Contenu                                           |
| ------------------------------------------------------------------------------------------------------------------------ | ------------------------------------------------- |
| `Architecture_Technique.md` (ce document)                                                                                | Principes et découpage de l’application.          |
| [Architecture Technique.png](Architecture%20Technique.png)                                                               | Vue d’ensemble des composants et des flux.        |
| [Regles_Metier.md](../02_Analyse_Regles_Metier/Regles_Metier.md)                                                         | Contraintes métier et comportements observés.     |
| [03_UML_Modelisation/](../03_UML_Modelisation/)                                                                          | Modélisation UML.                                 |
| [04_PostgreSQL_EFCore/](../04_PostgreSQL_EFCore/)                                                                        | Modélisation relationnelle PostgreSQL et EF Core. |
| [CSharp_ASPNET_Core_API.md](../05_CSharp_ASPNET_API/CSharp_ASPNET_Core_API.md)                                           | Composants C# et API HTTP.                        |
| [Authentification_Autorisations.md](../06_Authentification_Autorisations/Authentification_Autorisations.md)              | Authentification et autorisations.                |
| [Securite_Backend_EsportifyPlus.md](../07_Securite/Securite_Backend_EsportifyPlus.md) et [14_Securite/](../14_Securite/) | Protections et matrice des permissions.           |
| [Tests_Validation_Backend.md](../08_Tests_Validation/Tests_Validation_Backend.md) et [Tests/](../Tests/)                 | Stratégie, scénarios et résultats des tests.      |
| [09_Deploiement_Docker/](../09_Deploiement_Docker/) et [12_Docker/](../12_Docker/)                                       | Construction, déploiement et exploitation.        |
| [15_Modelisation_des_Donnees/](../15_Modelisation_des_Donnees/)                                                          | MCD, MLD et MPD.                                  |
| [10_Maintenance_Commandes/](../10_Maintenance_Commandes/)                                                                | Maintenance et commandes techniques.              |

---

## 10. Traçabilité et limites

**Sources consultées** : `backend/Program.cs`, `Esportify.Api.csproj`, `Data/AppDbContext.cs`, `Services/ProjectNotesServices.cs`, `Services/TournamentSimulationBackgroundService.cs`, `Services/CommunityEventSimulationBackgroundService.cs`, `Services/EmailConfirmationService.cs`, `Pages/Administration.cshtml.cs`, noms et attributs des contrôleurs, noms des services et PageModels, `Dockerfile`.

**Non établi par cet audit statique** : exécution réussie sur une machine donnée, test de bout en bout HTTPS, santé du serveur PostgreSQL, persistance effective des données conteneurisées et absence de vulnérabilités. Ces éléments nécessitent des preuves et tests spécifiques.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
