# Gestion des versions et intégration continue

**Projet :** Esportify+

**Auteur :** Cyril DENAES

**Certification :** Développeur Web et Web Mobile

**Validation technique :** 28 novembre 2026

---

## Sommaire

1. [Présentation](#1-présentation)
2. [Organisation du dépôt](#2-organisation-du-dépôt)
3. [Gestion des versions](#3-gestion-des-versions)
4. [Sécurité du dépôt](#4-sécurité-du-dépôt)
5. [Intégration continue](#5-intégration-continue)
6. [Pipeline de validation](#6-pipeline-de-validation)
7. [Isolation PostgreSQL](#7-isolation-postgresql)
8. [Tests automatisés](#8-tests-automatisés)
9. [Diagnostic et corrections](#9-diagnostic-et-corrections)
10. [Résultats de validation](#10-résultats-de-validation)
11. [Déploiement](#11-déploiement)
12. [Maintenance et limites](#12-maintenance-et-limites)
13. [Conclusion](#13-conclusion)

---

## 1. Présentation

J'ai utilisé Git et GitHub pour assurer le versionnement,
la traçabilité et la conservation du code source d'Esportify+.

J'ai également mis en place une chaîne d'intégration continue
avec GitHub Actions afin de vérifier le fonctionnement du projet
dans un environnement indépendant de mon ordinateur.

Cette démarche facilite la détection des régressions,
des erreurs de compilation et des problèmes de configuration
avant une éventuelle mise en production.

| Élément | Configuration |
|---|---|
| Gestionnaire de versions | Git |
| Plateforme distante | GitHub |
| Dépôt | Zero1366/EsportifyPlus |
| Visibilité | Privée |
| Branche principale | main |
| Développement local | Windows 11 |
| Validation distante | Ubuntu Linux |
| Commit technique de référence | `f291c08` |

### Ressources

- [Dépôt GitHub](https://github.com/Zero1366/EsportifyPlus)
- [GitHub Actions](https://github.com/Zero1366/EsportifyPlus/actions)
- [Commit technique validé](https://github.com/Zero1366/EsportifyPlus/commit/f291c08)
- [Application en production](https://esportify.duckdns.org)

## 2. Organisation du dépôt

```text
EsportifyPlus/
├── .github/
│   └── workflows/
│       └── ci.yml
├── backend/
├── Esportify.Api.Tests/
│   └── ci.runsettings
├── Documents/
│   ├── 01_Frontend/
│   ├── 02_Backend/
│   └── 03_Ressources_Examen/
├── .editorconfig
├── .gitattributes
├── .gitignore
└── README.md
```

| Emplacement | Responsabilité |
|---|---|
| backend | Application ASP.NET Core |
| Esportify.Api.Tests | Tests automatisés |
| Documents | Documentation et preuves |
| ci.yml | Configuration GitHub Actions |
| ci.runsettings | Configuration des tests en CI |
| .gitignore | Exclusion des fichiers non publiables |
| .gitattributes | Gestion des attributs Git |
| .editorconfig | Conventions de développement |
| README.md | Présentation et utilisation du projet |

## 3. Gestion des versions

Les modifications sont examinées avant leur indexation.

Les commits permettent de conserver un historique
compréhensible et de retrouver une version précise du projet.

```mermaid
flowchart LR
    A["Développement local"] --> B["Vérification"]
    B --> C["Indexation Git"]
    C --> D["Commit"]
    D --> E["Push GitHub"]
    E --> F["Intégration continue"]
```

### Commandes principales

| Commande | Utilisation |
|---|---|
| `git status` | Vérifier l'état du dépôt |
| `git diff` | Examiner les modifications |
| `git diff --cached` | Examiner les fichiers indexés |
| `git add` | Indexer les modifications |
| `git commit` | Enregistrer une version |
| `git push` | Publier les commits |
| `git fetch` | Actualiser les références distantes |
| `git log` | Consulter l'historique |
| `git rev-parse HEAD` | Identifier le commit courant |
| `git ls-remote` | Vérifier les références distantes |
| `git diff --cached --check` | Contrôler les anomalies d'espacement |

Les commits sont conservés afin de préserver
la traçabilité des évolutions et des corrections.

## 4. Sécurité du dépôt

Les informations sensibles de production doivent être
conservées en dehors du dépôt GitHub.

Cela concerne notamment les clés SSH, les identifiants SMTP,
les mots de passe PostgreSQL et les configurations privées.

Le fichier `.gitignore` participe à cette protection.

Gitleaks a également été utilisé pour contrôler les secrets
dans les fichiers, les modifications indexées et l'historique Git.

Les campagnes de contrôle finales précédentes n'ont signalé
aucun secret dans le périmètre analysé.

```mermaid
flowchart TD
    A["Modifications locales"] --> B["Exclusions Git"]
    B --> C["Indexation"]
    C --> D["Contrôle Gitleaks"]
    D --> E{"Secret détecté ?"}
    E -->|"Oui"| F["Correction"]
    F --> C
    E -->|"Non"| G["Commit et publication"]
```

Ce diagramme représente la démarche de contrôle locale.

Gitleaks ne constitue pas une garantie absolue
d'absence de secrets.

Les identifiants du workflow CI sont réservés
à la base PostgreSQL temporaire de validation.

## 5. Intégration continue

L'intégration continue, ou Continuous Integration (CI),
permet de vérifier automatiquement une version du code.

Le workflow utilisé est :

[.github/workflows/ci.yml](https://github.com/Zero1366/EsportifyPlus/blob/f291c08/.github/workflows/ci.yml)

L'environnement de validation est indépendant
du poste Windows et du serveur AWS.

| Composant | Technologie |
|---|---|
| Système | Ubuntu Linux |
| SDK | .NET 10 |
| JavaScript | Node.js 22 |
| Dépendances frontend | NPM |
| Dépendances backend | NuGet |
| Base relationnelle | PostgreSQL 18 |
| ORM | Entity Framework Core 10 |
| Tests | xUnit |
| Conteneurisation | Docker |
| Rapports | TRX et Cobertura |

La configuration de concurrence permet d'annuler
une ancienne exécution remplacée sur la même référence.

## 6. Pipeline de validation

```mermaid
flowchart TD
    A["Publication GitHub"] --> B["GitHub Actions"]
    B --> C["Ubuntu et PostgreSQL"]
    C --> D["Installation .NET et Node.js"]
    D --> E["Restauration des dépendances"]
    E --> F["Audit NPM"]
    F --> G["Compilation Release"]
    G --> H["Vérification C#"]
    H --> I["Migrations EF Core"]
    I --> J["Rôles et permissions PostgreSQL"]
    J --> K["Tests xUnit"]
    K --> L{"Tests réussis ?"}
    L -->|"Non"| M["Diagnostic"]
    L -->|"Oui"| N["Audit NuGet"]
    N --> O["Construction Docker"]
    O --> P["Validation globale"]
    M --> Q["Rapports disponibles"]
    P --> Q
```

| Étape | Objectif |
|---|---|
| Checkout | Récupérer le code source |
| Setup .NET | Installer le SDK |
| Setup Node.js | Préparer JavaScript |
| Restore NuGet | Restaurer les dépendances .NET |
| Restore NPM | Restaurer les dépendances frontend |
| NPM security audit | Contrôler les dépendances NPM |
| Release build | Compiler le projet |
| CSharp formatting | Vérifier la conformité C# |
| Install EF Core | Installer l'outil de migration |
| Apply test migrations | Initialiser PostgreSQL |
| Configure application role | Attribuer les permissions |
| Verify application role | Vérifier le rôle applicatif |
| Automated tests | Exécuter les tests xUnit |
| NuGet vulnerability audit | Examiner les vulnérabilités |
| Docker build | Construire l'image applicative |
| Upload validation reports | Conserver les rapports |

Un échec peut interrompre les étapes suivantes.

La publication des rapports disponibles est prévue
même lorsque la validation échoue.

L'audit NuGet est un contrôle informatif.
L'audit NPM applique le seuil de blocage configuré.

## 7. Isolation PostgreSQL

La base temporaire de validation est nommée `esportify_test`.

Les responsabilités sont séparées entre deux rôles.

```mermaid
flowchart TD
    subgraph CI["GitHub Actions"]
        A["Migrations EF Core"] --> C["esportify_owner"]
        B["Tests xUnit"] --> D["esportify_app"]
        C -->|"Initialisation du schéma"| E[("esportify_test")]
        D -->|"Opérations applicatives"| E
    end
    subgraph AWS["Production AWS indépendante"]
        F[("Base PostgreSQL de production")]
    end
```

| Rôle | Responsabilité |
|---|---|
| esportify_owner | Initialisation et migrations |
| esportify_app | Opérations applicatives de test |

Le rôle applicatif ne dispose pas des privilèges
de superutilisateur.

Les protections des tests vérifient notamment
le nom de la base, le rôle utilisé, l'hôte local
et le port PostgreSQL.

La base de production n'est pas utilisée.

## 8. Tests automatisés

La suite de validation comprend 275 tests automatisés.

Les scénarios concernent notamment :

- L'authentification et les autorisations.
- La gestion des comptes.
- La sécurité administrative.
- Les tournois et inscriptions.
- Les événements communautaires.
- Les règles métier.
- La clôture et l'archivage.
- Les restrictions d'accès.

Le fichier `Esportify.Api.Tests/ci.runsettings`
configure une exécution séquentielle pour limiter
les conflits entre les fixtures partageant PostgreSQL.

### Cycle de vie du test P04

```mermaid
sequenceDiagram
    participant T as Test P04
    participant F as Fixture
    participant D as PostgreSQL
    participant S as Service communautaire

    T->>D: Vérifier isolation et migrations
    T->>D: Vérifier événements existants
    T->>F: Initialiser les comptes temporaires
    F->>D: Créer les comptes
    T->>D: Créer un événement temporaire
    T->>S: Exécuter le traitement
    S->>D: Clôturer et archiver
    T->>D: Vérifier les assertions
    T->>S: Exécuter une seconde fois
    T->>D: Vérifier absence de doublon
    T->>D: Supprimer l'événement temporaire
    T->>F: Nettoyer la fixture
    F->>D: Supprimer les comptes temporaires
```

Les onze assertions du test P04 ont été conservées.

Son autorisation explicite d'écriture et ses protections
d'isolation restent actives.

## 9. Diagnostic et corrections

### Première exécution : PostgreSQL

**Commit :** `b89c8b9`

Le rôle PostgreSQL utilisé par les tests ne correspondait
pas au rôle applicatif exigé.

La correction a consisté à séparer les responsabilités
de migration et d'exécution applicative.

### Deuxième exécution : ASP.NET Core Identity

**Commit :** `54d8066`

Une création concurrente de rôles Identity pouvait provoquer
une violation de la contrainte unique `RoleNameIndex`.

La correction a consisté à gérer précisément les conflits
de création et à vérifier l'existence du rôle
dans un contexte indépendant.

L'exécution séquentielle a également été configurée.

### Troisième exécution : test P04

**Commit :** `a32e13a`

Le test P04 dépendait de la présence d'un compte existant.

Cette dépendance posait problème dans une base de données
nouvellement initialisée.

La correction a consisté à réutiliser TestDatabaseFixture
pour préparer puis nettoyer les comptes temporaires.

### Quatrième exécution : validation globale

**Commit :** `f291c08`

La quatrième exécution GitHub Actions a réussi.

Les corrections finales ont concerné la configuration CI
et l'infrastructure des tests.

Aucune assertion du test P04 n'a été supprimée.

## 10. Résultats de validation

### Résultats GitHub Actions

| Indicateur | Résultat |
|---|---|
| Date de validation | 28 novembre 2026 |
| Commit de référence | `f291c08` |
| Conclusion GitHub Actions | Success |
| Nombre total de tests | 275 |
| Tests réussis | 275 |
| Tests en échec | 0 |
| Tests non exécutés | 0 |
| Couverture des lignes | Rapport indisponible |
| Couverture des branches | Rapport indisponible |
| Compilation Release | Réussie |
| Vérification C# | Réussie |
| Migrations PostgreSQL | Réussies |
| Construction Docker | Réussie |

[Consulter l'exécution CI de référence](https://github.com/Zero1366/EsportifyPlus/actions/runs/46194868806)

Les compteurs et mesures de couverture sont issus
des artefacts récupérés pour cette exécution,
lorsqu'ils sont disponibles.

Une couverture de code ne garantit pas que tous
les comportements possibles ont été vérifiés.

### Rapports

Artefact : `esportify-validation-reports`

Formats :

- TRX : résultats des tests.
- Cobertura : couverture du code.

La durée de conservation configurée est de 30 jours.

Les rapports récupérés sont également conservés
dans une archive locale de clôture.

### Statut dynamique

[![GitHub Actions](https://github.com/Zero1366/EsportifyPlus/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Zero1366/EsportifyPlus/actions/workflows/ci.yml)

## 11. Déploiement

```mermaid
flowchart TD
    A["Développement local"] --> B["Dépôt GitHub"]
    B --> C["Intégration continue"]
    C --> D["Compilation et tests"]
    D --> E["Construction Docker"]
    E --> F["Rapports de validation"]
    F -.->|"Décision de déploiement distincte"| G["AWS"]
    G --> H["Application HTTPS"]
```

GitHub Actions vérifie le projet et construit l'image Docker.

Le workflow ne publie pas automatiquement cette image
sur AWS et ne déploie pas l'application en production.

Il s'agit d'une chaîne d'intégration continue,
et non d'une chaîne complète de déploiement continu.

## 12. Maintenance et limites

Lors d'une évolution future du projet :

1. Identifier les modifications nécessaires.
2. Examiner le code concerné.
3. Exécuter les contrôles adaptés.
4. Enregistrer les modifications dans Git.
5. Publier les commits.
6. Examiner le résultat de GitHub Actions.
7. Autoriser séparément le déploiement en production.

Les avertissements non bloquants sont traités
selon leur importance et les besoins réels de maintenance.

Les audits et tests automatisés réduisent les risques,
mais ne garantissent pas une absence absolue de défauts.

La couverture des tests, les avertissements résiduels
et la conservation limitée des artefacts
constituent des limites connues.

La clôture documentaire ne nécessite pas de rejouer
les audits externes lorsque leur périmètre
n'a pas été modifié.

## 13. Conclusion

Git, GitHub et GitHub Actions permettent d'assurer
le versionnement, la traçabilité et la validation
automatisée d'Esportify+.

La mise en place de la CI a permis d'identifier
et de corriger plusieurs dépendances à l'environnement local.

Le commit `f291c08` constitue la référence technique
de validation de cette chaîne.

Le déploiement AWS reste indépendant.

Les évolutions ultérieures devront répondre
à un besoin identifié, à un défaut démontré
ou à une nécessité de maintenance.
