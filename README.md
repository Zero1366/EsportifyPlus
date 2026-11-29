
# Esportify+

<!-- ESPORTIFY-BADGES-DEBUT -->

<div align="center">

**Application web de gestion de compétitions esport**

[![Application en ligne](https://img.shields.io/static/v1?label=&message=Application%20en%20ligne&color=16845B&style=flat-square)](https://esportify.duckdns.org/)
[![275 sur 275 tests](https://img.shields.io/static/v1?label=&message=275%20sur%20275%20tests&color=16845B&style=flat-square)](Documents/02_Backend/Tests/Resultats_Tests.md)
[![SSL Labs A+](https://img.shields.io/static/v1?label=&message=SSL%20Labs%20A%2B&color=16845B&style=flat-square)](Documents/02_Backend/14_Securite/Protections_Application.md)
[![Intégration continue](https://github.com/Zero1366/EsportifyPlus/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Zero1366/EsportifyPlus/actions)

[![Validation de livraison](https://img.shields.io/static/v1?label=&message=Validation%20de%20livraison&color=B45309&style=flat-square)](Documents/03_Validation_Livraison/04_Bilan_Livraison.md)

</div>

---

## Explorer le projet

La documentation est organisée comme un classeur technique.

Sélectionnez une technologie ou une rubrique pour accéder
directement aux ressources correspondantes.

Les résultats présentés correspondent aux validations
documentées des 27 et 28 novembre 2026.

### 01 - Conception et interfaces

Maquettes, interfaces et accessibilité.

[![Maquettes](https://img.shields.io/static/v1?label=&message=Maquettes&color=7952B3&style=flat-square)](Documents/01_Frontend/10_Captures_Preuves/10_Atlas_visuel_EsportifyPlus.pdf) [![Frontend](https://img.shields.io/static/v1?label=&message=Frontend&color=7952B3&style=flat-square)](Documents/01_Frontend/) [![Accessibilité](https://img.shields.io/static/v1?label=&message=Accessibilit%C3%A9&color=7952B3&style=flat-square)](Documents/01_Frontend/07_Accessibilite/07_Accessibilite.docx) [![Bootstrap](https://img.shields.io/static/v1?label=&message=Bootstrap&color=7952B3&style=flat-square)](Documents/01_Frontend/04_HTML_Razor_CSS_SCSS/04_HTML_Razor_EsportifyPlus.docx) [![SCSS](https://img.shields.io/static/v1?label=&message=SCSS&color=7952B3&style=flat-square)](#compilation-des-fichiers-scss) [![JavaScript](https://img.shields.io/static/v1?label=&message=JavaScript&color=7952B3&style=flat-square)](Documents/01_Frontend/05_JavaScript/05_JavaScript_EsportifyPlus_Alignement_Corrige.docx)

[Consulter la rubrique complète](#rubrique-01)

### 02 - Développement applicatif

Architecture, services et règles métier.

[![Architecture](https://img.shields.io/static/v1?label=&message=Architecture&color=512BD4&style=flat-square)](Documents/02_Backend/01_Architecture/Architecture_Technique.md) [![C#](https://img.shields.io/static/v1?label=&message=C%23&color=512BD4&style=flat-square)](Documents/02_Backend/05_CSharp_ASPNET_API/CSharp_ASPNET_Core_API.md) [![ASP.NET Core](https://img.shields.io/static/v1?label=&message=ASP.NET%20Core&color=512BD4&style=flat-square)](Documents/02_Backend/05_CSharp_ASPNET_API/CSharp_ASPNET_Core_API.md) [![Razor Pages](https://img.shields.io/static/v1?label=&message=Razor%20Pages&color=512BD4&style=flat-square)](Documents/01_Frontend/04_HTML_Razor_CSS_SCSS/04_HTML_Razor_EsportifyPlus.docx) [![CRUD](https://img.shields.io/static/v1?label=&message=CRUD&color=512BD4&style=flat-square)](Documents/02_Backend/11_CRUD/Inventaire_Crud.md) [![Fonctionnalités](https://img.shields.io/static/v1?label=&message=Fonctionnalit%C3%A9s&color=512BD4&style=flat-square)](#fonctionnalit%C3%A9s) [![Code source](https://img.shields.io/static/v1?label=&message=Code%20source&color=512BD4&style=flat-square)](backend/)

[Consulter la rubrique complète](#rubrique-02)

### 03 - Gestion des données

Modélisation, migrations et persistance.

[![PostgreSQL](https://img.shields.io/static/v1?label=&message=PostgreSQL&color=336791&style=flat-square)](#procédure-postgresql-de-référence) [![Entity Framework Core](https://img.shields.io/static/v1?label=&message=Entity%20Framework%20Core&color=336791&style=flat-square)](#cp6-sql) [![Migrations](https://img.shields.io/static/v1?label=&message=Migrations&color=336791&style=flat-square)](Documents/02_Backend/04_PostgreSQL_EFCore/PostgreSQL_Migrations.md) [![LiteDB](https://img.shields.io/static/v1?label=&message=LiteDB&color=336791&style=flat-square)](#cp6-nosql) [![SQL](https://img.shields.io/static/v1?label=&message=SQL&color=336791&style=flat-square)](#cp6-sql)

[Consulter la rubrique complète](#rubrique-03)

### 04 - Sécurité et protections

Authentification, permissions et audits.

[![Authentification](https://img.shields.io/static/v1?label=&message=Authentification&color=16845B&style=flat-square)](Documents/02_Backend/) [![Identity](https://img.shields.io/static/v1?label=&message=Identity&color=16845B&style=flat-square)](Documents/02_Backend/) [![Autorisations](https://img.shields.io/static/v1?label=&message=Autorisations&color=16845B&style=flat-square)](Documents/02_Backend/14_Securite/Matrice_Permissions.md) [![Protections applicatives](https://img.shields.io/static/v1?label=&message=Protections%20applicatives&color=16845B&style=flat-square)](Documents/02_Backend/14_Securite/Protections_Application.md) [![SSL Labs](https://img.shields.io/static/v1?label=&message=SSL%20Labs&color=16845B&style=flat-square)](Documents/02_Backend/14_Securite/Protections_Application.md) [![Mozilla Observatory](https://img.shields.io/static/v1?label=&message=Mozilla%20Observatory&color=16845B&style=flat-square)](Documents/02_Backend/14_Securite/Protections_Application.md) [![Internet.nl](https://img.shields.io/static/v1?label=&message=Internet.nl&color=16845B&style=flat-square)](Documents/02_Backend/14_Securite/Protections_Application.md) [![OWASP ZAP](https://img.shields.io/static/v1?label=&message=OWASP%20ZAP&color=16845B&style=flat-square)](Documents/02_Backend/14_Securite/Protections_Application.md)

[Consulter la rubrique complète](#rubrique-04)

### 05 - Versionnement et analyse

Fonctionnement, commandes et schémas des outils.

[![Git](https://img.shields.io/static/v1?label=&message=Git&color=B45309&style=flat-square)](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md#a-git--fonctionnement-et-gestion-des-versions) [![GitHub](https://img.shields.io/static/v1?label=&message=GitHub&color=B45309&style=flat-square)](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md#b-github--h%C3%A9bergement-du-d%C3%A9p%C3%B4t) [![GitHub CLI](https://img.shields.io/static/v1?label=&message=GitHub%20CLI&color=B45309&style=flat-square)](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md#e-github-cli--consultation-et-automatisation) [![Repomix](https://img.shields.io/static/v1?label=&message=Repomix&color=B45309&style=flat-square)](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md#d-repomix--analyse-structur%C3%A9e-du-d%C3%A9p%C3%B4t) [![Gitleaks](https://img.shields.io/static/v1?label=&message=Gitleaks&color=B45309&style=flat-square)](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md#c-gitleaks--d%C3%A9tection-des-secrets) [![PowerShell](https://img.shields.io/static/v1?label=&message=PowerShell&color=B45309&style=flat-square)](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md#g-powershell--automatisation-des-op%C3%A9rations) [![Mermaid](https://img.shields.io/static/v1?label=&message=Mermaid&color=B45309&style=flat-square)](#index-des-sch%C3%A9mas-techniques)

[Consulter la rubrique complète](#rubrique-05)

### 06 - Qualité et validation

Tests, résultats et intégration continue.

[![xUnit](https://img.shields.io/static/v1?label=&message=xUnit&color=0D9488&style=flat-square)](Documents/02_Backend/Tests/Tests_automatises.md) [![Tests manuels](https://img.shields.io/static/v1?label=&message=Tests%20manuels&color=0D9488&style=flat-square)](Documents/02_Backend/Tests/Tests_Manuels.md) [![275 tests réussis](https://img.shields.io/static/v1?label=&message=275%20tests%20r%C3%A9ussis&color=0D9488&style=flat-square)](Documents/02_Backend/Tests/Resultats_Tests.md) [![GitHub Actions](https://img.shields.io/static/v1?label=&message=GitHub%20Actions&color=0D9488&style=flat-square)](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md#f-github-actions--int%C3%A9gration-continue) [![Coverlet](https://img.shields.io/static/v1?label=&message=Coverlet&color=0D9488&style=flat-square)](Documents/02_Backend/Tests/Resultats_Tests.md) [![Roslyn](https://img.shields.io/static/v1?label=&message=Roslyn&color=0D9488&style=flat-square)](#analyse-statique) [![Rapports CI](https://img.shields.io/static/v1?label=&message=Rapports%20CI&color=0D9488&style=flat-square)](https://github.com/Zero1366/EsportifyPlus/actions)

[Consulter la rubrique complète](#rubrique-06)

### 07 - Infrastructure et déploiement

Conteneurs et environnement de production.

[![Docker](https://img.shields.io/static/v1?label=&message=Docker&color=475569&style=flat-square)](Documents/02_Backend/12_Docker/Deploiement_Docker.md) [![Docker Compose](https://img.shields.io/static/v1?label=&message=Docker%20Compose&color=475569&style=flat-square)](Documents/02_Backend/12_Docker/Commandes_Techniques.md) [![AWS EC2](https://img.shields.io/static/v1?label=&message=AWS%20EC2&color=475569&style=flat-square)](#d%C3%A9ploiement-en-production) [![Ubuntu](https://img.shields.io/static/v1?label=&message=Ubuntu&color=475569&style=flat-square)](#d%C3%A9ploiement-en-production) [![Nginx](https://img.shields.io/static/v1?label=&message=Nginx&color=475569&style=flat-square)](#d%C3%A9ploiement-en-production) [![DuckDNS](https://img.shields.io/static/v1?label=&message=DuckDNS&color=475569&style=flat-square)](#d%C3%A9ploiement-en-production) [![Brevo](https://img.shields.io/static/v1?label=&message=Brevo&color=475569&style=flat-square)](#architecture-technique)

[Consulter la rubrique complète](#rubrique-07)

### 08 - Ressources de certification

Documents et preuves de réalisation.

[![Preuves](https://img.shields.io/static/v1?label=&message=Preuves&color=9333EA&style=flat-square)](#rubrique-08) [![Captures](https://img.shields.io/static/v1?label=&message=Captures&color=9333EA&style=flat-square)](Documents/01_Frontend/10_Captures_Preuves/10_Atlas_visuel_EsportifyPlus.pdf) [![Schémas techniques](https://img.shields.io/static/v1?label=&message=Sch%C3%A9mas%20techniques&color=9333EA&style=flat-square)](#index-des-schémas-techniques) [![Catalogue complet](https://img.shields.io/static/v1?label=&message=Catalogue%20complet&color=9333EA&style=flat-square)](#catalogue-documentaire-complet) [![Références officielles](https://img.shields.io/static/v1?label=&message=R%C3%A9f%C3%A9rences%20officielles&color=9333EA&style=flat-square)](#références-techniques-officielles)

[Consulter la rubrique complète](#rubrique-08)

---

**Navigation complémentaire**

- [Documentation par catégorie](#navigation-documentaire)
- [Index des diagrammes](#index-des-sch%C3%A9mas-techniques)
- [Catalogue documentaire complet](#catalogue-documentaire-complet)
- [Sites officiels des technologies](#r%C3%A9f%C3%A9rences-techniques-officielles)

<!-- ESPORTIFY-BADGES-FIN -->

<!-- ESPORTIFY-LIVRAISON-DEBUT -->

## Validation de livraison

Contrôles de reproductibilité et de navigation.

- [Reproductibilité de l'installation](Documents/03_Validation_Livraison/01_Reproductibilite_Installation.md)
- [Validation de la navigation](Documents/03_Validation_Livraison/02_Validation_Navigation.md)
- [Validation responsive](Documents/03_Validation_Livraison/03_Validation_Responsive.md)
- [Bilan de validation de livraison](Documents/03_Validation_Livraison/04_Bilan_Livraison.md)

[Retour au classeur](#explorer-le-projet)

<!-- ESPORTIFY-LIVRAISON-FIN -->

<!-- ESPORTIFY-JURY-DEBUT -->

## Ressources essentielles pour le jury

| Objectif | Accès direct |
|---|---|
| Tester l'application | [Application en production](https://esportify.duckdns.org/) |
| Examiner les documents | [Index par rubrique](#index-documentaire-par-rubrique) |
| Consulter les schémas | [Index des schémas techniques](#index-des-schémas-techniques) |
| Vérifier les résultats | [Justificatifs des validations](#justificatifs-des-validations-techniques) |
| Examiner les compétences | [Correspondance DWWM](#correspondance-avec-le-référentiel-dwwm) |
| Reproduire le projet | [Environnement technique](#reproduire-lenvironnement-technique) |
| Examiner le code | [Sources ASP.NET Core](backend/) |
| Examiner les tests | [Projet xUnit](Esportify.Api.Tests/) |

<!-- ESPORTIFY-JURY-FIN -->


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

Les 43 documents sont répartis dans huit rubriques.

[Consulter l'index documentaire par rubrique](#index-documentaire-par-rubrique)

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
<summary>Afficher tous les documents (43)</summary>

| Document | Emplacement |
|---|---|
| [Analyse des besoins](Documents/01_Frontend/01_Analyse_Besoins/01_Analyse_des_besoins_EsportifyPlus_Uniforme_Calibri_Noir.docx) | Documents/01_Frontend/01_Analyse_Besoins |
| [Charte graphique](Documents/01_Frontend/03_Charte_Graphique/03_Charte_graphique_EsportifyPlus.docx) | Documents/01_Frontend/03_Charte_Graphique |
| [Interfaces HTML et Razor Pages](Documents/01_Frontend/04_HTML_Razor_CSS_SCSS/04_HTML_Razor_EsportifyPlus.docx) | Documents/01_Frontend/04_HTML_Razor_CSS_SCSS |
| [JavaScript et interactions](Documents/01_Frontend/05_JavaScript/05_JavaScript_EsportifyPlus_Alignement_Corrige.docx) | Documents/01_Frontend/05_JavaScript |
| [Schémas des flux JavaScript](Documents/01_Frontend/05_JavaScript/05_Schema_JavaScript_EsportifyPlus_Flux_Clairs.pdf) | Documents/01_Frontend/05_JavaScript |
| [Conception responsive](Documents/01_Frontend/06_Responsive/06_Responsive_EsportifyPlus_Modele.docx) | Documents/01_Frontend/06_Responsive |
| [Accessibilité](Documents/01_Frontend/07_Accessibilite/07_Accessibilite.docx) | Documents/01_Frontend/07_Accessibilite |
| [Modèle de validation des tests](Documents/01_Frontend/09_Tests_Validation/09_Test_validation_modele_vierge.docx) | Documents/01_Frontend/09_Tests_Validation |
| [Atlas visuel du projet](Documents/01_Frontend/10_Captures_Preuves/10_Atlas_visuel_EsportifyPlus.pdf) | Documents/01_Frontend/10_Captures_Preuves |
| [Guide technique d'accessibilité](Documents/01_Frontend/11_Aide_Accessibilite/EsportifyPlus_Guide_accessibilite_plan_technique_ameliore.pdf) | Documents/01_Frontend/11_Aide_Accessibilite |
| [Architecture front-end](Documents/01_Frontend/12_Architecture/Architecture_frontend.md) | Documents/01_Frontend/12_Architecture |
| [Historique du projet](Documents/01_Frontend/Historique_EsportifyPlus_document_corrige.docx) | Documents/01_Frontend |
| [Esportify+ — Architecture back-end](Documents/02_Backend/01_Architecture/Architecture_Technique.md) | Documents/02_Backend/01_Architecture |
| [Esportify+ — Comprendre les mécanismes des règles métier](Documents/02_Backend/02_Analyse_Regles_Metier/Regles_Metier.md) | Documents/02_Backend/02_Analyse_Regles_Metier |
| [Esportify+ — Dictionnaire des données](Documents/02_Backend/04_PostgreSQL_EFCore/Dictionnaire_Donnees.md) | Documents/02_Backend/04_PostgreSQL_EFCore |
| [Esportify+ — PostgreSQL et migrations EF Core](Documents/02_Backend/04_PostgreSQL_EFCore/PostgreSQL_Migrations.md) | Documents/02_Backend/04_PostgreSQL_EFCore |
| [C# et ASP.NET Core — Fonctionnement du back-end Esportify+](Documents/02_Backend/05_CSharp_ASPNET_API/CSharp_ASPNET_Core_API.md) | Documents/02_Backend/05_CSharp_ASPNET_API |
| [# Esportify+ — Inventaire des routes HTTP](Documents/02_Backend/05_CSharp_ASPNET_API/Inventaire_Routes_HTTP.md) | Documents/02_Backend/05_CSharp_ASPNET_API |
| [Esportify+ — Authentification et autorisations](Documents/02_Backend/06_Authentification_Autorisations/Authentification_Autorisations.md) | Documents/02_Backend/06_Authentification_Autorisations |
| [Sécurité du backend](Documents/02_Backend/07_Securite/Securite_Backend_EsportifyPlus.md) | Documents/02_Backend/07_Securite |
| [Esportify+ — Tests et validation du back-end](Documents/02_Backend/08_Tests_Validation/Tests_Validation_Backend.md) | Documents/02_Backend/08_Tests_Validation |
| [Procédure complète de déploiement Docker](Documents/02_Backend/09_Deploiement_Docker/09_Docker_Deploiement_Complet.md) | Documents/02_Backend/09_Deploiement_Docker |
| [Maintenance et commandes techniques](Documents/02_Backend/10_Maintenance_Commandes/10_Maintenance_Commandes_EsportifyPlus.md) | Documents/02_Backend/10_Maintenance_Commandes |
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


- [Reproductibilité de l'installation](Documents/03_Validation_Livraison/01_Reproductibilite_Installation.md)
- [Validation de la navigation](Documents/03_Validation_Livraison/02_Validation_Navigation.md)
- [Validation responsive](Documents/03_Validation_Livraison/03_Validation_Responsive.md)
- [Bilan de validation de livraison](Documents/03_Validation_Livraison/04_Bilan_Livraison.md)

</details>

[Retour aux accès rapides](#accès-rapide-au-projet)

<!-- ESPORTIFY-NAVIGATION-FIN -->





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

[Ressources de certification](#rubrique-08)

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

---

<!-- ESPORTIFY-INDEX-UNIQUE-DEBUT -->

## Index documentaire par rubrique

Les 43 documents versionnés sont répartis dans huit rubriques.

Chaque document possède une rubrique principale.

| Rubrique | Documents |
|---|---:|
| [01 - Conception et interfaces](#rubrique-01) | 12 |
| [02 - Développement applicatif](#rubrique-02) | 5 |
| [03 - Gestion des données](#rubrique-03) | 3 |
| [04 - Sécurité et protections](#rubrique-04) | 5 |
| [05 - Versionnement et analyse](#rubrique-05) | 4 |
| [06 - Qualité et validation](#rubrique-06) | 4 |
| [07 - Infrastructure et déploiement](#rubrique-07) | 4 |
| [08 - Ressources de certification](#rubrique-08) | 6 |
| **Total** | **43** |

### Rubrique 01

**Conception et interfaces**

12 document(s)

- [Analyse des besoins](Documents/01_Frontend/01_Analyse_Besoins/01_Analyse_des_besoins_EsportifyPlus_Uniforme_Calibri_Noir.docx)
- [Charte graphique](Documents/01_Frontend/03_Charte_Graphique/03_Charte_graphique_EsportifyPlus.docx)
- [Interfaces HTML et Razor Pages](Documents/01_Frontend/04_HTML_Razor_CSS_SCSS/04_HTML_Razor_EsportifyPlus.docx)
- [JavaScript et interactions](Documents/01_Frontend/05_JavaScript/05_JavaScript_EsportifyPlus_Alignement_Corrige.docx)
- [Schémas des flux JavaScript](Documents/01_Frontend/05_JavaScript/05_Schema_JavaScript_EsportifyPlus_Flux_Clairs.pdf)
- [Conception responsive](Documents/01_Frontend/06_Responsive/06_Responsive_EsportifyPlus_Modele.docx)
- [Accessibilité](Documents/01_Frontend/07_Accessibilite/07_Accessibilite.docx)
- [Modèle de validation des tests](Documents/01_Frontend/09_Tests_Validation/09_Test_validation_modele_vierge.docx)
- [Atlas visuel du projet](Documents/01_Frontend/10_Captures_Preuves/10_Atlas_visuel_EsportifyPlus.pdf)
- [Architecture front-end](Documents/01_Frontend/12_Architecture/Architecture_frontend.md)
- [Guide technique d'accessibilité](Documents/01_Frontend/11_Aide_Accessibilite/EsportifyPlus_Guide_accessibilite_plan_technique_ameliore.pdf)
- [Historique du projet](Documents/01_Frontend/Historique_EsportifyPlus_document_corrige.docx)

[Retour au classeur](#explorer-le-projet)

### Rubrique 02

**Développement applicatif**

5 document(s)

- [Architecture technique](Documents/02_Backend/01_Architecture/Architecture_Technique.md)
- [C# et API ASP.NET Core](Documents/02_Backend/05_CSharp_ASPNET_API/CSharp_ASPNET_Core_API.md)
- [Inventaire CRUD](Documents/02_Backend/11_CRUD/Inventaire_Crud.md)
- [Inventaire des routes HTTP](Documents/02_Backend/05_CSharp_ASPNET_API/Inventaire_Routes_HTTP.md)
- [Règles métier](Documents/02_Backend/02_Analyse_Regles_Metier/Regles_Metier.md)

[Retour au classeur](#explorer-le-projet)

### Rubrique 03

**Gestion des données**

3 document(s)

- [Dictionnaire des données](Documents/02_Backend/04_PostgreSQL_EFCore/Dictionnaire_Donnees.md)
- [PostgreSQL et migrations](Documents/02_Backend/04_PostgreSQL_EFCore/PostgreSQL_Migrations.md)
- [Sauvegarde et restauration](Documents/02_Backend/Sauvegarde%20et%20restauration/Sauvegarde_Restauration.md)

[Retour au classeur](#explorer-le-projet)

### Rubrique 04

**Sécurité et protections**

5 document(s)

- [Authentification et autorisations (MD - 06_Authentification_Autorisations)](Documents/02_Backend/06_Authentification_Autorisations/Authentification_Autorisations.md)
- [Authentification et autorisations (MD - 14_Securite)](Documents/02_Backend/14_Securite/Authentification_Autorisations.md)
- [Matrice des permissions](Documents/02_Backend/14_Securite/Matrice_Permissions.md)
- [Protections de l'application](Documents/02_Backend/14_Securite/Protections_Application.md)
- [Sécurité du backend](Documents/02_Backend/07_Securite/Securite_Backend_EsportifyPlus.md)

[Retour au classeur](#explorer-le-projet)

### Rubrique 05

**Versionnement et analyse**

4 document(s)

- [Gestion des versions](Documents/02_Backend/13_Git_GitHub/Gestion_Versions.md)
- [Git, GitHub et intégration continue](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md)
- [Méthode de publication](Documents/02_Backend/13_Git_GitHub/Methode_Publication.md)
- [Publication GitHub](Documents/02_Backend/13_Git_GitHub/Publication_GitHub.md)

[Retour au classeur](#explorer-le-projet)

### Rubrique 06

**Qualité et validation**

4 document(s)

- [Résultats des tests](Documents/02_Backend/Tests/Resultats_Tests.md)
- [Tests automatisés](Documents/02_Backend/Tests/Tests_automatises.md)
- [Tests et validation backend](Documents/02_Backend/08_Tests_Validation/Tests_Validation_Backend.md)
- [Tests manuels](Documents/02_Backend/Tests/Tests_Manuels.md)

[Retour au classeur](#explorer-le-projet)

### Rubrique 07

**Infrastructure et déploiement**

4 document(s)

- [Procédure complète de déploiement Docker](Documents/02_Backend/09_Deploiement_Docker/09_Docker_Deploiement_Complet.md)
- [Maintenance et commandes techniques](Documents/02_Backend/10_Maintenance_Commandes/10_Maintenance_Commandes_EsportifyPlus.md)
- [Commandes techniques](Documents/02_Backend/12_Docker/Commandes_Techniques.md)
- [Déploiement Docker](Documents/02_Backend/12_Docker/Deploiement_Docker.md)

[Retour au classeur](#explorer-le-projet)

### Rubrique 08

**Ressources de certification**

6 document(s)

- [Guide de la documentation](Documents/README_Documentation.md)
- [Preuves GitHub](Documents/02_Backend/13_Git_GitHub/Preuves_GitHub.md)

- [Reproductibilité de l'installation](Documents/03_Validation_Livraison/01_Reproductibilite_Installation.md)
- [Validation de la navigation](Documents/03_Validation_Livraison/02_Validation_Navigation.md)
- [Validation responsive](Documents/03_Validation_Livraison/03_Validation_Responsive.md)
- [Bilan de validation de livraison](Documents/03_Validation_Livraison/04_Bilan_Livraison.md)

[Retour au classeur](#explorer-le-projet)

<!-- ESPORTIFY-INDEX-UNIQUE-FIN -->

---

<!-- ESPORTIFY-JUSTIFICATIFS-DEBUT -->

## Justificatifs des validations techniques

Résultats historiques des 27 et 28 novembre 2026.

| Contrôle | Résultat | Documentation associée |
|---|---|---|
| SSL Labs | A+ | [Protections Application](Documents/02_Backend/14_Securite/Protections_Application.md) |
| Mozilla Observatory | A+ (120/100) | [Protections Application](Documents/02_Backend/14_Securite/Protections_Application.md) |
| OWASP ZAP | 0 alerte élevée, moyenne ou faible ; 6 informatives | [Protections Application](Documents/02_Backend/14_Securite/Protections_Application.md) |
| Internet.nl | 55 % | [Protections Application](Documents/02_Backend/14_Securite/Protections_Application.md) |
| Tests automatisés | 275/275 | [Git GitHub Integration Continue](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md) · [Resultats Tests](Documents/02_Backend/Tests/Resultats_Tests.md) |
| Couverture locale | 28,77 % lignes ; 48,73 % branches | [Resultats Tests](Documents/02_Backend/Tests/Resultats_Tests.md) · [Tests Validation Backend](Documents/02_Backend/08_Tests_Validation/Tests_Validation_Backend.md) |
| Migrations PostgreSQL | 15 | [Dictionnaire Donnees](Documents/02_Backend/04_PostgreSQL_EFCore/Dictionnaire_Donnees.md) · [PostgreSQL Migrations](Documents/02_Backend/04_PostgreSQL_EFCore/PostgreSQL_Migrations.md) · [Protections Application](Documents/02_Backend/14_Securite/Protections_Application.md) |
| Gitleaks | Aucun secret détecté lors des contrôles documentés | [Git GitHub Integration Continue](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md) · [Tests Validation Backend](Documents/02_Backend/08_Tests_Validation/Tests_Validation_Backend.md) · [Protections Application](Documents/02_Backend/14_Securite/Protections_Application.md) |

### Validation GitHub Actions

- [Historique des exécutions CI](https://github.com/Zero1366/EsportifyPlus/actions)
- [Workflow de validation](.github/workflows/ci.yml)
- [Commit technique de référence](https://github.com/Zero1366/EsportifyPlus/commit/f291c08d19163edb8a6800e1a06b1d6b19fab4b6)

### Rapports techniques bruts

Aucun rapport brut correspondant n'a été identifié parmi les fichiers versionnés.

Les résultats sont présentés dans les documents de synthèse et les exécutions GitHub Actions disponibles.

Les documents de synthèse ne remplacent pas les rapports bruts.

Les mesures de couverture locale ne sont pas assimilées à des mesures de couverture CI.

Les artefacts CI sont soumis à leur durée de conservation.

Les audits ne garantissent pas une absence absolue de vulnérabilités.

<!-- ESPORTIFY-JUSTIFICATIFS-FIN -->

---

<!-- ESPORTIFY-REFERENTIEL-DWWM-DEBUT -->

## Correspondance avec le référentiel DWWM

[Référentiel officiel RNCP 37674](https://www.francecompetences.fr/recherche/rncp/37674/)

Cette matrice facilite l'accès aux documents utiles à l'évaluation.

Les correspondances proposées sont des pistes de consultation.
Elles ne constituent pas une validation officielle des compétences.

| Compétence | Intitulé | Documents associés |
|---|---|---|
| CP1 — Front-end | Installer et configurer son environnement de travail en fonction du projet web ou web mobile | [Commandes techniques](Documents/02_Backend/12_Docker/Commandes_Techniques.md) · [Déploiement Docker](Documents/02_Backend/12_Docker/Deploiement_Docker.md) · [Git, GitHub et intégration continue](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md) |
| CP2 — Front-end | Maquetter des interfaces utilisateur web ou web mobile | [Atlas visuel du projet](Documents/01_Frontend/10_Captures_Preuves/10_Atlas_visuel_EsportifyPlus.pdf) · [Charte graphique](Documents/01_Frontend/03_Charte_Graphique/03_Charte_graphique_EsportifyPlus.docx) |
| CP3 — Front-end | Réaliser des interfaces utilisateur statiques web ou web mobile | [Interfaces HTML et Razor Pages](Documents/01_Frontend/04_HTML_Razor_CSS_SCSS/04_HTML_Razor_EsportifyPlus.docx) · [Conception responsive](Documents/01_Frontend/06_Responsive/06_Responsive_EsportifyPlus_Modele.docx) · [Accessibilité](Documents/01_Frontend/07_Accessibilite/07_Accessibilite.docx) |
| CP4 — Front-end | Développer la partie dynamique des interfaces utilisateur web ou web mobile | [JavaScript et interactions](Documents/01_Frontend/05_JavaScript/05_JavaScript_EsportifyPlus_Alignement_Corrige.docx) · [Schémas des flux JavaScript](Documents/01_Frontend/05_JavaScript/05_Schema_JavaScript_EsportifyPlus_Flux_Clairs.pdf) |
| CP5 — Back-end | Mettre en place une base de données relationnelle | [Dictionnaire des données](Documents/02_Backend/04_PostgreSQL_EFCore/Dictionnaire_Donnees.md) · [PostgreSQL et migrations](Documents/02_Backend/04_PostgreSQL_EFCore/PostgreSQL_Migrations.md) · [Sauvegarde et restauration](Documents/02_Backend/Sauvegarde%20et%20restauration/Sauvegarde_Restauration.md) |
| CP6 — Back-end | Développer des composants d'accès aux données SQL et NoSQL | [SQL : PostgreSQL et EF Core](#cp6-sql) · [NoSQL : LiteDB](#cp6-nosql) |
| CP7 — Back-end | Développer des composants métier côté serveur | [Règles métier](Documents/02_Backend/02_Analyse_Regles_Metier/Regles_Metier.md) · [Architecture technique](Documents/02_Backend/01_Architecture/Architecture_Technique.md) · [C# et API ASP.NET Core](Documents/02_Backend/05_CSharp_ASPNET_API/CSharp_ASPNET_Core_API.md) · [Inventaire des routes HTTP](Documents/02_Backend/05_CSharp_ASPNET_API/Inventaire_Routes_HTTP.md) |
| CP8 — Back-end | Documenter le déploiement d'une application dynamique web ou web mobile | [Déploiement Docker](Documents/02_Backend/12_Docker/Deploiement_Docker.md) · [Commandes techniques](Documents/02_Backend/12_Docker/Commandes_Techniques.md) · [Maintenance et commandes techniques](Documents/02_Backend/10_Maintenance_Commandes/10_Maintenance_Commandes_EsportifyPlus.md) |

La décision de validation appartient au jury.

<!-- ESPORTIFY-CP6-DETAILS-DEBUT -->

### CP6 — Accès aux données SQL et NoSQL

#### CP6 SQL

PostgreSQL assure la persistance relationnelle.
Entity Framework Core permet l'accès aux données
et la gestion des opérations CRUD.

**Documentation technique :**

- [Dictionnaire des données](Documents/02_Backend/04_PostgreSQL_EFCore/Dictionnaire_Donnees.md)
- [PostgreSQL et migrations](Documents/02_Backend/04_PostgreSQL_EFCore/PostgreSQL_Migrations.md)
- [Inventaire CRUD](Documents/02_Backend/11_CRUD/Inventaire_Crud.md)

**Composants sources associés :**

- [AdminController.cs](backend/Controllers/AdminController.cs)
- [CommunityEventsController.cs](backend/Controllers/CommunityEventsController.cs)
- [FriendlyMatchesController.cs](backend/Controllers/FriendlyMatchesController.cs)
- [TournamentsController.cs](backend/Controllers/TournamentsController.cs)
- [AppDbContext.cs](backend/Data/AppDbContext.cs)

#### CP6 NoSQL

LiteDB assure le stockage documentaire des notes administratives.

**Composants sources associés :**

- [ProjectNotesServices.cs](backend/Services/ProjectNotesServices.cs)

Les composants sont proposés comme pistes de consultation du code source.

[Retour au référentiel DWWM](#correspondance-avec-le-référentiel-dwwm)

[Retour au classeur](#explorer-le-projet)

<!-- ESPORTIFY-CP6-DETAILS-FIN -->

<!-- ESPORTIFY-REFERENTIEL-DWWM-FIN -->

---

<!-- ESPORTIFY-REPRODUCTIBILITE-DEBUT -->

## Reproduire l'environnement technique

### Prérequis et procédures

- [Installation locale](#installation-et-exécution-locale)
- [Configuration PostgreSQL](#configuration-postgresql)
- [Exécution avec Docker](#exécution-avec-docker)
- [Tests automatisés](#tests-automatisés)
- [Workflow CI reproductible](.github/workflows/ci.yml)

### Commandes de préparation

Depuis la racine du dépôt :

```powershell
dotnet restore .\Esportify.Api.slnx
dotnet build .\Esportify.Api.slnx -c Release
```

### Configuration PostgreSQL

La préparation de PostgreSQL nécessite une base dédiée,
un rôle adapté et une chaîne de connexion configurée.

Les migrations sont exécutées avec les droits nécessaires
à la modification du schéma. Le compte applicatif doit
disposer uniquement des privilèges utiles à son fonctionnement.

La base de test doit rester distincte de la production.

La configuration exacte des migrations est décrite dans
le workflow CI et les procédures techniques existantes.

### Scripts SQL disponibles

- [esportify_test_all_migrations.sql](backend/database/database-sql/esportify_test_all_migrations.sql)

### Configuration d'exemple

- [backend/.env.example](backend/.env.example)

Vérifier les paramètres nécessaires avant utilisation.

Exemple générique de chaîne de connexion PostgreSQL, à adapter :

```text
Host=localhost;Port=5432;Database=BASE_LOCALE;Username=UTILISATEUR_LOCAL;Password=MOT_DE_PASSE_LOCAL
```

Cet exemple contient uniquement des valeurs fictives.

Les noms des variables et paramètres doivent correspondre à la configuration réelle de l'application.

Ne jamais publier de secrets, de clés SSH ou de mots de passe réels.

<!-- ESPORTIFY-POSTGRES-PRECISIONS-DEBUT -->

#### Procédure PostgreSQL de référence

##### Distinction des environnements

| Environnement | Usage | Configuration |
|---|---|---|
| Local | Développement | Base dédiée et paramètres locaux |
| Test | Validation automatisée | Base esportify_test et rôles dédiés |
| Production | Application déployée | Configuration AWS indépendante |

##### Ordre de préparation de l'environnement local

1. Cloner le dépôt et installer les prérequis.
2. Restaurer les dépendances .NET.
3. Consulter la configuration d'exemple.
4. Préparer la base PostgreSQL et les rôles adaptés.
5. Appliquer les migrations selon la procédure correspondante.
6. Compiler et démarrer l'application.
7. Préparer séparément la base de test.

**Restauration :**

```powershell
dotnet restore .\Esportify.Api.slnx
```

**Compilation :**

```powershell
dotnet build .\Esportify.Api.slnx -c Release
```

**Démarrage après configuration :**

```powershell
dotnet run --project .\backend\Esportify.Api.csproj
```

##### Paramètres réellement identifiés

- [Configuration d'exemple](backend/.env.example)
- [Workflow CI](.github/workflows/ci.yml)

- `ConnectionStrings__DefaultConnection`
- `ProjectNotes__DatabasePath`

##### Instructions PostgreSQL et EF Core versionnées

| Opération | Instruction source |
|---|---|
| Attribution des privilèges | [ci.yml - ligne 124](https://github.com/Zero1366/EsportifyPlus/blob/030c871a69d2d26df9cc5f39b6c3a32ad59dc557/.github/workflows/ci.yml#L122-L127) |
| Attribution des privilèges | [ci.yml - ligne 127](https://github.com/Zero1366/EsportifyPlus/blob/030c871a69d2d26df9cc5f39b6c3a32ad59dc557/.github/workflows/ci.yml#L125-L130) |
| Attribution des privilèges | [ci.yml - ligne 130](https://github.com/Zero1366/EsportifyPlus/blob/030c871a69d2d26df9cc5f39b6c3a32ad59dc557/.github/workflows/ci.yml#L128-L133) |
| Attribution des privilèges | [ci.yml - ligne 134](https://github.com/Zero1366/EsportifyPlus/blob/030c871a69d2d26df9cc5f39b6c3a32ad59dc557/.github/workflows/ci.yml#L132-L137) |
| Attribution des privilèges | [ci.yml - ligne 141](https://github.com/Zero1366/EsportifyPlus/blob/030c871a69d2d26df9cc5f39b6c3a32ad59dc557/.github/workflows/ci.yml#L139-L144) |
| Attribution des privilèges | [ci.yml - ligne 147](https://github.com/Zero1366/EsportifyPlus/blob/030c871a69d2d26df9cc5f39b6c3a32ad59dc557/.github/workflows/ci.yml#L145-L150) |
| Création de la base | [ci.yml - ligne 26](https://github.com/Zero1366/EsportifyPlus/blob/030c871a69d2d26df9cc5f39b6c3a32ad59dc557/.github/workflows/ci.yml#L24-L29) |
| Création et configuration des rôles | [ci.yml - ligne 115](https://github.com/Zero1366/EsportifyPlus/blob/030c871a69d2d26df9cc5f39b6c3a32ad59dc557/.github/workflows/ci.yml#L113-L118) |
| Exécution des tests | [ci.yml - ligne 167](https://github.com/Zero1366/EsportifyPlus/blob/030c871a69d2d26df9cc5f39b6c3a32ad59dc557/.github/workflows/ci.yml#L165-L170) |
| Exécution PostgreSQL | [ci.yml - ligne 112](https://github.com/Zero1366/EsportifyPlus/blob/030c871a69d2d26df9cc5f39b6c3a32ad59dc557/.github/workflows/ci.yml#L110-L115) |
| Exécution PostgreSQL | [ci.yml - ligne 157](https://github.com/Zero1366/EsportifyPlus/blob/030c871a69d2d26df9cc5f39b6c3a32ad59dc557/.github/workflows/ci.yml#L155-L160) |

##### Scripts SQL disponibles

- [esportify_test_all_migrations.sql](backend/database/database-sql/esportify_test_all_migrations.sql)

##### Documentation associée

- [PostgreSQL et migrations](Documents/02_Backend/04_PostgreSQL_EFCore/PostgreSQL_Migrations.md)
- [Sauvegarde et restauration](Documents/02_Backend/Sauvegarde%20et%20restauration/Sauvegarde_Restauration.md)

Les instructions CI concernent un environnement de test isolé.

Elles ne doivent pas être exécutées directement en production.

Les valeurs sensibles ne sont pas reproduites.

La procédure locale doit être adaptée à l'environnement cible.

[Retour au classeur](#explorer-le-projet)

<!-- ESPORTIFY-POSTGRES-PRECISIONS-FIN -->

<!-- ESPORTIFY-REPRODUCTIBILITE-FIN -->
