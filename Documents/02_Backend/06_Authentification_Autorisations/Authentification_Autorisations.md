# Esportify+ — Authentification et autorisations

**Documentation technique du back-end — 24 novembre 2026**\
**Périmètre :** `backend/`, version regroupée dans `EsportifyPlus.xml` (Repomix).\
**Objet :** expliquer *comment* les identités, sessions, rôles et accès sont contrôlés. Le schéma PNG associé en donne une vue synthétique.

## 1. Deux questions distinctes

L'**authentification** répond à « qui effectue la requête ? ». ASP.NET Core Identity identifie un compte `AppUser` et, lorsque la connexion réussit, émet une session par **cookie d'authentification**. L'application ne repose pas sur un JWT pour les parcours examinés.

L'**autorisation** répond ensuite à « cet utilisateur peut-il effectuer cette action ? ». Les contrôleurs et les pages utilisent le principal authentifié ainsi que les rôles **`Player`** et **`Admin`**. Les vérifications de propriété (créateur d'un tournoi ou d'un événement, par exemple) complètent les contrôles de rôle : être connecté ne donne pas automatiquement le droit de modifier une ressource.

Cette séparation évite deux confusions : un utilisateur peut être authentifié sans disposer du rôle exigé ; un utilisateur `Player` peut disposer du bon rôle sans être propriétaire d'un contenu qu'il tente de modifier.

**Sources :** `Models/AppUser.cs`, `Program.cs`, `Controllers/AuthController.cs`, `Controllers/AdminController.cs`, `Services/TournamentLifecyclePolicy.cs`.

## 2. Démarrage de l'identité et configuration d'Identity

Dans `Program.cs`, `ConfigureIdentity` initialise `AddIdentityCore<AppUser>()`, les rôles `IdentityRole`, le stockage Entity Framework avec `AppDbContext`, `SignInManager` et les fournisseurs de jetons Identity. `AppUser : IdentityUser` ajoute le pseudonyme `DisplayName` obligatoire, long de **3 à 30 caractères**. Les comptes et les rôles résident dans les tables Identity du stockage PostgreSQL.

La politique de mots de passe configurée exige **au moins 12 caractères**, un chiffre, une majuscule, une minuscule et un caractère non alphanumérique. L'adresse électronique doit être unique et **confirmée avant la connexion**. Identity est configuré pour verrouiller le compte après **5 échecs**, pendant **15 minutes**. Les fournisseurs de jetons Data Protection ont une durée de vie configurée de **2 heures** ; l'intervalle de revalidation du `SecurityStamp` est de **1 minute**.

Il s'agit de **paramètres présents dans le code**, et non d'une affirmation sur le comportement d'une instance déployée.

**Sources :** `Program.cs` (`ConfigureIdentity`), `Models/AppUser.cs`.

## 3. Inscription : transaction, rôle et confirmation d'e-mail

Le parcours d'inscription existe côté page Razor (`Pages/Inscription.cshtml.cs`) et API (`POST /api/auth/register`, `AuthRegistrationController.Register`). Les deux font appel à `AccountRegistrationService.RegisterPlayerAsync` :

1. Le contrôleur ou PageModel vérifie les informations envoyées ; le service refuse notamment les champs vides.
2. Le service prépare un `AppUser` dont `EmailConfirmed` vaut initialement `false`.
3. Une **transaction PostgreSQL** englobe `UserManager.CreateAsync` et `UserManager.AddToRoleAsync(..., "Player")`. Si la création ou l'affectation du rôle échoue, la transaction est annulée. Si les deux réussissent, elle est validée.
4. **Après la validation de la transaction**, `EmailConfirmationService.SendAsync` tente de fabriquer un lien et d'envoyer le courriel. Une panne d'envoi **ne revient pas sur le compte déjà créé** ; le parcours retourne un résultat distinguant création réussie et envoi non confirmé.
5. Le lien est construit à partir de `Email:PublicBaseUrl` ; seules une URL HTTPS conforme, ou une URL HTTP locale en développement, sont acceptées. Le jeton est encodé pour être transmis dans le lien.
6. `Pages/ConfirmerEmail.cshtml.cs` utilise ensuite `UserManager.ConfirmEmailAsync` pour valider le jeton et confirmer l'adresse. La confirmation est effectuée par l'action `OnPostConfirmAsync`, pas par la seule consultation de l'URL.

Les rôles ne sont pas fournis librement par le navigateur lors de l'inscription : le service attribue explicitement **`Player`**. Le chemin d'amorçage du premier administrateur est distinct, et `--bootstrap-admin=true` est interdit hors développement dans `Program.cs`.

**Sources :** `Controllers/AuthRegistrationController.cs`, `Pages/Inscription.cshtml.cs`, `Services/AccountRegistrationService.cs`, `Services/EmailConfirmationService.cs`, `Pages/ConfirmerEmail.cshtml.cs`, `Data/AdminBootstrapper.cs`, `Program.cs`.

## 4. Connexion : vérification du compte et émission de session

Deux points d'entrée coexistent : `Pages/Connexion.cshtml.cs` (`OnPostAsync`) et `POST /api/auth/Login` (`AuthController.Login`). Ils s'appuient tous deux sur les composants Identity, dont `UserManager` et `SignInManager`.

Pour l'API, le traitement refuse les champs manquants et les identifiants non valides, recherche l'utilisateur par courriel, vérifie un éventuel verrouillage, active `LockoutEnabled` si nécessaire puis appelle :

```csharp
await _signInManager.PasswordSignInAsync(
    user, request.Password,
    isPersistent: false,
    lockoutOnFailure: true);
```

L'option `lockoutOnFailure: true` intègre les échecs à la politique de verrouillage d'Identity. Un résultat négatif renvoie un message générique, sans indiquer si le compte existe. La politique `RequireConfirmedEmail` intervient dans la possibilité effective de se connecter.

Quand la connexion réussit, le schéma `IdentityConstants.ApplicationScheme` utilise un **cookie Identity** avec `HttpOnly`, `SecurePolicy.Always` et `SameSite=Lax`. La session est configurée avec une durée d'expiration d'**une heure** et un renouvellement glissant. Le cookie non persistant dépend de la connexion effectuée ; ce réglage n'est pas un jeton API de type JWT.

La déconnexion API passe par `POST /api/auth/logout` (session requise, contrôle antiforgery), puis `SignInManager.SignOutAsync`. La route `GET /api/auth/me` nécessite une authentification, recherche le compte, rejette un compte verrouillé et renvoie le pseudonyme, le courriel et les rôles. Le changement de `SecurityStamp` permet d'invalider les sessions lors du prochain contrôle, selon l'intervalle configuré.

**Sources :** `Controllers/AuthController.cs`, `Pages/Connexion.cshtml.cs`, `Program.cs` (`ConfigureAuthentication`, `ConfigureIdentity`).

## 5. Autorisation : rôle, propriétaire et refus

La politique générale se compose de **plusieurs contrôles successifs** :

- **Session :** `[Authorize]` exige un principal authentifié.
- **Rôle :** `[Authorize(Roles = "Player")]`, `[Authorize(Roles = "Admin")]` ou `[Authorize(Roles = "Player,Admin")]` limite l'accès selon l'action. Les contrôleurs d'administration et de notes portent une restriction `Admin` au niveau de leur classe.
- **Propriété et état métier :** une fois le rôle admis, la logique de service ou de contrôleur vérifie, selon l'opération, l'identité du propriétaire, le calendrier et l'état de la ressource. Par exemple `TournamentLifecyclePolicy.CanManage()` autorise l'administrateur à gérer les tournois et limite un joueur à **ses tournois communautaires**.

L'autorisation ne doit pas être confondue avec la **visibilité** : les règles `IsVisible` et les filtres des contrôleurs peuvent masquer certains contenus à un utilisateur sans supprimer les données correspondantes.

En cas d'échec d'identification ou de droit, l'application peut demander la connexion, refuser l'accès (`/AccesRefuse`) ou retourner une réponse API telle que `401`/`403` selon le contexte ; les conflits métier sont quant à eux traités par les actions concernées. Ces comportements dépendent du chemin suivi et des réponses des contrôleurs.

**Sources :** `Controllers/AdminController.cs`, `Controllers/ProjectNotesController.cs`, `Controllers/TournamentsController.cs`, `Controllers/CommunityEventsController.cs`, `Services/TournamentLifecyclePolicy.cs`, `Program.cs`.

## 6. Antiforgery et limitation de débit : protections complémentaires

Une **session authentifiée** ne prouve pas qu'une requête de modification a été volontairement déclenchée depuis le site. La protection **anti-CSRF** apporte donc un contrôle distinct : `ConfigureAntiforgery` configure l'en-tête `X-CSRF-TOKEN`, un cookie antiforgery `Secure`, `HttpOnly`, `SameSite=Strict`, et les actions API sensibles sont annotées `[ValidateAntiForgeryToken]`. `GET /api/security/csrf` utilise `IAntiforgery.GetAndStoreTokens` pour délivrer le jeton de requête. Le système antiforgery n'est pas une méthode de connexion : il protège les requêtes d'une session déjà établie ou d'un parcours public qui modifie l'état.

Le **rate limiting** agit encore à un autre niveau. Les politiques de `Program.cs` sont à fenêtre fixe et partitionnées par **nom de politique et adresse IP**, pour les requêtes `POST` :

| Politique | Limite configurée | Fenêtre |
|---|---:|---:|
| `Login` | 10 requêtes (500 en `Testing`) | 5 min |
| `register` | 5 requêtes | 10 min |
| `resend-confirmation` | 5 requêtes | 10 min |
| `password-reset-request` | 5 requêtes | 10 min |
| `password-reset-confirm` | 10 requêtes | 10 min |

Lorsque le limiteur rejette une demande, le code configure **HTTP 429**. Cela ne remplace ni l'antiforgery ni le verrouillage par compte après plusieurs mots de passe incorrects.

**Sources :** `Program.cs` (`ConfigureAntiforgery`, `ConfigureRateLimiting`, `CreateWriteRatePartition`), `Controllers/SecurityController.cs`, `Controllers/AuthController.cs`, `Controllers/AuthRegistrationController.cs`.

## 7. Récupération de compte et invalidation de session

Les parcours `Pages/MotDePasseOublie.cshtml.cs` et `Pages/ReinitialiserMotDePasse.cshtml.cs` reposent sur les jetons de réinitialisation Identity. Le premier prépare un lien de réinitialisation lorsqu'un compte admissible est trouvé ; le second soumet le jeton et le nouveau mot de passe à `UserManager.ResetPasswordAsync`. Les politiques de limitation `password-reset-request` et `password-reset-confirm` sont appliquées aux pages concernées.

L'administration peut suspendre un joueur pour **7 jours** via `AdminController.SuspendUser`. L'action refuse la suspension d'un compte `Admin` et modifie la date de verrouillage du compte avec Identity ; elle met également à jour le `SecurityStamp` afin que l'invalidation de sessions soit prise en compte. `AdminController.ReactivateUser` retire le verrouillage d'un compte joueur et réinitialise le compteur d'échecs. L'administrateur ne peut pas supprimer son propre compte et la politique interdit la suppression du **dernier administrateur**.

**Sources :** `Pages/MotDePasseOublie.cshtml.cs`, `Pages/ReinitialiserMotDePasse.cshtml.cs`, `Controllers/AdminController.cs`, `Services/AdminAccountDeletionPolicy.cs`, `Program.cs`.

## 8. Ordre des contrôles dans le serveur

Dans `Program.cs`, l'ordre pertinent observé est :

```text
UseHttpsRedirection
→ ApplySecurityHeaders
→ UseStaticFiles
→ UseRouting
→ UseAuthentication
→ UseRateLimiter
→ UseAuthorization
→ MapControllers / MapRazorPages
```

Cet ordre importe : `UseRouting` identifie les métadonnées des endpoints utilisées pour le rate limiting ; `UseAuthentication` construit l'identité ; `UseAuthorization` vérifie les règles d'accès avant l'exécution de l'action. Les attributs anti-CSRF appliquent leur validation aux actions concernées.

En production, `UseHsts()` est activé ; les en-têtes de sécurité personnalisés incluent notamment `X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy` et `X-Frame-Options`. Ce document décrit leur **configuration**, sans certifier leur efficacité sur un serveur publié.

## 9. Exemple complet : tentative d'inscription à un tournoi

Un joueur déjà connecté envoie une requête `POST` à l'API d'inscription. Le routeur sélectionne `TournamentRegistrationsController.Register`. Avant d'exécuter l'action, l'infrastructure exige le rôle `Player` et la validation antiforgery. Le contrôleur identifie ensuite le joueur dans les claims ; il confie l'inscription à `TournamentRegistrationService`, qui vérifie le tournoi, son état, les inscriptions existantes et les places disponibles sous transaction. Le résultat métier détermine une réponse HTTP de succès ou de refus.

Cet exemple distingue quatre niveaux qui ne doivent pas être mélangés : **identité**, **permission**, **intégrité de la requête**, puis **règles métier**.

**Sources :** `Controllers/TournamentRegistrationsController.cs`, `Services/TournamentRegistrationService.cs`.

---

**Portée de la vérification :** documentation fondée sur le contenu des fichiers C# réunis dans `EsportifyPlus.xml`, en particulier `Program.cs`, `AuthController`, `AuthRegistrationController`, les services Identity et les PageModels. Les configurations et branches citées ont été relevées dans les sources ; les tests de bout en bout, la configuration SMTP réelle, le comportement HTTPS en production et l'absence de vulnérabilités demandent des preuves distinctes.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
