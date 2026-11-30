# Esportify+ — Sécurité du back-end

**Périmètre :** `backend/` (code C# extrait du Repomix du 24 novembre 2026).\
**Objet :** expliquer les mécanismes de défense effectivement configurés, leur enchaînement et leurs limites.\
**Portée de la vérification :** lecture statique du code. Cette documentation ne constitue ni un audit d'intrusion ni une preuve de sécurité en production.

## 1. Défense en profondeur : ce qui se passe pour une requête

Le point d'entrée est `Program.cs`. Les middlewares installés exécutent, dans cet ordre, la redirection HTTPS, l'ajout des en-têtes de réponse, les fichiers statiques, le routage, l'authentification, le *rate limiting*, puis l'autorisation. Les routes API (`MapControllers`) et Razor Pages (`MapRazorPages`) sont ensuite exposées.

Ce découpage compte : **authentifier** signifie identifier le compte associé à une requête, tandis qu'**autoriser** signifie vérifier qu'il dispose du droit requis pour l'action. Les validations propres aux fonctionnalités interviennent ensuite dans les contrôleurs et services ; la protection anti-CSRF s'applique aux actions concernées. Un utilisateur connecté n'est donc pas automatiquement autorisé à gérer toutes les compétitions.

> L'ordre ci-dessus reflète les appels de `Program.cs`. Il ne faut pas déduire du schéma que toutes les requêtes accèdent à chaque service, ni qu'un contrôle d'application remplace les contraintes SQL.

## 2. Identité, connexion et protection contre les tentatives répétées

### Configuration des comptes

`ConfigureIdentity()` enregistre **ASP.NET Core Identity** avec `AppUser`, `IdentityRole`, le magasin Entity Framework Core et `SignInManager<AppUser>`.

- Mot de passe : **12 caractères minimum**, chiffre, majuscule, minuscule et caractère non alphanumérique requis.
- Adresse e-mail : **unicité demandée** et **confirmation exigée pour la connexion**.
- Verrouillage Identity : **5 échecs** ; verrouillage par défaut de **15 minutes**, pour les comptes configurés avec ce mécanisme.
- Le `SecurityStampValidator` contrôle à un **intervalle de 1 minute** : cela ne signifie pas une invalidation instantanée des cookies déjà délivrés.

### Connexion et inscription

La Razor Page `Pages/Connexion.cshtml.cs` et l'API `Controllers/AuthController.cs` font appel à `SignInManager.PasswordSignInAsync(..., isPersistent: false, lockoutOnFailure: true)`. Le contrôleur API renvoie un message générique en cas d'échec pour limiter les informations révélées sur l'existence ou l'état d'un compte. La page Razor reste responsable de ses messages de formulaire.

L'inscription passe par `AccountRegistrationService.RegisterPlayerAsync()`. Le service démarre une **transaction PostgreSQL**, crée un compte non confirmé, attribue le rôle `Player`, puis valide la transaction. L'envoi de l'e-mail de confirmation a lieu **après le commit** : un problème SMTP peut donc laisser un compte créé, mais encore non confirmé. La durée configurée des jetons Data Protection est **2 heures** (`Program.cs`).

L'authentification applicative repose sur des **cookies Identity**, pas sur un système JWT généralisé ; ne pas confondre l'utilisation d'un jeton anti-CSRF avec un jeton de connexion.

## 3. Cookies, TLS et en-têtes HTTP

`ConfigureAuthentication()` fixe le schéma d'authentification applicatif et configure le cookie Identity :

| Paramètre | Valeur observée | Utilité |
|---|---|---|
| `HttpOnly` | `true` | Empêche l'accès direct au cookie par JavaScript ; ne rend pas une faille XSS inoffensive. |
| `SecurePolicy` | `Always` | Cookie transmis uniquement sur HTTPS. |
| `SameSite` | `Lax` | Limite certains envois intersites ; n'élimine pas le besoin d'anti-CSRF. |
| `ExpireTimeSpan` | `1 heure` | Durée configurée du ticket d'authentification. |
| `SlidingExpiration` | `true` | Permet de renouveler un ticket éligible lorsque l'utilisateur reste actif. |

`UseHttpsRedirection()` est présent. **HSTS** est activé par `UseHsts()` **uniquement en production** ; la politique configurée dure un jour et ne comprend ni les sous-domaines ni le préchargement.

Le middleware `ApplySecurityHeaders()` configure `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin` et `Permissions-Policy` désactivant caméra, microphone et géolocalisation. Il applique `Cache-Control: private, no-store` quand la requête est authentifiée. Les pages de récupération/confirmation de compte utilisent un `Referrer-Policy: no-referrer` et un cache `no-store`. **Aucune Content-Security-Policy n'est déclarée par ce middleware** : ne pas en créditer l'application sans preuve complémentaire.

## 4. Protection contre les requêtes forgées (CSRF)

`ConfigureAntiforgery()` définit l'en-tête `X-CSRF-TOKEN` et un cookie antiforgery `Secure`, `HttpOnly` et `SameSite=Strict`. `SecurityController.GetCsrfToken()` répond sur **`GET /api/security/csrf`** en appelant `IAntiforgery.GetAndStoreTokens(HttpContext)` ; sa réponse est marquée `Cache-Control: no-store`.

Les actions mutantes concernées portent `[ValidateAntiForgeryToken]` (par exemple connexion, inscription et plusieurs opérations sur les tournois et comptes). Le client doit joindre le jeton attendu selon le chemin d'appel. **Le jeton anti-CSRF ne donne aucun droit métier** : `[Authorize(Roles = ...)]`, les vérifications de propriétaire et les contrôles de validité doivent toujours s'appliquer séparément.

## 5. Autorisations : rôles et propriété des ressources

Les contrôleurs utilisent `[Authorize]` et `[Authorize(Roles = "Player")]`, `[Authorize(Roles = "Admin")]` ou `[Authorize(Roles = "Player,Admin")]` selon l'opération. Le rôle `Admin` ouvre les fonctions administratives telles que la gestion des comptes et les notes (`AdminController`, `ProjectNotesController`). Des opérations de tournois et d'événements sont partagées entre `Player` et `Admin`, mais le traitement **vérifie aussi le propriétaire** ou le type de ressource.

Exemple : `TournamentLifecyclePolicy.CanManage()` donne à l'administrateur la gestion des tournois et limite le joueur à ses **propres tournois non officiels**. Les routes ne doivent donc pas être résumées par « connecté = autorisé ». Les opérations de suppression de compte interdisent à un administrateur de supprimer **son propre compte** et préservent **le dernier administrateur** (`AdminController`, `AdminAccountDeletionPolicy`).

## 6. Limitation de débit et prévention des abus

`ConfigureRateLimiting()` définit des fenêtres fixes, sur les requêtes `POST`, dont les partitions sont indexées par **nom de politique et adresse IP observée par l'application**. La file d'attente est désactivée (`QueueLimit = 0`) et les rejets utilisent **HTTP 429**.

| Politique | Limite configurée | Fenêtre |
|---|---:|---:|
| `register` | 5 requêtes | 10 min |
| `Login` | 10 requêtes | 5 min |
| `resend-confirmation` | 5 requêtes | 10 min |
| `password-reset-request` | 5 requêtes | 10 min |
| `password-reset-confirm` | 10 requêtes | 10 min |

En environnement `Testing`, la limite `Login` est portée à **500**. Les politiques ne protègent pas automatiquement toute l'application : elles doivent être attachées aux endpoints concernés. `Program.cs` associe explicitement des politiques aux pages Razor de récupération de compte ; les contrôleurs utilisent `[EnableRateLimiting]` sur plusieurs actions.

**Limites :** les partitions dépendent de l'IP que voit le serveur (à contrôler en cas de proxy inverse), et le limiteur intégré ne doit pas être décrit comme une protection distribuée entre plusieurs instances sans infrastructure spécifique. `DeletionQuotaService` applique séparément un **quota métier en mémoire** de trois suppressions réussies par minute pour les joueurs sur les opérations concernées ; les administrateurs en sont exemptés.

## 7. Intégrité des données et opérations critiques

La sécurité des données ne repose pas uniquement sur le contrôleur. `AppDbContext.cs` définit notamment :

- des clés étrangères obligatoires et leurs comportements de suppression (`Restrict` ou `Cascade` selon la relation) ;
- des index uniques sur les couples joueur/compétition pour empêcher les doubles inscriptions ;
- des contraintes `CHECK` pour les capacités, dates, modes simulés et résultats cohérents.

Les services d'inscription utilisent des transactions et des verrous de lignes pour limiter les collisions entre requêtes concurrentes ; certaines opérations administratives utilisent également des transactions et verrouillages (`AdminController`). Une réponse HTTP d'échec ne prouve pas à elle seule une garantie d'intégrité : celle-ci vient de la combinaison des contrôles métier, des transactions et des contraintes de persistance.

## 8. Erreurs, secrets, environnements et limites

- Hors développement, `UseExceptionHandler` retourne une erreur générique HTTP 500, en **JSON** pour `/api` et en **HTML** pour les pages. Cela limite la divulgation de détails internes au client.
- OpenAPI (`MapOpenApi`) n'est exposé que dans l'environnement **Development** selon `Program.cs`.
- L'initialisation administrative `--bootstrap-admin=true` est interdite hors développement.
- La chaîne PostgreSQL `ConnectionStrings:DefaultConnection` est exigée hors `Testing`. Les secrets de connexion et de messagerie doivent être fournis par configuration sécurisée ; leur bonne gestion en déploiement **n'est pas démontrée par cette seule lecture du code**.
- La protection de `ProjectNote` relève du contrôleur administrateur et du stockage **LiteDB**, distinct de PostgreSQL. Son fichier et ses sauvegardes nécessitent des mesures d'exploitation qui ne sont pas établies ici.

## 9. Exemple : requête d'inscription à un tournoi

1. Le navigateur envoie la demande `POST` avec les informations de session et le jeton anti-CSRF attendu.
2. Les middlewares d'authentification et d'autorisation examinent l'identité et le rôle.
3. `TournamentRegistrationsController.Register()` exige le rôle `Player` et valide l'antiforgery.
4. `TournamentRegistrationService.RegisterAsync()` démarre une transaction, verrouille le tournoi concerné et vérifie son état, la limite temporelle, le doublon et la capacité restante.
5. En cas de succès, l'inscription est enregistrée et la transaction validée. Sinon, le contrôleur transforme le statut métier en réponse HTTP adaptée.

Ce scénario décrit le code lu ; il ne constitue pas une mesure de résistance à une attaque réelle.

## 10. Traçabilité des mécanismes

| Sujet | Source principale |
|---|---|
| Pipeline, Identity, cookies, HSTS, en-têtes, antiforgery et rate limiting | `backend/Program.cs` |
| Connexion par API | `backend/Controllers/AuthController.cs` |
| Connexion par Razor Page | `backend/Pages/Connexion.cshtml.cs` |
| Inscription transactionnelle et rôle Player | `backend/Services/AccountRegistrationService.cs` |
| Confirmation par e-mail | `backend/Services/EmailConfirmationService.cs` |
| Remise du jeton anti-CSRF | `backend/Controllers/SecurityController.cs` |
| Protections d'administration | `backend/Controllers/AdminController.cs` et `backend/Services/AdminAccountDeletionPolicy.cs` |
| Gestion des tournois et inscriptions | `backend/Services/TournamentLifecyclePolicy.cs`, `backend/Controllers/TournamentRegistrationsController.cs`, `backend/Services/TournamentRegistrationService.cs` |
| Contraintes et relations PostgreSQL | `backend/Data/AppDbContext.cs` |
| Quota métier de suppression | `backend/Services/DeletionQuotaService.cs` |

**Conclusion :** les protections sont mises en œuvre à plusieurs niveaux : transport et navigateur, identification, autorisation, défense contre les abus, règles métier et contraintes en base. Une validation à 100 % de la sécurité demanderait, en plus, des tests d'intégration, des essais de déploiement et un audit dynamique. Le PNG joint présente uniquement la synthèse de ces mécanismes vérifiés.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
