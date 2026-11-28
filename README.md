
# Esportify+

<!-- ESPORTIFY-NAVIGATION-DEBUT -->

## Accès rapide au projet

Ce portail permet de consulter directement les ressources
fonctionnelles et techniques d'Esportify+.

| Ressource | Accès |
|---|---|
| Application en production | [Ouvrir Esportify+](https://esportify.duckdns.org/) |
| Code source | [Application ASP.NET Core](backend/) |
| Tests automatisés | [Projet xUnit](Esportify.Api.Tests/) |
| Intégration continue | [GitHub Actions](https://github.com/Zero1366/EsportifyPlus/actions) |
| Workflow CI | [Configuration YAML](.github/workflows/ci.yml) |
| Documentation | [Explorer les documents](Documents/) |

## Résultats techniques de référence

| Contrôle | Résultat | Date |
|---|---|---|
| SSL Labs | A+ | 27/11/2026 |
| Mozilla Observatory | A+ (120/100) | 27/11/2026 |
| OWASP ZAP | 0 alerte élevée, moyenne ou faible | 27/11/2026 |
| Internet.nl | 55 % | 27/11/2026 |
| PostgreSQL | 15 migrations | 27/11/2026 |
| GitHub Actions | 275/275 tests réussis | 28/11/2026 |
| Construction Docker en CI | Réussie | 28/11/2026 |

Ces résultats correspondent aux validations historiques
et à leurs périmètres respectifs.

## Navigation documentaire

Sélectionnez une catégorie pour afficher les documents associés.

<details>
<summary><strong>Conception et frontend</strong> — 12 document(s)</summary>

Maquettes, interfaces et accessibilité

- [01 Analyse des besoins EsportifyPlus Uniforme Calibri Noir](Documents/01_Frontend/01_Analyse_Besoins/01_Analyse_des_besoins_EsportifyPlus_Uniforme_Calibri_Noir.docx)
- [03 Charte graphique EsportifyPlus](Documents/01_Frontend/03_Charte_Graphique/03_Charte_graphique_EsportifyPlus.docx)
- [04 HTML Razor EsportifyPlus](Documents/01_Frontend/04_HTML_Razor_CSS_SCSS/04_HTML_Razor_EsportifyPlus.docx)
- [05 JavaScript EsportifyPlus Alignement Corrige](Documents/01_Frontend/05_JavaScript/05_JavaScript_EsportifyPlus_Alignement_Corrige.docx)
- [05 Schema JavaScript EsportifyPlus Flux Clairs](Documents/01_Frontend/05_JavaScript/05_Schema_JavaScript_EsportifyPlus_Flux_Clairs.pdf)
- [06 Responsive EsportifyPlus Modele](Documents/01_Frontend/06_Responsive/06_Responsive_EsportifyPlus_Modele.docx)
- [07 Accessibilite](Documents/01_Frontend/07_Accessibilite/07_Accessibilite.docx)
- [09 Test validation modele vierge](Documents/01_Frontend/09_Tests_Validation/09_Test_validation_modele_vierge.docx)
- [10 Atlas visuel EsportifyPlus](Documents/01_Frontend/10_Captures_Preuves/10_Atlas_visuel_EsportifyPlus.pdf)
- [EsportifyPlus Guide accessibilite plan technique ameliore](Documents/01_Frontend/11_Aide_Accessibilite/EsportifyPlus_Guide_accessibilite_plan_technique_ameliore.pdf)
- [Architecture front-end — Esportify+](Documents/01_Frontend/12_Architecture/Architecture_frontend.md)
- [Historique EsportifyPlus document corrige](Documents/01_Frontend/Historique_EsportifyPlus_document_corrige.docx)

</details>

<details>
<summary><strong>Architecture technique</strong> — 2 document(s)</summary>

Organisation du code et des composants

- [Architecture front-end — Esportify+](Documents/01_Frontend/12_Architecture/Architecture_frontend.md)
- [Esportify+ — Architecture back-end](Documents/02_Backend/01_Architecture/Architecture_Technique.md)

</details>

<details>
<summary><strong>Bases de données</strong> — 2 document(s)</summary>

Modélisation, PostgreSQL et migrations

- [Esportify+ — Dictionnaire des données](Documents/02_Backend/04_PostgreSQL_EFCore/Dictionnaire_Donnees.md)
- [Esportify+ — PostgreSQL et migrations EF Core](Documents/02_Backend/04_PostgreSQL_EFCore/PostgreSQL_Migrations.md)

</details>

<details>
<summary><strong>Sécurité</strong> — 5 document(s)</summary>

Authentification, autorisations et audits

- [Esportify+ — Authentification et autorisations](Documents/02_Backend/06_Authentification_Autorisations/Authentification_Autorisations.md)
- [Esportify+ — Sécurité du back-end](Documents/02_Backend/07_Securite/Securite_Backend_EsportifyPlus.md)
- [Esportify+ — Authentification et autorisations](Documents/02_Backend/14_Securite/Authentification_Autorisations.md)
- [Esportify+ — Matrice des permissions](Documents/02_Backend/14_Securite/Matrice_Permissions.md)
- [Esportify+ — Protections applicatives](Documents/02_Backend/14_Securite/Protections_Application.md)

</details>

<details>
<summary><strong>Tests et validation</strong> — 5 document(s)</summary>

Scénarios, résultats et contrôles automatisés

- [09 Test validation modele vierge](Documents/01_Frontend/09_Tests_Validation/09_Test_validation_modele_vierge.docx)
- [Esportify+ — Tests et validation du back-end](Documents/02_Backend/08_Tests_Validation/Tests_Validation_Backend.md)
- [Résultats des tests — Esportify+](Documents/02_Backend/Tests/Resultats_Tests.md)
- [Tests automatisés — Esportify+](Documents/02_Backend/Tests/Tests_automatises.md)
- [Tests manuels — Esportify+](Documents/02_Backend/Tests/Tests_Manuels.md)

</details>

<details>
<summary><strong>Git et intégration continue</strong> — 5 document(s)</summary>

Git, GitHub Actions, Repomix et Gitleaks

- [Gestion des versions](Documents/02_Backend/13_Git_GitHub/Gestion_Versions.md)
- [Gestion des versions et intégration continue](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md)
- [Methode de publication](Documents/02_Backend/13_Git_GitHub/Methode_Publication.md)
- [Preuves Git et GitHub](Documents/02_Backend/13_Git_GitHub/Preuves_GitHub.md)
- [Publication GitHub](Documents/02_Backend/13_Git_GitHub/Publication_GitHub.md)

</details>

<details>
<summary><strong>Infrastructure et déploiement</strong> — 3 document(s)</summary>

Docker, AWS et environnement de production

- [09 — Docker et déploiement — Esportify+](Documents/02_Backend/09_Deploiement_Docker/09_Docker_Deploiement_Complet.md)
- [Esportify+ — Commandes techniques](Documents/02_Backend/12_Docker/Commandes_Techniques.md)
- [Esportify+ — Déploiement Docker](Documents/02_Backend/12_Docker/Deploiement_Docker.md)

</details>

<details>
<summary><strong>Preuves et certification</strong> — 2 document(s)</summary>

Documents et preuves de réalisation

- [10 Atlas visuel EsportifyPlus](Documents/01_Frontend/10_Captures_Preuves/10_Atlas_visuel_EsportifyPlus.pdf)
- [Preuves Git et GitHub](Documents/02_Backend/13_Git_GitHub/Preuves_GitHub.md)

</details>

## Index des schémas techniques

Les diagrammes sont consultables directement dans GitHub.

11 diagrammes Mermaid recensés.

<details>
<summary><strong>Gestion des versions et int&#233;gration continue</strong> — 11 schéma(s)</summary>

[Ouvrir le document complet](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md)

- [1. 3. Gestion des versions](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md#3-gestion-des-versions)
- [2. 4. Sécurité du dépôt](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md#4-s%C3%A9curit%C3%A9-du-d%C3%A9p%C3%B4t)
- [3. 6. Pipeline de validation](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md#6-pipeline-de-validation)
- [4. 7. Isolation PostgreSQL](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md#7-isolation-postgresql)
- [5. Cycle de vie du test P04](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md#cycle-de-vie-du-test-p04)
- [6. 11. Déploiement](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md#11-d%C3%A9ploiement)
- [7. Diagramme de fonctionnement](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md)
- [8. Diagramme de fonctionnement](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md)
- [9. Diagramme de fonctionnement](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md)
- [10. Diagramme de diagnostic et de validation](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md)
- [11. H. Synthèse du cycle de développement](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md)

</details>

## Catalogue documentaire complet

<details>
<summary>Afficher tous les documents (39)</summary>

| Document | Emplacement |
|---|---|
| [01 Analyse des besoins EsportifyPlus Uniforme Calibri Noir](Documents/01_Frontend/01_Analyse_Besoins/01_Analyse_des_besoins_EsportifyPlus_Uniforme_Calibri_Noir.docx) | Documents/01_Frontend/01_Analyse_Besoins |
| [03 Charte graphique EsportifyPlus](Documents/01_Frontend/03_Charte_Graphique/03_Charte_graphique_EsportifyPlus.docx) | Documents/01_Frontend/03_Charte_Graphique |
| [04 HTML Razor EsportifyPlus](Documents/01_Frontend/04_HTML_Razor_CSS_SCSS/04_HTML_Razor_EsportifyPlus.docx) | Documents/01_Frontend/04_HTML_Razor_CSS_SCSS |
| [05 JavaScript EsportifyPlus Alignement Corrige](Documents/01_Frontend/05_JavaScript/05_JavaScript_EsportifyPlus_Alignement_Corrige.docx) | Documents/01_Frontend/05_JavaScript |
| [05 Schema JavaScript EsportifyPlus Flux Clairs](Documents/01_Frontend/05_JavaScript/05_Schema_JavaScript_EsportifyPlus_Flux_Clairs.pdf) | Documents/01_Frontend/05_JavaScript |
| [06 Responsive EsportifyPlus Modele](Documents/01_Frontend/06_Responsive/06_Responsive_EsportifyPlus_Modele.docx) | Documents/01_Frontend/06_Responsive |
| [07 Accessibilite](Documents/01_Frontend/07_Accessibilite/07_Accessibilite.docx) | Documents/01_Frontend/07_Accessibilite |
| [09 Test validation modele vierge](Documents/01_Frontend/09_Tests_Validation/09_Test_validation_modele_vierge.docx) | Documents/01_Frontend/09_Tests_Validation |
| [10 Atlas visuel EsportifyPlus](Documents/01_Frontend/10_Captures_Preuves/10_Atlas_visuel_EsportifyPlus.pdf) | Documents/01_Frontend/10_Captures_Preuves |
| [EsportifyPlus Guide accessibilite plan technique ameliore](Documents/01_Frontend/11_Aide_Accessibilite/EsportifyPlus_Guide_accessibilite_plan_technique_ameliore.pdf) | Documents/01_Frontend/11_Aide_Accessibilite |
| [Architecture front-end — Esportify+](Documents/01_Frontend/12_Architecture/Architecture_frontend.md) | Documents/01_Frontend/12_Architecture |
| [Historique EsportifyPlus document corrige](Documents/01_Frontend/Historique_EsportifyPlus_document_corrige.docx) | Documents/01_Frontend |
| [Esportify+ — Architecture back-end](Documents/02_Backend/01_Architecture/Architecture_Technique.md) | Documents/02_Backend/01_Architecture |
| [Esportify+ — Comprendre les mécanismes des règles métier](Documents/02_Backend/02_Analyse_Regles_Metier/Regles_Metier.md) | Documents/02_Backend/02_Analyse_Regles_Metier |
| [Esportify+ — Dictionnaire des données](Documents/02_Backend/04_PostgreSQL_EFCore/Dictionnaire_Donnees.md) | Documents/02_Backend/04_PostgreSQL_EFCore |
| [Esportify+ — PostgreSQL et migrations EF Core](Documents/02_Backend/04_PostgreSQL_EFCore/PostgreSQL_Migrations.md) | Documents/02_Backend/04_PostgreSQL_EFCore |
| [C# et ASP.NET Core — Fonctionnement du back-end Esportify+](Documents/02_Backend/05_CSharp_ASPNET_API/CSharp_ASPNET_Core_API.md) | Documents/02_Backend/05_CSharp_ASPNET_API |
| [# Esportify+ — Inventaire des routes HTTP](Documents/02_Backend/05_CSharp_ASPNET_API/Inventaire_Routes_HTTP.md) | Documents/02_Backend/05_CSharp_ASPNET_API |
| [Esportify+ — Authentification et autorisations](Documents/02_Backend/06_Authentification_Autorisations/Authentification_Autorisations.md) | Documents/02_Backend/06_Authentification_Autorisations |
| [Esportify+ — Sécurité du back-end](Documents/02_Backend/07_Securite/Securite_Backend_EsportifyPlus.md) | Documents/02_Backend/07_Securite |
| [Esportify+ — Tests et validation du back-end](Documents/02_Backend/08_Tests_Validation/Tests_Validation_Backend.md) | Documents/02_Backend/08_Tests_Validation |
| [09 — Docker et déploiement — Esportify+](Documents/02_Backend/09_Deploiement_Docker/09_Docker_Deploiement_Complet.md) | Documents/02_Backend/09_Deploiement_Docker |
| [10 — Maintenance et commandes — Esportify+](Documents/02_Backend/10_Maintenance_Commandes/10_Maintenance_Commandes_EsportifyPlus.md) | Documents/02_Backend/10_Maintenance_Commandes |
| [Esportify+ — Inventaire des opérations CRUD](Documents/02_Backend/11_CRUD/Inventaire_Crud.md) | Documents/02_Backend/11_CRUD |
| [Esportify+ — Commandes techniques](Documents/02_Backend/12_Docker/Commandes_Techniques.md) | Documents/02_Backend/12_Docker |
| [Esportify+ — Déploiement Docker](Documents/02_Backend/12_Docker/Deploiement_Docker.md) | Documents/02_Backend/12_Docker |
| [Gestion des versions](Documents/02_Backend/13_Git_GitHub/Gestion_Versions.md) | Documents/02_Backend/13_Git_GitHub |
| [Gestion des versions et intégration continue](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md) | Documents/02_Backend/13_Git_GitHub |
| [Methode de publication](Documents/02_Backend/13_Git_GitHub/Methode_Publication.md) | Documents/02_Backend/13_Git_GitHub |
| [Preuves Git et GitHub](Documents/02_Backend/13_Git_GitHub/Preuves_GitHub.md) | Documents/02_Backend/13_Git_GitHub |
| [Publication GitHub](Documents/02_Backend/13_Git_GitHub/Publication_GitHub.md) | Documents/02_Backend/13_Git_GitHub |
| [Esportify+ — Authentification et autorisations](Documents/02_Backend/14_Securite/Authentification_Autorisations.md) | Documents/02_Backend/14_Securite |
| [Esportify+ — Matrice des permissions](Documents/02_Backend/14_Securite/Matrice_Permissions.md) | Documents/02_Backend/14_Securite |
| [Esportify+ — Protections applicatives](Documents/02_Backend/14_Securite/Protections_Application.md) | Documents/02_Backend/14_Securite |
| [Esportify+ — Sauvegarde et restauration](Documents/02_Backend/Sauvegarde%20et%20restauration/Sauvegarde_Restauration.md) | Documents/02_Backend/Sauvegarde et restauration |
| [Résultats des tests — Esportify+](Documents/02_Backend/Tests/Resultats_Tests.md) | Documents/02_Backend/Tests |
| [Tests automatisés — Esportify+](Documents/02_Backend/Tests/Tests_automatises.md) | Documents/02_Backend/Tests |
| [Tests manuels — Esportify+](Documents/02_Backend/Tests/Tests_Manuels.md) | Documents/02_Backend/Tests |
| [Sommaire documentaire](Documents/README_Documentation.md) | Documents |

</details>

[Retour aux accès rapides](#accès-rapide-au-projet)

<!-- ESPORTIFY-NAVIGATION-FIN -->

<!-- ESPORTIFY-BADGES-DEBUT -->

## Technologies et outils cliquables

Cliquez sur un badge pour consulter la documentation officielle.

**Backend et accès aux données**

[![C#](https://img.shields.io/badge/C%23-512BD4?style=flat-square)](https://learn.microsoft.com/dotnet/csharp/) [![.NET](https://img.shields.io/badge/.NET-512BD4?style=flat-square)](https://dotnet.microsoft.com/) [![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-512BD4?style=flat-square)](https://learn.microsoft.com/aspnet/core/) [![Razor Pages](https://img.shields.io/badge/Razor%20Pages-512BD4?style=flat-square)](https://learn.microsoft.com/aspnet/core/razor-pages/) [![ASP.NET Core Identity](https://img.shields.io/badge/ASP.NET%20Core%20Identity-512BD4?style=flat-square)](https://learn.microsoft.com/aspnet/core/security/authentication/identity) [![Entity Framework Core](https://img.shields.io/badge/Entity%20Framework%20Core-512BD4?style=flat-square)](https://learn.microsoft.com/ef/core/) [![Npgsql](https://img.shields.io/badge/Npgsql-336791?style=flat-square)](https://www.npgsql.org/) [![PostgreSQL](https://img.shields.io/badge/PostgreSQL-336791?style=flat-square)](https://www.postgresql.org/) [![LiteDB](https://img.shields.io/badge/LiteDB-367C54?style=flat-square)](https://www.litedb.org/) [![pgAdmin](https://img.shields.io/badge/pgAdmin-336791?style=flat-square)](https://www.pgadmin.org/)

**Frontend**

[![HTML](https://img.shields.io/badge/HTML-E34F26?style=flat-square)](https://developer.mozilla.org/fr/docs/Web/HTML) [![CSS](https://img.shields.io/badge/CSS-1572B6?style=flat-square)](https://developer.mozilla.org/fr/docs/Web/CSS) [![JavaScript](https://img.shields.io/badge/JavaScript-A58A00?style=flat-square)](https://developer.mozilla.org/fr/docs/Web/JavaScript) [![Bootstrap](https://img.shields.io/badge/Bootstrap-7952B3?style=flat-square)](https://getbootstrap.com/) [![Sass](https://img.shields.io/badge/Sass-CC6699?style=flat-square)](https://sass-lang.com/) [![Node.js](https://img.shields.io/badge/Node.js-339933?style=flat-square)](https://nodejs.org/) [![NPM](https://img.shields.io/badge/NPM-CB3837?style=flat-square)](https://docs.npmjs.com/)

**Conception et développement**

[![Visual Studio](https://img.shields.io/badge/Visual%20Studio-5C2D91?style=flat-square)](https://visualstudio.microsoft.com/) [![Figma](https://img.shields.io/badge/Figma-475569?style=flat-square)](https://www.figma.com/) [![PowerShell](https://img.shields.io/badge/PowerShell-5391FE?style=flat-square)](https://learn.microsoft.com/powershell/) [![Markdown](https://img.shields.io/badge/Markdown-475569?style=flat-square)](https://commonmark.org/) [![Mermaid](https://img.shields.io/badge/Mermaid-475569?style=flat-square)](https://mermaid.js.org/) [![EditorConfig](https://img.shields.io/badge/EditorConfig-475569?style=flat-square)](https://editorconfig.org/)

**Versionnement et analyse du code**

[![Git](https://img.shields.io/badge/Git-F05032?style=flat-square)](https://git-scm.com/) [![GitHub](https://img.shields.io/badge/GitHub-24292F?style=flat-square)](https://github.com/) [![GitHub Actions](https://img.shields.io/badge/GitHub%20Actions-2088FF?style=flat-square)](https://docs.github.com/actions) [![GitHub CLI](https://img.shields.io/badge/GitHub%20CLI-24292F?style=flat-square)](https://cli.github.com/) [![Repomix](https://img.shields.io/badge/Repomix-475569?style=flat-square)](https://repomix.com/) [![Gitleaks](https://img.shields.io/badge/Gitleaks-475569?style=flat-square)](https://github.com/gitleaks/gitleaks) [![Roslyn](https://img.shields.io/badge/Roslyn-512BD4?style=flat-square)](https://github.com/dotnet/roslyn)

**Tests et qualité**

[![xUnit](https://img.shields.io/badge/xUnit-475569?style=flat-square)](https://xunit.net/) [![Coverlet](https://img.shields.io/badge/Coverlet-475569?style=flat-square)](https://github.com/coverlet-coverage/coverlet) [![NuGet](https://img.shields.io/badge/NuGet-004880?style=flat-square)](https://www.nuget.org/) [![dotnet format](https://img.shields.io/badge/dotnet%20format-512BD4?style=flat-square)](https://learn.microsoft.com/dotnet/core/tools/dotnet-format)

**Infrastructure**

[![Docker](https://img.shields.io/badge/Docker-2496ED?style=flat-square)](https://docs.docker.com/) [![Docker Compose](https://img.shields.io/badge/Docker%20Compose-2496ED?style=flat-square)](https://docs.docker.com/compose/) [![AWS EC2](https://img.shields.io/badge/AWS%20EC2-B66D00?style=flat-square)](https://aws.amazon.com/ec2/) [![Ubuntu](https://img.shields.io/badge/Ubuntu-E95420?style=flat-square)](https://ubuntu.com/) [![Nginx](https://img.shields.io/badge/Nginx-009639?style=flat-square)](https://nginx.org/) [![OpenSSH](https://img.shields.io/badge/OpenSSH-475569?style=flat-square)](https://www.openssh.com/) [![DuckDNS](https://img.shields.io/badge/DuckDNS-367C54?style=flat-square)](https://www.duckdns.org/) [![Brevo](https://img.shields.io/badge/Brevo-00875A?style=flat-square)](https://www.brevo.com/)

**Audits de sécurité**

[![SSL Labs](https://img.shields.io/badge/SSL%20Labs-16845B?style=flat-square)](https://www.ssllabs.com/ssltest/) [![Mozilla Observatory](https://img.shields.io/badge/Mozilla%20Observatory-16845B?style=flat-square)](https://developer.mozilla.org/en-US/observatory) [![Internet.nl](https://img.shields.io/badge/Internet.nl-475569?style=flat-square)](https://internet.nl/) [![OWASP ZAP](https://img.shields.io/badge/OWASP%20ZAP-475569?style=flat-square)](https://www.zaproxy.org/)

### Consulter le projet

- [Acces rapide au projet](#acc%C3%A8s-rapide-au-projet)
- [Consulter les documents techniques](#navigation-documentaire)
- [Consulter les schemas techniques](#index-des-sch%C3%A9mas-techniques)
- [Consulter le catalogue complet](#catalogue-documentaire-complet)
- [Consulter les descriptions des outils](#r%C3%A9f%C3%A9rences-techniques-officielles)

<!-- ESPORTIFY-BADGES-FIN -->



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
