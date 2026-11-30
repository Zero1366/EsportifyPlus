# Documentation Esportify+ — guide du jury

[Accueil du projet](../README.md) | [Application](https://esportify.duckdns.org/)

Le CCP2 est au centre de la soutenance ; le CCP1 est conservé comme contexte. Les index facilitent la consultation des preuves existantes.

## Parcours par compétence

| Compétence | Documentation | Preuves principales |
|---|---|---|
| CP5 — Base de données relationnelle | [PostgreSQL et EF Core](02_Backend/04_PostgreSQL_EFCore/README.md) | [MCD](02_Backend/15_Modelisation_des_Donnees/MCD.png), [MLD](02_Backend/15_Modelisation_des_Donnees/MLD.png), [MPD](02_Backend/15_Modelisation_des_Donnees/MPD_EsportifyPlus.png) |
| CP6 — Accès SQL et NoSQL | [C# et accès aux données](02_Backend/05_CSharp_ASPNET_API/README.md) | [AppDbContext](02_Backend/04_PostgreSQL_EFCore/03_AppDbContext.png), [LiteDB](02_Backend/05_CSharp_ASPNET_API/16_LiteDB_ProjectNotesService.png) |
| CP7 — Composants métier côté serveur | [Règles métier](02_Backend/02_Analyse_Regles_Metier/README.md), [Sécurité](02_Backend/14_Securite/README.md) | [Inscription concurrente et tests](02_Backend/Tests/README.md) |
| CP8 — Déploiement d'une application dynamique | [Docker](02_Backend/09_Deploiement_Docker/README.md), [Maintenance](02_Backend/10_Maintenance_Commandes/README.md) | [AWS et Brevo](02_Backend/17_Services_Production/README.md), [CI](02_Backend/13_Git_GitHub/README.md) |

## Accès aux dossiers

- [Front-end — CCP1 : conception, interfaces, accessibilité et captures](01_Frontend/README.md)
- [Back-end — CCP2 : architecture, données, sécurité, tests et déploiement](02_Backend/README.md)
- [Validation et livraison : reproductibilité, preuves, chronologie et IA](03_Validation_Livraison/README.md)

## Résultats et preuves prioritaires

- [Tests Release du 24 novembre : 275/275](02_Backend/Tests/Documentation_Test/08_Tests_Release.txt)
- [Historique vérifié et explication des campagnes](02_Backend/Tests/Resultats_Tests.md)
- [Extraits des preuves historiques](02_Backend/Tests/Documentation_Test/Synthese_Preuve_Historique.md)
- [Validation GitHub Actions](02_Backend/13_Git_GitHub/02_GitHub_Actions_Validation.png)
- [Audits de sécurité](02_Backend/14_Securite/README.md)
- [Reproductibilité et limites](03_Validation_Livraison/01_Reproductibilite_Installation.md)
- [Méthodologie IA et Repomix](03_Validation_Livraison/Methodologie_IA_Repomix.md)

Les rapports d'origine volumineux et les configurations sensibles ne sont pas publiés. Les résultats décrivent les campagnes datées, et non une garantie de sécurité absolue.
