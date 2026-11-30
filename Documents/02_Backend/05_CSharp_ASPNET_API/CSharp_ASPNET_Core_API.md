# C# et ASP.NET Core — Fonctionnement du back-end Esportify+

**Projet :** Esportify+\
**Périmètre :** code source `backend/` transmis dans le fichier Repomix du 24 novembre 2026\
**Environnement :** C# / ASP.NET Core 10 (`net10.0`)\
**Nature :** analyse des mécanismes effectivement présents dans le code ; ni inventaire exhaustif des routes, ni rapport de tests.
**Référentiel de vérification :** `backend/Program.cs`, `Pages/Tournois.cshtml.cs`, `Controllers/TournamentRegistrationsController.cs`, `Services/TournamentRegistrationService.cs`, `Services/ProjectNotesServices.cs`, `Services/SmtpEmailSender.cs`, services hébergés et `Data/AppDbContext.cs`.

## 1. Pourquoi ASP.NET Core est au centre du projet

Esportify+ repose sur **une application serveur ASP.NET Core**, et non sur plusieurs microservices. À son démarrage, `Program.cs` construit un hôte web, enregistre les services nécessaires, configure les règles de sécurité, puis associe des routes HTTP aux composants qui sauront répondre aux requêtes.

Ce même processus héberge deux types d'entrées complémentaires :

- les **Razor Pages**, qui préparent et renvoient des pages HTML au navigateur ;
- les **contrôleurs API**, qui reçoivent des requêtes HTTP et retournent notamment des réponses JSON et des codes d'état HTTP.

La navigation dans les pages et les actions JavaScript ne suivent donc pas nécessairement le même chemin. Certaines Razor Pages interrogent directement `AppDbContext` depuis leur `PageModel` ; d'autres opérations, comme l'inscription à un tournoi, passent par un contrôleur API puis un service métier. **Il serait inexact d'affirmer que toute Razor Page appelle systématiquement une API ou que tout contrôleur utilise toujours un service** : le découpage varie selon la fonction.

Le fichier `Esportify.Api.csproj` cible `net10.0`. Il référence notamment EF Core, Npgsql, ASP.NET Core Identity, LiteDB et MailKit. Le dossier `backend/` regroupe l'application web, le code métier, les modèles et la persistance.

## 2. Comment une requête entre dans l'application

Une requête arrive auprès de l'hôte et traverse le **pipeline HTTP**, dans l'ordre défini par `Program.cs`. Ce pipeline peut modifier la réponse, authentifier l'utilisateur, limiter le débit ou rejeter une opération avant que le traitement métier ne démarre.

Les étapes explicitement configurées comprennent la redirection HTTPS, l'ajout d'en-têtes de sécurité, les fichiers statiques, le routage, l'authentification, la limitation de débit et l'autorisation. Le routage permet ensuite de sélectionner une page Razor ou une action de contrôleur.

**L'authentification** cherche à établir qui est connecté ; **l'autorisation** détermine si cette identité peut effectuer l'action. Dans le code, les contraintes de rôles apparaissent principalement par des attributs tels que `[Authorize(Roles = "Player")]` ou `[Authorize(Roles = "Admin")]`. Les requêtes qui modifient des données utilisent, sur les actions concernées, `[ValidateAntiForgeryToken]` pour vérifier la protection anti-CSRF.

Cette succession est importante : une requête refusée par une politique de sécurité ne doit pas être décrite comme une opération métier ayant échoué après accès à la base.

### Pourquoi les réponses API ne sont pas toutes identiques

Une action de contrôleur retourne un `IActionResult` : `Ok(...)` pour une réponse positive classique, `Created...` ou HTTP **201** après une création, `NoContent()` pour une action réussie sans corps de réponse, `BadRequest(...)` pour des données invalides, `NotFound(...)` pour une ressource absente, `Conflict(...)` pour une règle métier empêchant l'action, ou `Forbid()` / `Unauthorized()` selon le contexte d'accès. Ces possibilités ne signifient pas que **chaque** endpoint renvoie systématiquement tous ces codes.

## 3. Razor Pages : génération HTML et PageModels

Une page Razor comporte généralement deux fichiers complémentaires : un `.cshtml` pour le rendu et un `.cshtml.cs` pour la logique de la page. Le `PageModel` peut préparer des collections ou des informations de session avant leur affichage.

Exemple concret : `Pages/Tournois.cshtml.cs` définit un `TournoisModel` autorisé aux rôles **Player** et **Admin**. Sa méthode `OnGetAsync()` utilise `AppDbContext`, récupère les tournois et matchs amicaux, applique des conditions de visibilité, puis prépare des données pour la vue. Cela illustre un **accès direct du PageModel à la couche de données**, sans imposer un appel aux contrôleurs API pour le chargement initial.

Le navigateur reçoit ensuite du HTML, auquel s'ajoutent les CSS et les scripts JavaScript présents sous `wwwroot/`. Les contrôles de droits et les règles métier ne doivent pas reposer uniquement sur ce JavaScript.

## 4. Contrôleurs API : traduire une demande HTTP en opération métier

Les contrôleurs utilisent les attributs ASP.NET Core pour associer leurs méthodes à des routes et à des verbes HTTP (`GET`, `POST`, `PUT`, `DELETE`). Ils récupèrent les paramètres d'URL ou les données JSON, contrôlent le contexte utilisateur et transmettent, si nécessaire, le traitement à un service.

Prenons l'inscription à un tournoi : `TournamentRegistrationsController` expose la route `api/tournaments/{tournamentId:int}/registrations`. Son action `Register` reçoit un `POST`, exige le rôle `Player` et un jeton anti-CSRF, puis lit l'identifiant du joueur depuis les claims du compte connecté. Elle appelle `TournamentRegistrationService.RegisterAsync(...)` avant de convertir le résultat métier en réponse HTTP. La route `POST` est une opération d’écriture distincte de la consultation HTML des pages Razor.

Cette séparation évite de transformer un contrôleur en une succession difficile à maintenir de requêtes SQL et de règles. Le contrôleur connaît le **protocole HTTP** ; le service connaît principalement les **conditions d'inscription**.

Tous les contrôleurs ne suivent toutefois pas exactement ce modèle : `TournamentsController`, par exemple, réalise aussi des opérations directement au moyen d'`AppDbContext`. La documentation décrit donc l'architecture **réelle**, pas une architecture idéale inventée.

## 5. Services C# : appliquer les règles, pas simplement déplacer du code

Un service métier encapsule un enchaînement de vérifications qui doivent rester cohérentes quelle que soit l'interface utilisée. `TournamentRegistrationService` vérifie notamment l'existence du tournoi, sa date, sa simulation éventuelle, les doublons et la capacité.

Le mécanisme est le suivant :

1. Le service ouvre une transaction sur la base.
2. Il charge le tournoi avec `FindLockedTournamentAsync(...)`, qui utilise `SELECT … FOR UPDATE` sur la ligne `Tournaments` dans la transaction `ReadCommitted`.
3. Il vérifie les conditions d'inscription au moment de l'opération.
4. Il recherche une inscription existante, puis compte les places occupées, y compris les participants fictifs éventuels.
5. Si les conditions sont remplies, il ajoute `TournamentRegistration` puis appelle `SaveChangesAsync(...)`.
6. Il valide la transaction avec `CommitAsync(...)` et renvoie `RegistrationStatus.Success`. Sinon, il renvoie un statut métier de refus sans valider une nouvelle inscription.

La transaction et le verrouillage servent à limiter les incohérences lorsque plusieurs utilisateurs tentent de prendre les dernières places au même moment. L'index unique sur `(PlayerId, TournamentId)`, défini dans `AppDbContext`, constitue une **protection supplémentaire au niveau de PostgreSQL** contre les doubles inscriptions.

Le service ne renvoie pas lui-même un document HTML. Il fournit un état de traitement que `TournamentRegistrationsController.Register()` convertit notamment en HTTP **201** (`Success`), **404** (`TournamentNotFound`) ou **409** (doublon, capacité atteinte, verrouillage ou tournoi simulé). La fenêtre de verrouillage d'inscription est de **5 minutes avant le début**, distincte des règles de modification des tournois.

## 6. Injection de dépendances : comment les composants obtiennent leurs services

Au démarrage, `Program.cs` déclare les services dans le conteneur d'injection de dépendances, par exemple avec `AddScoped<TournamentRegistrationService>()`, `AddScoped<CommunityEventService>()` ou `AddScoped<AppDbContext>()` via la configuration EF Core. Les classes obtiennent ensuite leurs dépendances par leurs constructeurs, sans avoir à les créer directement.

- **Scoped** : une instance liée à la portée de la requête web ; ce mode convient aux opérations nécessitant un contexte EF Core.
- **Singleton** : une instance partagée par l'application ; `DeletionQuotaService` l'utilise pour conserver un compteur en mémoire.
- **Hosted service** : un traitement géré par l'hôte en dehors d'une requête utilisateur ordinaire.

Ce mécanisme facilite la composition de l'application, mais le cycle de vie doit rester cohérent : un singleton ne doit pas conserver directement une instance de `DbContext` liée à une requête.

## 7. Stockages : PostgreSQL et LiteDB n'ont pas le même rôle

`AppDbContext` hérite d'`IdentityDbContext<AppUser>` et configure les tables métier et les relations avec **Entity Framework Core**. Le fournisseur `UseNpgsql` assure l'accès à PostgreSQL en fonctionnement normal. Les entités, leurs relations et les contraintes sont décrites en détail dans le dossier `04_PostgreSQL_EFCore` ; les répéter intégralement ici rendrait les documents redondants.

Les **notes d'administration** sont différentes. `ProjectNotesService` utilise **LiteDB**, une base fichier locale stockant les notes de projet. `ProjectNotesController` est protégé par le rôle `Admin`. Les notes ne constituent pas une relation EF Core vers `AppUser` et ne doivent pas apparaître comme une table PostgreSQL.

Les courriels de confirmation sont une autre dépendance externe : l'application enregistre `IEmailSender` avec l'implémentation `SmtpEmailSender`, et configure ses paramètres par `Email:Smtp`. L'envoi SMTP n'est pas un mécanisme de persistance de données métier.

## 8. Les opérations automatiques ne sont pas des appels du navigateur

`Program.cs` enregistre deux services hébergés : `TournamentSimulationBackgroundService` et `CommunityEventSimulationBackgroundService`. Ils interviennent dans la simulation automatique, indépendamment du parcours normal d'une requête HTTP.

Ces services ne sont pas enregistrés dans les environnements `Testing` et `Migration`, ni dans le mode de démarrage spécial `--bootstrap-admin=true`. Leurs méthodes utilisent une portée de services pour effectuer les opérations métier périodiques. La représentation de leur fonctionnement doit donc comporter une **entrée distincte du navigateur** : ils sont pilotés par l'hôte applicatif.

## 9. Un scénario complet : inscription à un tournoi

Le joueur consulte d'abord la page Tournois. Cette consultation peut être servie directement par un `PageModel` et `AppDbContext`. Lorsque le joueur demande son inscription, le navigateur envoie une requête `POST` à l'API d'inscription en incluant le mécanisme anti-CSRF attendu.

Le pipeline applique les contrôles d'accès, puis le contrôleur identifie le joueur. Le service vérifie le tournoi et l'inscription dans une transaction PostgreSQL. Enfin, le contrôleur traduit le résultat : inscription acceptée (HTTP 201), tournoi absent (404) ou inscription impossible pour raison métier (409), selon le statut retourné.

**Ce parcours montre deux chemins complémentaires** : un chemin de **consultation HTML** et un chemin d'**action API**. C'est la distinction architecturale centrale d'Esportify+.

## 10. Vérification des chemins du schéma PNG

| Chemin du schéma | Méthodes / fichiers réellement observés | Point à ne pas confondre |
|---|---|---|
| Consultation HTML | `Pages/Tournois.cshtml.cs` → `TournoisModel.OnGetAsync()` → `AppDbContext` | Le chargement initial n'exige pas de passage par l'API de tournois. |
| Inscription via API | `TournamentRegistrationsController.Register()` → `TournamentRegistrationService.RegisterAsync()` → `AppDbContext` | L'enregistrement est effectué uniquement après vérifications métier. |
| Traitements automatiques | `TournamentSimulationBackgroundService` / `CommunityEventSimulationBackgroundService` et services de simulation | Ces traitements sont initiés par l'hôte, pas par une requête du navigateur. |
| Notes internes | `ProjectNotesController` → `ProjectNotesService` → LiteDB | Pas de table `ProjectNote` dans PostgreSQL via EF Core. |
| Courriels de confirmation | `EmailConfirmationService` → `IEmailSender` (`SmtpEmailSender`) | SMTP est une sortie réseau, pas une base de données. |

Les trois mentions d'`AppDbContext` dans le PNG désignent **le même type de contexte et la même base métier** ; elles sont répétées uniquement pour rendre chaque chemin lisible.

## 11. Périmètre et limites de cette documentation

Cette documentation est établie à partir des sources `backend/Program.cs`, `Controllers/`, `Pages/`, `Services/`, `Data/AppDbContext.cs` et `Esportify.Api.csproj` présents dans l'export Repomix. Le schéma PNG qui l'accompagne est une représentation **logique** et **simplifiée** des responsabilités et des échanges possibles, non un parcours obligatoire pour chaque requête.

Elle ne constitue pas une preuve de disponibilité du serveur, de réussite des envois SMTP, de migration appliquée en base ou de couverture des tests. Ces vérifications doivent s'appuyer sur les preuves d'exécution et les tests correspondants.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
