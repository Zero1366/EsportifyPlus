# Résultats des tests — Esportify+

**Auteur :** DENAES Cyril\
**Projet :** Esportify+\
**Mise à jour :** 26 novembre 2026\
**Statut :** bilan historique et préparation de la validation finale

## 1. Présentation

Ce document centralise les résultats des campagnes de tests d'Esportify+. Il distingue les résultats historiques communiqués pendant le développement, la campagne de validation du 24 novembre 2026, les contrôles manuels et la validation de la version finale.

Les procédures figurent dans `Tests_automatises.md` et `Tests_Manuels.md`.

Les objectifs des campagnes de tests sont les suivants :

- Vérifier le fonctionnement des fonctionnalités principales.

- Valider les règles métier.

- Contrôler les mécanismes d'authentification et d'autorisation.

- Détecter les régressions après modification du code.

- Vérifier la persistance des données.

- Identifier les limites et les axes d'amélioration de l'application.

## 2. Résultats des campagnes automatisées

| Indicateur                     | Campagne initiale | Campagne élargie | Campagne du 24/11/2026 |
| ------------------------------ | ----------------- | ---------------- | ---------------------- |
| Tests réussis                  | 12                | 350              | 275                    |
| Nombre total de tests annoncés | 12                | 350              | 275                    |
| Tests échoués                  | 0                 | 0                | 0                      |
| Tests ignorés                  | Non renseigné     | Non renseigné    | 0                      |
| Taux de réussite               | 100 %             | 100 %            | 100 %                  |
| Couverture des lignes          | Non renseignée    | 75,07 %          | Non renseignée         |
| Couverture des branches        | Non renseignée    | 61,40 %          | Non renseignée         |

Ces chiffres correspondent aux résultats communiqués durant le développement et à la campagne de validation du 24 novembre 2026.

Les campagnes ne sont pas additionnées, car elles peuvent contenir des tests communs.

La différence entre les 350 tests de la campagne élargie et les 275 tests de la campagne du 24 novembre ne permet pas, à elle seule, de conclure à une amélioration ou à une dégradation de la qualité du projet. Une comparaison précise nécessiterait l'inventaire des tests et des configurations utilisés lors de chaque campagne.

Les mesures de couverture de 75,07 % des lignes et de 61,40 % des branches appartiennent exclusivement à la campagne élargie. Elles ne sont pas présentées comme les mesures de couverture de la campagne du 24 novembre.

### 2.1. Campagne du 24 novembre 2026

| Contrôle                       | Résultat communiqué                  |
| ------------------------------ | ------------------------------------ |
| Configuration de compilation   | Release                              |
| Compilation .NET               | Réussie                              |
| Durée de compilation           | 3,5 secondes                         |
| Tests exécutés                 | 275                                  |
| Tests réussis                  | 275                                  |
| Tests échoués                  | 0                                    |
| Tests ignorés                  | 0                                    |
| Audit NuGet                    | Aucune vulnérabilité connue signalée |
| Construction de l'image Docker | Réussie                              |
| Démarrage du conteneur         | Réussi                               |
| Environnement ASP.NET Core     | Production                           |

Ces résultats sont également référencés dans la documentation de déploiement Docker et de maintenance.

Ils constituent les derniers résultats communiqués à la date de rédaction de ce document. Ils ne remplacent pas une éventuelle nouvelle campagne sur la version définitive destinée au jury.

## 3. Analyse des résultats

La campagne élargie montre qu'au moment de son exécution, les 350 tests annoncés ont réussi. La campagne du 24 novembre confirme également la réussite de l'ensemble des 275 tests exécutés lors de cette validation.

Ces résultats constituent des indicateurs de stabilité des comportements testés, mais ne garantissent pas l'absence de défauts dans l'ensemble de l'application.

| Mesure                               | Interprétation                                                                                   |
| ------------------------------------ | ------------------------------------------------------------------------------------------------ |
| 100 % de réussite — campagne élargie | Aucun échec parmi les 350 tests annoncés.                                                        |
| 100 % de réussite — 24 novembre      | Aucun échec ni test ignoré parmi les 275 tests exécutés.                                         |
| 75,07 % des lignes couvertes         | Environ trois quarts des lignes mesurées ont été exécutées par les tests de la campagne élargie. |
| 61,40 % des branches couvertes       | Une partie importante des chemins conditionnels a été parcourue.                                 |
| 24,93 % des lignes non couvertes     | Des lignes incluses dans la mesure n'ont pas été exécutées.                                      |
| 38,60 % des branches non couvertes   | Des alternatives conditionnelles incluses dans la mesure n'ont pas été parcourues.               |

### 3.1. Interprétation de la couverture

La couverture dépend du périmètre et de la configuration de l'outil de mesure.

Elle ne représente ni le pourcentage de fonctionnalités terminées, ni un score de sécurité. Une ligne exécutée par un test n'est pas nécessairement entièrement validée dans tous ses comportements possibles.

La couverture des branches constitue un axe d'amélioration, notamment pour les conditions complexes, les situations exceptionnelles et les cas limites.

La priorité retenue est la validation des règles métier critiques plutôt que l'augmentation artificielle de la couverture.

### 3.2. Limites des résultats automatisés

La réussite des tests automatisés ne permet pas, à elle seule, de garantir :

- L'absence de vulnérabilités.

- Le fonctionnement de tous les parcours utilisateurs.

- La compatibilité avec tous les environnements.

- La résistance à une charge importante.

- La réussite d'une restauration complète des données.

- Le bon fonctionnement de toutes les intégrations externes.

Les tests automatisés doivent donc être complétés par des contrôles manuels et des vérifications techniques ciblées.

## 4. Contrôles et corrections intervenus pendant le développement

Les travaux rapportés au cours du projet comprennent les contrôles suivants. Leur présence dans cette liste ne signifie pas que tous les scénarios associés disposent d'un test automatisé ou d'un rapport individuel archivé.

| Domaine                   | Travaux ou contrôles rapportés                                                                | Point à confirmer sur la version finale                                       |
| ------------------------- | --------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------- |
| Authentification          | Corrections des parcours d'inscription, de connexion et de gestion du mot de passe.           | Parcours valide et cas de refus.                                              |
| Autorisations             | Séparation des rôles Admin et Player, protections côté serveur.                               | Accès direct aux ressources protégées.                                        |
| Tournois                  | Corrections des inscriptions, du cycle de vie et de la clôture ; tests de clôture rapportés.  | Transitions, délais et restrictions.                                          |
| Événements communautaires | Corrections du service de participation.                                                      | Participation et désinscription.                                              |
| Administration            | Correction d'un problème d'accès ; test de régression rapporté.                               | Accès Admin et refus Player.                                                  |
| PostgreSQL                | Requêtes Entity Framework Core réussies dans les journaux du déploiement du 24 novembre.      | Fonctionnement des opérations critiques sur les données.                      |
| LiteDB                    | Conservation des notes d'administration et présence du fichier après recréation du conteneur. | Conservation et consultation des données après redémarrage.                   |
| Data Protection           | Présence d'une clé préexistante après recréation du conteneur.                                | Continuité des mécanismes cryptographiques avec une configuration compatible. |
| Docker                    | Construction et démarrage du conteneur en environnement Production.                           | Démarrage et persistance avec la configuration finale.                        |
| HTTPS                     | Déploiement local accessible en HTTPS.                                                        | Accessibilité et validité du certificat.                                      |
| Accessibilité             | Contrôles des réglages de lecture et des raccourcis clavier rapportés.                        | Navigation et réglages sur la version finale.                                 |

## 5. Campagne finale automatisée

Cette section est réservée aux résultats de la dernière campagne exécutée sur la version définitive du projet.

| Indicateur                               | Résultat final observé  |
| ---------------------------------------- | ----------------------- |
| Date d'exécution                         | À renseigner            |
| Version ou identifiant Git du code testé | À renseigner            |
| Compilation                              | À renseigner            |
| Nombre total de tests                    | À renseigner            |
| Tests réussis                            | À renseigner            |
| Tests échoués                            | À renseigner            |
| Tests ignorés                            | À renseigner            |
| Couverture des lignes                    | À renseigner si mesurée |
| Couverture des branches                  | À renseigner si mesurée |
| Référence du rapport ou de la capture    | À renseigner            |

### 5.1. Commandes de validation

Depuis la racine du dépôt, avec un environnement de test correctement configuré :

```
dotnet restore .\Esportify.Api.Tests\Esportify.Api.Tests.csprojdotnet build .\Esportify.Api.Tests\Esportify.Api.Tests.csproj -c Release --no-restore --no-incrementaldotnet test .\Esportify.Api.Tests\Esportify.Api.Tests.csproj -c Release --no-build --logger "trx;LogFileName=Resultats_Tests.trx"
```

Vérifier le résultat de chaque commande avant de poursuivre.

Les tests nécessitant une base de données doivent utiliser exclusivement l'environnement de test prévu à cet effet, conformément aux procédures de maintenance et aux protections définies dans le projet.

Le rapport TRX permet de conserver les résultats détaillés de la campagne et d'identifier les éventuels tests en échec.

## 6. Campagne finale manuelle

Reporter les résultats effectivement observés pour les scénarios définis dans `Tests_Manuels.md`.

| Scénarios | Domaine                                     | Statut final |
| --------- | ------------------------------------------- | ------------ |
| M01 à M04 | Accès public et authentification            | À renseigner |
| M05 à M06 | Autorisations et administration             | À renseigner |
| M07 à M08 | Gestion des compétitions                    | À renseigner |
| M09 à M13 | Inscriptions, participation et cycle de vie | À renseigner |
| M14       | Réinitialisation du mot de passe            | À renseigner |
| M15       | Persistance                                 | À renseigner |
| M16 à M17 | Responsive design et accessibilité          | À renseigner |
| M18       | Protection antiforgery                      | À renseigner |

En cas de résultats différents au sein d'un groupe, détailler les références individuelles concernées.

Les statuts utilisés sont les suivants :

- **Réussi :** le comportement observé correspond au résultat attendu.

- **Échoué :** le comportement observé ne correspond pas au résultat attendu.

- **Non exécuté :** le scénario n'a pas encore été vérifié.

- **Non applicable :** le scénario ne concerne pas la configuration testée, avec justification.

## 7. Suivi des anomalies

Pour toute anomalie constatée pendant la campagne finale, consigner sa référence, le comportement observé, la correction apportée et le résultat du nouveau contrôle.

### 7.1. Anomalies historiques documentées

| Anomalie                                                     | Correction apportée                                          | Résultat rapporté                              |
| ------------------------------------------------------------ | ------------------------------------------------------------ | ---------------------------------------------- |
| Bibliothèque GSSAPI manquante dans Docker                    | Installation du paquet `libgssapi-krb5-2`.                   | Message d'erreur absent des derniers journaux. |
| Conflit de configuration des ports ASP.NET Core              | Harmonisation de la configuration d'écoute HTTPS.            | Avertissement absent des derniers journaux.    |
| Risque de perte des notes lors de la recréation du conteneur | Utilisation de volumes Docker nommés.                        | Fichier LiteDB retrouvé après recréation.      |
| Problème d'accès à l'administration                          | Correction des mécanismes d'accès et contrôle de régression. | Correction rapportée pendant le développement. |

### 7.2. Traitement des nouvelles anomalies

La procédure de traitement comprend les étapes suivantes :

1. Identifier et reproduire l'anomalie.

2. Déterminer son origine.

3. Évaluer son impact sur les fonctionnalités et la sécurité.

4. Corriger les éléments concernés.

5. Exécuter les tests ciblés.

6. Exécuter les tests de régression nécessaires.

7. Documenter le résultat et clôturer l'anomalie si la correction est validée.

L'absence d'anomalie ouverte ne devra être déclarée qu'après vérification.

## 8. Preuves à conserver

- Rapport ou capture de la synthèse des tests automatisés.

- Rapport TRX de la campagne finale.

- Rapport de couverture, si une nouvelle mesure est effectuée.

- Résultat de la compilation Release.

- Résultat de l'audit des dépendances NuGet.

- Captures ciblées des parcours manuels significatifs.

- Résultats des contrôles de persistance PostgreSQL et LiteDB.

- Résultats des contrôles Docker et HTTPS.

- Référence de la version testée afin d'associer les résultats au code livré.

Les preuves sont conservées dans le répertoire `Preuves`.

Les captures déjà présentes dans les autres documents ne sont pas dupliquées. Les informations sensibles, les mots de passe, les chaînes de connexion et les données personnelles doivent être masqués avant diffusion.

## 9. Conclusion

Le développement d'Esportify+ s'est accompagné de plusieurs campagnes de tests permettant de contrôler les fonctionnalités, les règles métier et la stabilité de l'application.

Les principaux résultats communiqués sont les suivants :

- Campagne initiale : 12 tests réussis sur 12.

- Campagne élargie : 350 tests réussis sur 350.

- Couverture historique des lignes : 75,07 %.

- Couverture historique des branches : 61,40 %.

- Campagne du 24 novembre 2026 : 275 tests réussis sur 275, sans échec ni test ignoré.

- Compilation Release réussie.

- Construction et démarrage du conteneur Docker réussis.

- Aucune vulnérabilité NuGet connue signalée lors du dernier audit communiqué.

Ces résultats montrent la stabilité des comportements contrôlés lors des différentes campagnes.

Les efforts de validation ont porté principalement sur les règles métier, les autorisations, la sécurité des accès, la persistance des données et le déploiement de l'application.

Les axes d'amélioration concernent notamment la couverture des branches, les cas exceptionnels, les tests de charge et la validation complète des procédures de restauration.

La validation définitive sera établie à partir des résultats observés sur la version destinée au jury, sans confondre les résultats historiques et ceux du code livré.


---

## Validation finale du 28 novembre 2026

| Indicateur | Resultat |
|---|---:|
| Tests executes | 275 |
| Tests reussis | 275 |
| Tests en echec | 0 |
| Tests ignores | 0 |
| Taux de reussite | 100 % |
| Couverture des lignes | 28,77 % |
| Couverture des branches | 48,73 % |
| Compilation Release | Reussie |
| Conformite C# | Validee |
| Migrations EF Core appliquees | 15 |
| Vulnerabilites NuGet detectees | 0 |
| Vulnerabilites NPM detectees | 0 |
| Secrets detectes par Gitleaks | 0 |
| Integrite Git | Validee |

Les controles ont ete effectues apres synchronisation
des 22 fichiers sources recuperes depuis AWS.

L'analyse Roslyn renforcee a produit 42 avertissements
pour le backend et 134 pour la compilation du projet
de tests incluant le backend, sans erreur de compilation.

Les avertissements sont documentes comme axes
d'amelioration technique.

Les campagnes historiques sont conservees.
La difference entre les 350 tests historiques annonces
et les 275 tests actuels reste non expliquee de maniere
exhaustive par les rapports disponibles.

Les resultats de securite correspondent au perimetre
des outils et des controles executes.

La validation GitHub Actions fera l'objet d'un
rapport distinct apres execution de la CI.
