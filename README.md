
# Esportify+

## Présentation du projet

Esportify+ est une application web de gestion de compétitions et d'événements communautaires.

Elle permet aux utilisateurs de consulter les compétitions, de s'inscrire aux événements proposés et de gérer leurs propres activités selon leurs autorisations.

Le projet a été développé dans le cadre de la préparation au titre professionnel Développeur Web et Web Mobile (DWWM).

## Technologies

### Front-end
- HTML5 et CSS3
- JavaScript
- Razor Pages
- Bootstrap 5.3.8
- SCSS / Sass

### Back-end
- C#
- ASP.NET Core 10
- ASP.NET Core Identity
- Entity Framework Core
- PostgreSQL
- LiteDB pour les notes administrateur

### Outils et services
- Visual Studio 2026
- Docker
- xUnit pour les tests automatisés
- Brevo via SMTP pour les e-mails transactionnels
- Git et GitHub

## Fonctionnalités

### Authentification et comptes
- Inscription et connexion des utilisateurs
- Confirmation des adresses e-mail
- Récupération et réinitialisation du mot de passe
- Gestion des rôles Admin et Player
- Gestion des comptes utilisateurs
- Contrôles d'autorisation

### Tournois et compétitions
- Création de tournois
- Consultation des tournois
- Modification et suppression selon les règles métier
- Inscription et désinscription aux compétitions
- Gestion des places disponibles
- Organisation de tournois classiques et rapides
- Simulation de compétitions
- Gestion du cycle de vie des tournois
- Clôture et archivage

### Événements communautaires
- Création et gestion d'événements
- Participation aux événements
- Gestion des inscriptions
- Clôture des événements
- Consultation et gestion des archives
- Contrôle de la visibilité publique des archives

### Administration
- Gestion des utilisateurs selon les autorisations
- Consultation des informations administratives
- Notes internes stockées avec LiteDB
- Gestion des archives
- Protection des opérations sensibles

### Interface
- Interface responsive
- Navigation adaptée aux différents utilisateurs
- Options d'accessibilité
- Gestion des états et messages utilisateur
- Interface basée sur Bootstrap et SCSS

## Architecture technique

L'application utilise ASP.NET Core 10 pour le traitement des requêtes et l'application des règles métier.

Les données principales sont stockées dans PostgreSQL et accessibles via Entity Framework Core.

ASP.NET Core Identity assure la gestion des comptes, des rôles et de l'authentification.

LiteDB est utilisé pour le stockage des notes administratives.

L'envoi des e-mails repose sur un service SMTP configurable. Brevo est le fournisseur utilisé pour les e-mails transactionnels.

L'application peut être exécutée localement avec .NET ou dans un conteneur Docker.

## Installation et exécution locale

### Prérequis

- SDK .NET 10
- PostgreSQL
- Git
- Docker Desktop pour l'exécution en conteneur
- Node.js et npm pour les opérations Sass, si nécessaire

Une configuration locale valide est nécessaire pour les chaînes de connexion PostgreSQL.

Les paramètres SMTP sont nécessaires pour l'envoi réel des e-mails.

Les mots de passe, certificats HTTPS, bases locales et configurations privées ne sont pas fournis dans le dépôt GitHub.

### Récupération du projet

```powershell
git clone https://github.com/Zero1366/EsportifyPlus.git
cd EsportifyPlus
```

L'accès au dépôt nécessite une autorisation GitHub tant que celui-ci est privé.

### Restauration et compilation

Depuis la racine du projet :

```powershell
dotnet restore .\Esportify.Api.slnx
dotnet build .\Esportify.Api.slnx
```

### Configuration PostgreSQL

L'application nécessite une instance PostgreSQL accessible avec une base de données et un utilisateur disposant des autorisations nécessaires.

La chaîne de connexion doit être fournie par une configuration locale sécurisée ou par des variables d'environnement.

Les migrations Entity Framework Core sont présentes dans le projet.

La configuration exacte dépend de l'environnement d'exécution.

Ne jamais publier de mot de passe réel dans le code source ou dans un fichier suivi par Git.

### Exécution avec .NET

Une fois PostgreSQL et les paramètres locaux correctement configurés :

```powershell
dotnet run --project .\backend\Esportify.Api.csproj
```

L'adresse d'accès dépend de la configuration ASP.NET Core de l'environnement local.

### Compilation des fichiers SCSS

Depuis le dossier backend :

```powershell
cd backend
npx sass --watch wwwroot/scss:wwwroot/css --no-source-map
```

Les styles doivent être modifiés dans les fichiers sources SCSS, puis recompilés. Les fichiers CSS générés ne doivent pas être modifiés manuellement.

## Exécution avec Docker

Le projet contient un Dockerfile dans le dossier backend.

### Construction de l'image

Depuis la racine du projet :

```powershell
cd backend
docker build -t esportify-plus:latest .
```

### Configuration du conteneur

L'exécution nécessite notamment :

- Une connexion PostgreSQL valide
- La configuration des variables d'environnement
- Des volumes persistants pour les données nécessaires
- Un certificat HTTPS si le conteneur doit exposer HTTPS
- Une configuration adaptée des ports

Le déploiement local validé utilise le conteneur `esportify-plus`, avec accès HTTPS sur :

https://localhost:8443

Cette adresse correspond à l'environnement local de validation et non à un site Internet public.

Les certificats et identifiants nécessaires ne sont pas publiés.

## Tests automatisés

Les tests sont développés avec xUnit.

Le projet de tests se trouve dans :

`Esportify.Api.Tests/Esportify.Api.Tests.csproj`

Les tests couvrent notamment :

- Authentification et comptes
- Autorisations
- Gestion des tournois
- Gestion des inscriptions
- Événements communautaires
- Règles métier
- Sécurité
- Gestion des archives
- Scénarios d'intégration

### Base PostgreSQL de test

Les tests d'intégration utilisent une base dédiée :

`esportify_test`

Cette base doit être distincte de la base applicative principale.

Les vérifications d'isolation empêchent l'utilisation accidentelle d'une base non autorisée pour les opérations de test concernées.

### Exécution

Depuis la racine du projet :

```powershell
dotnet test .\Esportify.Api.Tests\Esportify.Api.Tests.csproj --no-restore
```

L'exécution complète de certains tests d'intégration nécessite une base PostgreSQL de test correctement préparée et les paramètres d'environnement correspondants.

La campagne finale de validation a été exécutée séquentiellement.

**Résultat de validation : 275 tests réussis sur 275.**

## Sécurité

Plusieurs mécanismes de sécurité sont intégrés :

- Authentification avec ASP.NET Core Identity
- Autorisation selon les rôles
- Contrôles d'accès aux opérations sensibles
- Protection antiforgery contre les requêtes CSRF
- Configuration de sécurité des cookies
- Limitation des tentatives de connexion
- Limitation de certaines requêtes
- Validation des données
- Vérification de l'isolation des bases de test

Les secrets applicatifs doivent être configurés en dehors du dépôt GitHub.

## Documentation

La documentation technique et les ressources de préparation sont organisées dans le dossier `Documents`.

### Front-end

`Documents/01_Frontend`

Architecture front-end, interface utilisateur, accessibilité, parcours et maquettes.

### Back-end

`Documents/02_Backend`

Architecture ASP.NET Core, CRUD, PostgreSQL, sécurité, tests, Docker et Git/GitHub.

### Ressources d'examen

`Documents/03_Ressources_Examen`

Inventaires, éléments de préparation, captures et références utiles pour le DWWM.

La documentation technique et les preuves de validation sont organisées dans les dossiers dédiés.

## Publication GitHub

Le projet est versionné avec Git et publié sur GitHub.

Dépôt :

https://github.com/Zero1366/EsportifyPlus

Branche principale : `main`

Le dépôt contient le code de l'application, le projet de tests et les ressources documentaires sélectionnées.

Les fichiers sensibles, bases de données locales, certificats et sauvegardes privées sont exclus de la publication.

## État du projet

La version actuelle a fait l'objet d'une validation technique locale comprenant :

- Compilation de l'application
- Vérification des migrations PostgreSQL
- Exécution des tests automatisés
- Construction et lancement de l'image Docker
- Vérification de l'accès HTTPS local
- Vérification de l'authentification Admin et Player
- Vérification de la conservation des archives
- Vérification de la persistance des notes LiteDB après redémarrage

Le projet dispose d'un déploiement Docker local validé et d'un environnement de production sur AWS EC2.

Esportify+ est déployé sur AWS EC2 et accessible publiquement en HTTPS : https://esportify.duckdns.org.


---

## Déploiement en production

**Site public :** [Esportify+](https://esportify.duckdns.org)

L'environnement de production repose sur AWS EC2, Ubuntu,
Docker, Nginx, PostgreSQL, LiteDB et Brevo.

La base PostgreSQL n'est pas directement exposée sur Internet.
Les configurations sensibles sont conservées hors du dépôt GitHub.

## Bilan de validation technique

Résultats des campagnes des 27 et 28 novembre 2026.

| Contrôle | Résultat |
|---|---|
| Compilation Release .NET 10 | Réussie |
| Tests automatisés | 275/275 |
| Tests en échec | 0 |
| Taux de réussite | 100 % |
| Couverture des lignes | 28,77 % |
| Couverture des branches | 48,73 % |
| Conformité C# | Validée |
| Migrations EF Core en production | 15 |
| Vulnérabilités NuGet détectées | 0 |
| Vulnérabilités NPM détectées | 0 |
| Secrets détectés par Gitleaks | 0 |
| SSL Labs | A+ |
| Mozilla Observatory | A+ (120/100) |
| OWASP ZAP - alertes élevées | 0 |
| OWASP ZAP - alertes moyennes | 0 |
| OWASP ZAP - alertes faibles | 0 |
| OWASP ZAP - alertes informatives | 6 |
| Internet.nl | 55 % |
| Intégrité Git | Validée |
| Déploiement AWS | Opérationnel |

### Analyse statique

L'analyse Roslyn renforcée n'a relevé aucune erreur de compilation.

- Backend : 42 avertissements.
- Projet de tests incluant le backend : 134 avertissements.

Ces avertissements constituent des axes d'amélioration.

### Performances et limites

Les temps de réponse mesurés depuis le serveur étaient compris
entre 37 et 149 ms pour les pages publiques contrôlées.

L'absence d'IPv6 et de DNSSEC contribue au résultat Internet.nl.

Les résultats historiques de couverture et de nombre de tests
ne sont pas directement comparables à la dernière campagne.

Les audits de sécurité ne constituent pas une garantie absolue
d'absence de vulnérabilité.

## Intégration continue - GitHub Actions

[![CI](https://github.com/Zero1366/EsportifyPlus/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Zero1366/EsportifyPlus/actions/workflows/ci.yml)

Le workflow d'intégration continue est disponible dans :

`.github/workflows/ci.yml`

Il prévoit la compilation Release, les contrôles C#,
les audits de dépendances, les migrations PostgreSQL de test,
les tests automatisés et la construction Docker.

Les résultats réels sont consultables dans
[GitHub Actions](https://github.com/Zero1366/EsportifyPlus/actions).

Aucun déploiement automatique sur AWS n'est effectué.

## Livraison DWWM

La branche `main` contient les sources applicatives,
les tests automatisés et les ressources documentaires
destinées à la livraison du projet.


### Isolation PostgreSQL de la CI

Les migrations utilisent le rôle `esportify_owner`.

Les tests utilisent le rôle applicatif `esportify_app`,
sans privilèges de superutilisateur.

La base temporaire `esportify_test` est indépendante
de la production AWS.

---

<!-- ESPORTIFY-REFERENCES-OFFICIELLES-DEBUT -->

## Références techniques officielles

Les ressources suivantes correspondent aux technologies
et outils employés dans le cycle de développement,
de validation et de déploiement d'Esportify+.

### Backend et accès aux données

| Technologie | Documentation officielle | Fonction |
|---|---|---|
| C# | [Microsoft Learn](https://learn.microsoft.com/dotnet/csharp/) | Langage de développement |
| .NET | [dotnet.microsoft.com](https://dotnet.microsoft.com/) | Plateforme applicative |
| ASP.NET Core | [Microsoft Learn](https://learn.microsoft.com/aspnet/core/) | Framework web |
| Razor Pages | [Microsoft Learn](https://learn.microsoft.com/aspnet/core/razor-pages/) | Interfaces côté serveur |
| ASP.NET Core Identity | [Microsoft Learn](https://learn.microsoft.com/aspnet/core/security/authentication/identity) | Authentification et gestion des comptes |
| Entity Framework Core | [Microsoft Learn](https://learn.microsoft.com/ef/core/) | ORM et migrations |
| Npgsql | [npgsql.org](https://www.npgsql.org/) | Connexion .NET à PostgreSQL |
| PostgreSQL | [postgresql.org](https://www.postgresql.org/) | Base relationnelle |
| LiteDB | [litedb.org](https://www.litedb.org/) | Stockage documentaire |
| pgAdmin | [pgadmin.org](https://www.pgadmin.org/) | Administration PostgreSQL |

### Frontend

| Technologie | Documentation officielle | Fonction |
|---|---|---|
| HTML | [MDN](https://developer.mozilla.org/fr/docs/Web/HTML) | Structure des interfaces |
| CSS | [MDN](https://developer.mozilla.org/fr/docs/Web/CSS) | Présentation graphique |
| JavaScript | [MDN](https://developer.mozilla.org/fr/docs/Web/JavaScript) | Interactions côté client |
| Bootstrap | [getbootstrap.com](https://getbootstrap.com/) | Composants responsive |
| Sass | [sass-lang.com](https://sass-lang.com/) | Organisation des styles SCSS |
| Node.js | [nodejs.org](https://nodejs.org/) | Outils de développement frontend |
| NPM | [docs.npmjs.com](https://docs.npmjs.com/) | Gestion des dépendances |

### Conception et développement

| Outil | Ressource officielle | Fonction |
|---|---|---|
| Visual Studio | [visualstudio.microsoft.com](https://visualstudio.microsoft.com/) | Développement et débogage |
| Figma | [figma.com](https://www.figma.com/) | Conception des interfaces |
| PowerShell | [Microsoft Learn](https://learn.microsoft.com/powershell/) | Automatisation technique |
| Markdown | [CommonMark](https://commonmark.org/) | Documentation structurée |
| Mermaid | [mermaid.js.org](https://mermaid.js.org/) | Diagrammes techniques |
| EditorConfig | [editorconfig.org](https://editorconfig.org/) | Conventions de code |

### Versionnement et analyse du code

| Outil | Ressource officielle | Fonction |
|---|---|---|
| Git | [git-scm.com](https://git-scm.com/) | Gestion des versions |
| GitHub | [github.com](https://github.com/) | Hébergement du dépôt |
| GitHub Actions | [docs.github.com/actions](https://docs.github.com/actions) | Intégration continue |
| GitHub CLI | [cli.github.com](https://cli.github.com/) | Automatisation GitHub |
| Repomix | [repomix.com](https://repomix.com/) | Regroupement du contexte source |
| Gitleaks | [Dépôt officiel](https://github.com/gitleaks/gitleaks) | Détection de secrets |
| Roslyn | [Dépôt officiel](https://github.com/dotnet/roslyn) | Compilation et analyse C# |

### Tests et qualité

| Outil | Ressource officielle | Fonction |
|---|---|---|
| xUnit | [xunit.net](https://xunit.net/) | Tests automatisés |
| Coverlet | [Dépôt officiel](https://github.com/coverlet-coverage/coverlet) | Mesure de couverture |
| NuGet | [nuget.org](https://www.nuget.org/) | Gestion des packages .NET |
| dotnet format | [Microsoft Learn](https://learn.microsoft.com/dotnet/core/tools/dotnet-format) | Vérification du formatage |

### Infrastructure

| Technologie | Ressource officielle | Fonction |
|---|---|---|
| Docker | [docs.docker.com](https://docs.docker.com/) | Conteneurisation |
| Docker Compose | [Documentation officielle](https://docs.docker.com/compose/) | Organisation des services |
| AWS EC2 | [aws.amazon.com/ec2](https://aws.amazon.com/ec2/) | Hébergement |
| Ubuntu | [ubuntu.com](https://ubuntu.com/) | Environnement Linux |
| Nginx | [nginx.org](https://nginx.org/) | Reverse proxy |
| OpenSSH | [openssh.com](https://www.openssh.com/) | Administration distante |
| DuckDNS | [duckdns.org](https://www.duckdns.org/) | Nom de domaine |
| Brevo | [brevo.com](https://www.brevo.com/) | Courriels transactionnels |

### Audits de sécurité

| Outil | Ressource officielle | Périmètre |
|---|---|---|
| SSL Labs | [SSL Server Test](https://www.ssllabs.com/ssltest/) | TLS et HTTPS |
| Mozilla Observatory | [HTTP Observatory](https://developer.mozilla.org/en-US/observatory) | En-têtes HTTP |
| Internet.nl | [internet.nl](https://internet.nl/) | Standards Internet |
| OWASP ZAP | [zaproxy.org](https://www.zaproxy.org/) | Analyse dynamique |

Les références sont fournies pour faciliter la compréhension,
la maintenance et la reproduction de l'environnement technique.

Les outils d'analyse et de développement ne constituent pas
nécessairement des dépendances de production.

Les procédures détaillées de versionnement, d'analyse du dépôt
et d'intégration continue figurent dans la
[documentation Git et GitHub Actions](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md).

<!-- ESPORTIFY-REFERENCES-OFFICIELLES-FIN -->
