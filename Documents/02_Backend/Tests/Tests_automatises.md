# Tests automatisés — Esportify+

**Auteur :** DENAES Cyril\
**Projet :** Esportify+\
**Périmètre :** back-end ASP.NET Core, règles métier et tests d'intégration

## 1. Objectif

Les tests automatisés permettent de vérifier le comportement de l'application et de détecter les régressions après une modification du code. Ils complètent les contrôles manuels de l'interface et des parcours utilisateurs.

## 2. Organisation des tests

| Type                | Objectif                                                                |
| ------------------- | ----------------------------------------------------------------------- |
| Tests unitaires     | Vérifier une règle métier ou un comportement isolé.                     |
| Tests d'intégration | Vérifier les interactions entre plusieurs composants de l'application.  |
| Tests de régression | Vérifier qu'une correction ne réintroduit pas un défaut déjà identifié. |

## 3. Périmètre de vérification

Le tableau présente les fonctionnalités à rapprocher des tests réellement présents dans le dépôt final. Il ne constitue pas un inventaire exhaustif des méthodes de test.

| Domaine                   | Comportements à vérifier                                                                                      |
| ------------------------- | ------------------------------------------------------------------------------------------------------------- |
| Authentification          | Inscription, connexion, déconnexion, confirmation d'adresse électronique et réinitialisation du mot de passe. |
| Autorisations             | Restriction des fonctionnalités d'administration et séparation des rôles Admin et Player.                     |
| Tournois                  | Création, modification, suppression autorisée, transitions du cycle de vie et clôture.                        |
| Inscriptions              | Refus des doublons, capacité maximale, désinscription et respect des conditions d'inscription.                |
| Événements communautaires | Participation, désinscription et respect des conditions de disponibilité.                                     |
| Administration            | Régression de l'accès à l'administration et opérations de gestion.                                            |
| Persistance               | Conservation des données et cohérence des opérations.                                                         |

## 4. Exécution

Depuis la racine du dépôt, après vérification de la configuration de test et de la cible `esportify_test` (jamais la base principale) :

```
dotnet restore .\Esportify.Api.Tests\Esportify.Api.Tests.csproj
if ($LASTEXITCODE -ne 0) { throw "Restauration échouée" }
dotnet build .\Esportify.Api.Tests\Esportify.Api.Tests.csproj -c Release --no-restore --no-incremental
if ($LASTEXITCODE -ne 0) { throw "Compilation échouée" }
dotnet test .\Esportify.Api.Tests\Esportify.Api.Tests.csproj -c Release --no-build
if ($LASTEXITCODE -ne 0) { throw "Tests en échec" }
```

Pour conserver un compte rendu exploitable de la campagne finale :

```
dotnet test .\Esportify.Api.Tests\Esportify.Api.Tests.csproj -c Release --no-build --logger "trx;LogFileName=Resultats_Tests.trx"
```

Les fichiers TRX sont normalement générés dans les répertoires `TestResults` des projets de test. Les éventuels prérequis des tests d'intégration (base de données, configuration ou services) doivent être respectés.

La campagne du 24 novembre 2026 a rapporté 275 réussites, 0 échec et 0 test ignoré. Les résultats historiques et les résultats de la future validation finale sont distingués dans `Resultats_Tests.md`. Pour les tests d’écriture P04, suivre la procédure de [maintenance](../10_Maintenance_Commandes/10_Maintenance_Commandes_EsportifyPlus.md).

## 5. Critères de validation

- La compilation ne présente aucune erreur.
- Les tests exécutés ne présentent aucun échec inexpliqué.
- Les éventuels tests ignorés sont identifiés et justifiés.
- Les anomalies détectées sont corrigées puis contrôlées par une nouvelle exécution.

## 6. Preuves

Conserver dans le répertoire `Preuves` un résultat de la campagne finale et, si nécessaire, une capture de la synthèse d'exécution. Les résultats détaillés sont centralisés dans `Resultats_Tests.md` afin d'éviter les doublons.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
