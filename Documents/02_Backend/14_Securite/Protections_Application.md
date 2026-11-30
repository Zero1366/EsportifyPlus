# Esportify+ — Protections applicatives

**Mise à jour :** 25 novembre 2026.\
**Source :** export `Esportify-Sources.xml` (172 fichiers).\
**Statut :** analyse statique du code ; aucun test ni changement applicatif exécuté lors de cette rédaction.

## Sommaire

- [1. Périmètre et défense en profondeur](#1-périmètre-et-défense-en-profondeur)
- [2. Pipeline HTTP et en-têtes](#2-pipeline-http-et-en-têtes)
- [3. Antiforgery et validation des écritures](#3-antiforgery-et-validation-des-écritures)
- [4. Limitation des requêtes et des suppressions](#4-limitation-des-requêtes-et-des-suppressions)
- [5. Validation des données et concurrence](#5-validation-des-données-et-concurrence)
- [6. Secrets, transport et persistance](#6-secrets-transport-et-persistance)
- [7. Contrôles de sécurité et preuves](#7-contrôles-de-sécurité-et-preuves)
- [8. Limites et sources](#8-limites-et-sources)

---

## 1. Périmètre et défense en profondeur

L'application ASP.NET Core combine authentification, autorisations, contrôles métier, validation des entrées, contraintes de données et protections HTTP. Ces mécanismes sont complémentaires. Les autorisations détaillées sont décrites dans `Authentification_Autorisations.md` et `Matrice_Permissions.md` ; ce document traite les protections transversales et leurs limites.

| Risque                           | Mesure relevée                                         | Source principale                  |
| -------------------------------- | ------------------------------------------------------ | ---------------------------------- |
| Accès non autorisé               | Rôles et contrôles de propriété                        | Contrôleurs, PageModels, services  |
| Tentatives de connexion répétées | Verrouillage Identity et rate limiting                 | `Program.cs`, connexion            |
| Requête forgée CSRF              | Jeton antiforgery et cookie dédié                      | `Program.cs`, `SecurityController` |
| Interception réseau              | HTTPS, cookies Secure, HSTS en Production              | `Program.cs`, Docker               |
| Injection SQL                    | EF Core et requêtes paramétrées pour les accès relevés | `AppDbContext`, services           |
| Incohérence concurrente          | Transactions, verrou de ligne, contraintes             | Services, modèle EF Core           |
| Divulgation d'erreurs            | Réponse générique hors Development                     | `Program.cs`                       |
| Clickjacking                     | X-Frame-Options et frame-ancestors                     | `Program.cs`                       |

## 2. Pipeline HTTP et en-têtes

L'ordre observé après la configuration des services est : gestion des exceptions hors Development ; OpenAPI uniquement en Development ; HSTS en Production ; redirection HTTPS ; middleware d'en-têtes ; fichiers statiques ; routage ; authentification ; rate limiter ; autorisation ; endpoints API et Razor.

| En-tête / réglage       | Valeur configurée                                            | Rôle                                              |
| ----------------------- | ------------------------------------------------------------ | ------------------------------------------------- |
| HSTS                    | 30 jours, sans sous-domaines ni preload                      | Favoriser HTTPS sur les hôtes compatibles         |
| X-Content-Type-Options  | `nosniff`                                                    | Limiter l'interprétation MIME ambiguë             |
| X-Frame-Options         | `DENY`                                                       | Refuser l'intégration dans une frame              |
| Content-Security-Policy | `frame-ancestors 'none'; object-src 'none'; base-uri 'self'` | Restreindre frames, objets et URL de base         |
| Referrer-Policy         | `strict-origin-when-cross-origin`                            | Réduire les informations envoyées en référence    |
| Permissions-Policy      | `camera=(), microphone=(), geolocation=()`                   | Désactiver ces fonctionnalités dans le navigateur |
| Cache-Control           | `private, no-store` si authentifié                           | Éviter la mise en cache des réponses privées      |

Pour les chemins `/ReinitialiserMotDePasse`, `/MotDePasseOublie` et `/ConfirmerEmail`, le middleware impose `no-referrer` et `no-store`. Le contrôleur CSRF renvoie également `no-store`. Le gestionnaire d'exception hors Development renvoie un message générique, HTTP 500 et `no-store`, en JSON pour `/api` et en HTML sinon. HSTS est configuré en Production ; son absence sur localhost peut être normale (exclusions du middleware). La CSP est volontairement minimale : elle ne définit pas `script-src` ou `default-src` et ne constitue pas une protection XSS exhaustive.

## 3. Antiforgery et validation des écritures

`ConfigureAntiforgery` configure le nom d'en-tête `X-CSRF-TOKEN`, un cookie Secure Always, HttpOnly et SameSite Strict. Le point d'entrée public `GET /api/security/csrf` appelle `IAntiforgery.GetAndStoreTokens(HttpContext)` et retourne le jeton de requête. Les clients API doivent envoyer le jeton correspondant au cookie pour les écritures protégées. Les actions de modification examinées portent `[ValidateAntiForgeryToken]` ; les formulaires Razor bénéficient de la validation antiforgery de Razor Pages.

Le cookie de session utilise SameSite Lax, distinct du cookie CSRF. L'authentification seule ne protège pas contre le CSRF. Un jeton valide ne confère aucun droit métier : les contrôles de rôle et de propriété restent nécessaires. Lors d'un changement d'identité, récupérer un jeton cohérent avec la nouvelle session. Les jetons ne doivent pas figurer dans les preuves diffusées.

## 4. Limitation des requêtes et des suppressions

La limitation HTTP utilise une fenêtre fixe par politique et adresse IP (`RemoteIpAddress`), uniquement pour POST ; les autres méthodes de ces endpoints ne sont pas limitées par ces politiques. La file d'attente est nulle, le rejet renvoie HTTP 429. Une IP absente est regroupée sous `unknown`.

| Politique                | Limite              | Période | Application                         |
| ------------------------ | ------------------- | ------- | ----------------------------------- |
| `Login`                  | 10 (500 en Testing) | 5 min   | API de connexion et page Connexion  |
| `register`               | 5                   | 10 min  | API d'inscription                   |
| `resend-confirmation`    | 5                   | 10 min  | API et page de renvoi               |
| `password-reset-request` | 5                   | 10 min  | Page de demande de réinitialisation |
| `password-reset-confirm` | 10                  | 10 min  | Page de réinitialisation            |

La politique `register` est confirmée sur l'API ; son application au POST Razor `/Inscription` n'est pas démontrée par le PageModel et le fichier de vue correspondant n'est pas disponible dans cet export. À vérifier lors du contrôle final, sans prétendre que les deux parcours ont la même limite. Le rate limiting n'est pas global à toutes les routes et ne remplace pas le verrouillage Identity (5 échecs, 15 minutes).

`DeletionQuotaService` applique un quota métier distinct aux suppressions de tournois et d'événements concernées : trois suppressions réussies par Player sur une fenêtre glissante de 60 secondes, Admin exempté. Le compteur en mémoire est partagé entre les opérations concernées, protégé par un verrou par utilisateur ; le refus renvoie 429 avec `Retry-After`. Le compteur est perdu au redémarrage et n'est pas distribué entre plusieurs instances. Ce mécanisme n'est pas une protection globale contre le déni de service.

## 5. Validation des données et concurrence

Les DTO et PageModels valident les champs attendus ; les contrôleurs et services appliquent les règles métier indépendamment de l'interface. Les contrôles concernent notamment longueurs, dates, capacité, visibilité, appartenance et état des compétitions. Razor encode les sorties ordinaires ; cela ne garantit pas la sûreté de toutes les insertions HTML JavaScript, qui nécessitent un contrôle dédié. EF Core utilise LINQ et les opérations du contexte pour les accès relevés ; les requêtes SQL explicites doivent rester paramétrées.

Exemple : `TournamentRegistrationService.RegisterAsync` ouvre une transaction ReadCommitted, verrouille la ligne du tournoi avec `SELECT ... FOR UPDATE`, puis vérifie accessibilité, simulation, délai, doublon et capacité avant insertion et commit. Une contrainte d'unicité du couple tournoi-joueur complète le contrôle. Les opérations refusées ne doivent pas créer d'inscription. `AppDbContext` contient des clés, relations, index et contraintes de vérification ; les migrations doivent être appliquées pour rendre ces contraintes effectives dans PostgreSQL.

Les notes LiteDB ne passent pas par EF Core : les autorisations Admin et les limites du service restent indispensables. Les limites relevées sont 100 caractères pour le titre et 5 000 pour le contenu.

## 6. Secrets, transport et persistance

La connexion PostgreSQL provient de la configuration `ConnectionStrings:DefaultConnection`. Les identifiants de base, secrets SMTP et mots de passe du certificat ne doivent pas être intégrés aux documents, captures ou dépôt. `DataProtection:KeysPath`, lorsqu'il est renseigné hors Testing, doit être absolu et permet la persistance des clés sur disque. La configuration ne démontre pas un chiffrement explicite des clés au repos : protéger les permissions et les sauvegardes.

Le déploiement local documenté utilise HTTPS, un certificat monté en lecture seule, un port publié sur la boucle locale et des volumes distincts pour notes et clés. Le conteneur runtime utilise un utilisateur non privilégié selon le Dockerfile. `SmtpEmailSender` choisit TLS implicite (`SslOnConnect`) ou STARTTLS obligatoire (`StartTls`) selon la configuration. Les tests d'envoi réel restent distincts de la lecture du code.

Les fichiers `.gitignore` et `.dockerignore` ainsi que l'historique Git doivent être contrôlés avant publication ; leur contenu effectif n'est pas confirmé dans cet export. Voir les documents Docker et maintenance pour les sauvegardes et restaurations. Un volume persistant ne constitue pas une sauvegarde indépendante.

## 7. Contrôles de sécurité et preuves

| Contrôle                                        | Résultat attendu lors du contrôle final                     |
| ----------------------------------------------- | ----------------------------------------------------------- |
| Requête API protégée sans authentification      | Refus ou comportement d'authentification prévu              |
| Player vers administration                      | Refus côté serveur                                          |
| Écriture API avec jeton CSRF absent ou invalide | Refus, aucune mutation                                      |
| Tentatives dépassant la limite HTTP             | HTTP 429 sur la politique concernée                         |
| Accès à une compétition masquée d'autrui        | Ressource non exposée au Player non autorisé                |
| Inscription concurrente au-delà de la capacité  | Pas de dépassement ni de doublon                            |
| En-têtes HTTPS                                  | Valeurs configurées présentes selon chemin et environnement |
| Données sensibles dans les preuves              | Aucune valeur de secret, cookie ou jeton diffusée           |

Les sources de tests `NegativeSecurityAndValidationTests.cs`, `AdministrationSecurityTests.cs`, `SecurityStampTests.cs`, `TournamentRegistrationTests.cs` sont présentes dans `Esportify.Api.Tests/`. Relever les résultats réels lors de la campagne finale, sur une base de test dédiée. Éviter de reproduire les mêmes captures dans plusieurs dossiers : privilégier une sortie de tests et une preuve pertinente de refus ou d'en-têtes. Aucun test d'intrusion, de charge, de restauration ou audit de dépendances n'a été exécuté ici.

## 8. Limites et sources

Sources relues : `backend/Program.cs`, `Controllers/SecurityController.cs`, contrôleurs de compétitions, `Services/DeletionQuotaService.cs`, `Services/TournamentRegistrationService.cs`, `Services/SmtpEmailSender.cs`, `Data/AppDbContext.cs` et `backend/Dockerfile`. Le périmètre est celui du code exporté, pas une certification de l'installation réelle. Les limites restantes sont notamment la CSP minimale, le rate limiting local, l'absence de preuve d'une protection MFA, la configuration effective des secrets et des exclusions Git/Docker, et la validation finale des protections en exécution. Les mesures relevées réduisent les risques sans garantir l'absence de vulnérabilité.

---

<!-- ESPORTIFY-CLOTURE-SECURITE-DEBUT -->

## Bilan des validations de sécurité et de production

Les résultats suivants correspondent aux contrôles
réalisés avant la clôture documentaire du projet.

Les audits externes de production datent du 27 novembre 2026.

| Contrôle | Résultat constaté |
|---|---|
| Qualys SSL Labs | A+ |
| Mozilla Observatory | A+ (120/100) |
| Internet.nl | 55 % |
| OWASP ZAP — alertes élevées | 0 |
| OWASP ZAP — alertes moyennes | 0 |
| OWASP ZAP — alertes faibles | 0 |
| OWASP ZAP — alertes informatives | 6 |
| PostgreSQL | 15 migrations validées |
| Sauvegarde et restauration PostgreSQL | Validées lors des contrôles réalisés |
| Docker | Services opérationnels |
| Performances des pages publiques | 37 à 149 ms depuis le serveur |

### Contrôles complémentaires

| Contrôle | Résultat historique |
|---|---|
| Gitleaks | Aucun secret détecté dans le périmètre analysé |
| Audit NuGet local | Aucune vulnérabilité signalée |
| Audit NPM local | Aucune vulnérabilité signalée |
| GitHub Actions — 28 novembre 2026 | Réussite |

### Périmètre des audits

- SSL Labs : configuration TLS et certificat HTTPS.
- Mozilla Observatory : protections et en-têtes HTTP.
- Internet.nl : conformité aux standards Internet.
- OWASP ZAP : analyse dynamique dans le périmètre testé.
- Gitleaks : recherche de secrets.
- NuGet et NPM : vulnérabilités connues des dépendances.

Les performances indiquées correspondent aux mesures
réalisées depuis le serveur.

Elles ne constituent pas une mesure universelle
de l'expérience de tous les utilisateurs.

### Limites identifiées

Le résultat Internet.nl de 55 % s'explique notamment
par l'absence d'IPv6 et de DNSSEC dans la configuration
d'hébergement et de domaine retenue.

Les résultats des audits doivent être interprétés
selon leur périmètre, leur date et leurs méthodes de contrôle.

Un audit ne garantit pas une absence totale
de vulnérabilités.

Les campagnes de validation n'ont pas été relancées
uniquement pour la clôture documentaire.

Les corrections CI du 28 novembre concernent
l'environnement de validation et les tests,
sans modification du déploiement AWS.

### Outils de référence

- [SSL Labs](https://www.ssllabs.com/ssltest/)
- [Mozilla HTTP Observatory](https://developer.mozilla.org/en-US/observatory)
- [Internet.nl](https://internet.nl/)
- [OWASP ZAP](https://www.zaproxy.org/)
- [Gitleaks](https://github.com/gitleaks/gitleaks)
- [Validation GitHub Actions](https://github.com/Zero1366/EsportifyPlus/actions/runs/46194868806)

### Décision de clôture

Les résultats existants sont conservés comme preuves
datées de validation.

Les vérifications ultérieures devront être motivées
par une évolution technique, un incident,
une vulnérabilité identifiée ou un besoin de maintenance.

<!-- ESPORTIFY-CLOTURE-SECURITE-FIN -->

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
