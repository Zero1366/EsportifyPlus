# Résultats des tests — Esportify+

[Accueil du projet](../../../README.md) | [Sommaire documentaire](../../README.md) | [Index des tests](README.md)

**Actualisation :** 30 novembre 2026.

Les campagnes sont distinctes et ne doivent pas être additionnées. Ce bilan distingue les rapports historiques, la validation locale Release et les validations CI documentées. Aucune nouvelle exécution de tests n'est annoncée par cette mise à jour documentaire.

## Chronologie et portée

| Campagne | Résultat | Nature de la preuve |
|---|---|---|
| Initiale | 12 tests annoncés | Bilan historique |
| Historique | 180/180 | AuditEsportify.trx |
| Historique | 350 réussites, 6 échecs / 356 | Esportify_Actualisation.trx |
| 11 novembre 2026 | 350/350 | Rapport validation.trx |
| 12 novembre 2026 | 274 réussites, 1 échec / 275 | Rapport TRX V4 |
| 24 novembre 2026 | 275/275 | Rapport Release |
| 28 novembre 2026 | 274 réussites, 1 échec / 275 | Rapport CI intermédiaire |
| 28 novembre 2026 | 275/275 | Validation finale documentée après corrections |

Couverture attestée du rapport associé à Evaluation : **30,59 % des lignes et 46,11 % des branches** (Esportify.Api). Les anciennes valeurs annoncées de 75,07 % et 61,40 % ne sont pas confirmées par les rapports retrouvés. Ne pas les utiliser comme mesure attestée.

## Pourquoi la suite a évolué

La comparaison des archives du 11 et du 14 novembre montre une réduction des jeux de données paramétrés et une réorganisation des classes. Exemple explicite : le commentaire de `Audit50ConditionsCritiquesTests` indique que la pagination déjà vérifiée dans `AuditMetierRealisteTests` n’est pas répétée. Les vérifications d’absence de persistance après une requête invalide ont été renforcées dans certains scénarios.

| Classe | 11 novembre (annotations) | 14 novembre (annotations) |
|---|---:|---:|
| Audit350DerniersCasTests | 18 | 2 |
| Audit50ConditionsCritiquesTests | 50 | 38 |
| AuditAdministrationTournoisApprofondiTests | 17 | 6 |
| AuditDerniereSessionTests | 20 | absente |
| AuditUltimeAccesTests | 12 | absente |
| AuditAdministrationComplement250Tests | 3 | absente |
| AuditMetierRealisteTests | 48 | 51 |

Ces chiffres sont des estimations Fact + InlineData, non des résultats d’exécution. L’absence d’une classe ne prouve pas la disparition de tous ses contrôles. La rationalisation privilégie la pertinence et la maintenabilité. La part exacte des 75 cas liée aux redondances, aux changements de périmètre ou aux contraintes de sécurité n’est pas intégralement établie.

## Fiabilisation des tests

La campagne de 356 cas présente cinq échecs liés à la pagination administrative (dont deux cas paramétrés de la même méthode) et un échec P04. Cela établit un recouvrement des scénarios, pas la cause exacte de chaque échec ni des 75 cas d’écart.

- 12 novembre : échec du scénario P04 de clôture et archivage unique.
- 19 novembre : échec historique du scénario de refus des doubles inscriptions (cause exacte non établie).
- 28 novembre : échec intermédiaire du scénario de sécurité administrative. Le commit `a32e13a` traite les conflits de création des rôles Identity et limite le parallélisme en CI. `f291c08` rend le test P04 autonome.
- Les protections de la base de test, les autorisations, les contrôles antiforgery et les tests de concurrence restent présents.

## Sources et preuves

- [Synthèse des preuves historiques (extraits non sensibles)](Documentation_Test/Synthese_Preuve_Historique.md)
- [Rapport Release](Documentation_Test/08_Tests_Release.txt)
- [Diagnostic CI et corrections](../13_Git_GitHub/Git_GitHub_Integration_Continue.md)
- [Code des tests](../../../Esportify.Api.Tests)

## Validation finale et contrôles complémentaires

| Contrôle | Résultat documenté |
|---|---|
| Release — 24 novembre | 275/275, aucun échec ni test ignoré |
| CI — 28 novembre, après corrections | 275/275, selon la validation finale documentée |
| Couverture finale rapportée le 28 novembre | 28,77 % des lignes, 48,73 % des branches ; rapport distinct des archives historiques |
| Compilation Release | Réussie |
| Roslyn | 42 avertissements pour le back-end et 134 pour la compilation du projet de tests incluant le back-end ; aucune erreur de compilation |
| Dépendances | Aucune vulnérabilité connue détectée lors des audits NuGet et npm rapportés |
| Gitleaks | Aucun secret détecté lors du contrôle rapporté ; ne constitue pas une garantie absolue |
| PostgreSQL | 15 migrations appliquées en production ; sauvegarde et restauration documentées |

- [Compilation Release](Documentation_Test/07_Compilation_Release.txt)
- [Tests Release](Documentation_Test/08_Tests_Release.txt)
- [Dépendances](Documentation_Test/09_Dependances_Vulnerables.txt)
- [Migrations EF](Documentation_Test/10_Migrations_EF.txt)
- [Preuve CI](../13_Git_GitHub/02_GitHub_Actions_Validation.png)
- [Audits de sécurité](../14_Securite/README.md)
- [Reproductibilité de l'installation](../../03_Validation_Livraison/01_Reproductibilite_Installation.md)

## Reproduction et tests manuels

Les tests connectés utilisent une base PostgreSQL de test isolée, distincte de la production. Le fichier LiteDB de test et l'expéditeur de courriels sont isolés selon les mécanismes du projet. Les prérequis et commandes sont décrits dans [Tests automatisés](Tests_automatises.md). La [revue statique du back-end](../08_Tests_Validation/Tests_Validation_Backend.md) détaille les fixtures et les contrôles HTTP.

Les scénarios de [Tests manuels](Tests_Manuels.md) sont un plan de contrôle. Aucun statut individuel M01–M18 n'est inventé en l'absence de rapport consolidé. Les preuves disponibles sont [l'atlas visuel](../../01_Frontend/10_Captures_Preuves/10_Atlas_visuel_EsportifyPlus.pdf), [la validation responsive](../../03_Validation_Livraison/03_Validation_Responsive.md), [la navigation](../../03_Validation_Livraison/02_Validation_Navigation.md) et [le scénario d'inscription](16_Test_Integration_Inscription.png).

La réussite des tests ne garantit ni l'absence de défauts, ni la sécurité absolue. La couverture dépend du périmètre instrumenté ; les tests de charge et l'installation complète sur machine vierge restent des axes de validation.
