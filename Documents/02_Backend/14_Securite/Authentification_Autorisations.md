# Esportify+ — Authentification et autorisations

**Mise à jour :** 25 novembre 2026.\
**Source :** export `Esportify-Sources.xml` (172 fichiers).\
**Statut :** analyse statique du code ; aucun test ni changement applicatif exécuté lors de cette rédaction.

## Sommaire

- [1. Architecture de l'identité](#1-architecture-de-lidentité)
- [2. Inscription et confirmation](#2-inscription-et-confirmation)
- [3. Connexion et session](#3-connexion-et-session)
- [4. Récupération du mot de passe](#4-récupération-du-mot-de-passe)
- [5. Rôles et autorisations](#5-rôles-et-autorisations)
- [6. Administration des comptes](#6-administration-des-comptes)
- [7. Vérifications et preuves](#7-vérifications-et-preuves)
- [8. Sources et limites](#8-sources-et-limites)

---

## 1. Architecture de l'identité

Esportify+ utilise ASP.NET Core Identity avec `AppUser`, `UserManager<AppUser>`, `SignInManager<AppUser>` et `IdentityRole`. Les comptes et rôles sont enregistrés dans PostgreSQL via `AppDbContext` et les stores EF Core. L'authentification utilise le schéma `IdentityConstants.ApplicationScheme` et les cookies Identity, non des JWT.

| Composant                    | Responsabilité                                                            |
| ---------------------------- | ------------------------------------------------------------------------- |
| `Program.cs`                 | Configuration Identity, cookies, antiforgery, limitation et pipeline HTTP |
| `IdentitySeeder`             | Initialisation des rôles                                                  |
| `AccountRegistrationService` | Création transactionnelle du compte Player                                |
| `EmailConfirmationService`   | Génération et envoi du lien de confirmation                               |
| `AuthController`             | Connexion API, déconnexion, profil et vérification Admin                  |
| Pages Razor                  | Inscription, connexion, confirmation et récupération du compte            |
| `AdminBootstrapper`          | Promotion contrôlée du premier administrateur                             |

L'identité répond à « qui est connecté ? » ; l'autorisation répond à « que peut-il faire ? ». La vérification des rôles ne remplace ni la propriété d'une ressource ni ses règles métier.

## 2. Inscription et confirmation

1. L'utilisateur saisit un pseudonyme, une adresse e-mail et un mot de passe dans `/Inscription` ou via `POST /api/auth/register`.
2. Les entrées sont validées côté serveur. Le pseudonyme doit contenir 3 à 30 caractères et l'adresse comporte au maximum 256 caractères dans les parcours recensés. Le service refuse les mots de passe vides ou dépassant 1 024 caractères.
3. `RegisterPlayerAsync` crée un compte non confirmé et active le verrouillage. Identity traite le mot de passe avec son mécanisme de hachage ; le mot de passe en clair n'est pas un champ métier à persister.
4. La création du compte et l'attribution du rôle `Player` sont dans une transaction EF Core ; un échec de l'une des étapes entraîne un rollback.
5. Après commit, le service tente d'envoyer le lien de confirmation. Un échec SMTP ne supprime pas le compte créé : un nouveau lien peut être demandé.
6. `/ConfirmerEmail` vérifie le lien et appelle `ConfirmEmailAsync`. La connexion exige une adresse confirmée.

Le jeton de confirmation est généré par Identity et encodé en Base64Url pour son transport dans l'URL. Cet encodage n'est pas un chiffrement. Le fournisseur Data Protection est configuré avec une durée de validité de deux heures. Le renvoi API `POST /api/auth/resend-confirmation` retourne une réponse générique, y compris lorsque le compte est absent ou déjà confirmé.

## 3. Connexion et session

| Réglage Identity                  | Valeur du code                                              |
| --------------------------------- | ----------------------------------------------------------- |
| Longueur minimale du mot de passe | 12 caractères                                               |
| Complexité                        | Majuscule, minuscule, chiffre, caractère non alphanumérique |
| Adresse unique                    | `RequireUniqueEmail = true`                                 |
| Confirmation obligatoire          | `RequireConfirmedEmail = true`                              |
| Tentatives avant verrouillage     | 5 échecs comptabilisés par Identity                         |
| Verrouillage standard             | 15 minutes                                                  |
| Cookie                            | Secure Always, HttpOnly, SameSite Lax                       |
| Durée du ticket                   | 1 heure, renouvellement glissant                            |
| Cookie persistant                 | Non demandé lors de la connexion (`isPersistent: false`)    |
| Validation du SecurityStamp       | Intervalle configuré d'une minute                           |

`ConnexionModel` et `AuthController.Login` utilisent `PasswordSignInAsync` avec `lockoutOnFailure: true`. Le contrôleur API vérifie aussi explicitement le verrouillage avant la connexion. Les identifiants incorrects donnent un message générique ; le chemin Razor traite les erreurs de validation via `ModelState`.

La déconnexion passe par `SignOutAsync` (POST de la page `/Deconnexion` ou `POST /api/auth/logout`). `GET /api/auth/me` exige une identité authentifiée, recherche l'utilisateur et refuse un compte absent ou verrouillé. Il retourne notamment le pseudonyme, l'adresse et les rôles. Le cookie d'authentification est distinct du cookie antiforgery.

## 4. Récupération du mot de passe

`/MotDePasseOublie` valide l'adresse, cherche un compte confirmé et tente l'envoi d'un lien Identity de réinitialisation. La réponse de soumission est identique pour un compte existant ou absent, après validation du formulaire. L'URL est construite à partir de `Email:PublicBaseUrl`, avec HTTPS exigé sauf HTTP loopback en Development ; les URL contenant une requête, un fragment ou des identifiants intégrés sont refusées.

`/ReinitialiserMotDePasse` reçoit `userId` et `code`, valide le nouveau mot de passe (12 à 1 024 caractères et confirmation), décode le jeton et appelle `ResetPasswordAsync`. Un jeton invalide ou expiré est refusé. Identity applique sa politique de mot de passe ; les liens ne doivent jamais apparaître dans les captures ou journaux diffusés.

## 5. Rôles et autorisations

| Profil   | Accès général                                                                         |
| -------- | ------------------------------------------------------------------------------------- |
| Visiteur | Accueil, À propos et parcours publics de compte                                       |
| Player   | Consultation des compétitions et participation ; gestion des ressources autorisées    |
| Admin    | Administration des comptes et des notes ; gestion des compétitions selon leurs règles |

Le visiteur est un état non authentifié, pas un troisième rôle Identity. Les contrôleurs et pages protégés utilisent `[Authorize]` ou `[Authorize(Roles = "Player,Admin")]` et `[Authorize(Roles = "Admin")]`. Les contrôles sont côté serveur. Les boutons masqués dans l'interface ne constituent pas une barrière de sécurité.

Les pages `/Tournois` et `/Evenements` exigent Player ou Admin ; `/Administration` exige Admin. Les chemins de connexion et refus sont `/Connexion` et `/AccesRefuse`. Voir `Matrice_Permissions.md` pour la répartition précise des actions et les exceptions.

## 6. Administration des comptes

`IdentitySeeder` initialise les rôles Admin et Player. Le premier administrateur est obtenu par promotion d'un compte existant : le mode `--bootstrap-admin=true` est interdit hors Development. `AdminBootstrapper` lit `BootstrapAdmin:Email`, ouvre une transaction et utilise un verrou consultatif transactionnel PostgreSQL. Si un Admin existe déjà, aucune promotion supplémentaire n'est effectuée. Le compte cible doit exister, être confirmé, non verrouillé et posséder Player. La promotion ajoute Admin, retire Player et renouvelle le SecurityStamp avant commit.

`AdminController` exige Admin pour toutes ses actions. La suspension d'un Player fixe un verrouillage de sept jours et renouvelle son SecurityStamp ; la réactivation efface la date de verrouillage. La suppression protège notamment les comptes Admin, le compte courant et les comptes créateurs de compétitions dépendantes. Le contrôle périodique du SecurityStamp permet la réévaluation des sessions ; il ne garantit pas une invalidation instantanée de tous les cookies dès l'opération administrative.

## 7. Vérifications et preuves

Les contrôles suivants sont à rapprocher de la campagne finale, sans créer des captures redondantes avec les tests ou la matrice.

| Scénario                             | Résultat attendu                                                        |
| ------------------------------------ | ----------------------------------------------------------------------- |
| Compte non confirmé                  | Connexion refusée                                                       |
| Compte Player confirmé               | Connexion possible, rôle Player                                         |
| Déconnexion                          | Session supprimée côté navigateur                                       |
| Réinitialisation avec jeton invalide | Refus sans changement de mot de passe                                   |
| Player vers administration           | Accès refusé côté serveur                                               |
| Compte suspendu                      | Nouvelle connexion refusée ; session existante réévaluée selon Identity |

Sources de tests présentes : `AuthenticationPageTests.cs`, `RegistrationPageTests.cs`, `SecurityStampTests.cs`, `AdministrationSecurityTests.cs` dans `Esportify.Api.Tests/`. Leur présence ne prouve pas leur résultat dans la version finale. Conserver la sortie de la campagne réelle et une capture pertinente de refus d'accès, sans adresse personnelle, cookie ni jeton. Aucun envoi SMTP réel ni scénario de récupération n'a été rejoué dans cette revue.

## 8. Sources et limites

Sources relues : `backend/Program.cs`, `Controllers/AuthController.cs`, `Controllers/AuthRegistrationController.cs`, `Controllers/AdminController.cs`, `Data/AdminBootstrapper.cs`, `Services/AccountRegistrationService.cs`, `Services/EmailConfirmationService.cs` et les PageModels de connexion, inscription, confirmation et récupération sous `backend/Pages/`. Les règles de protection transversales sont détaillées dans `Protections_Application.md`. Aucun mécanisme MFA n'est revendiqué ; aucune certification de sécurité ni nouvelle exécution de tests n'est revendiquée.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
