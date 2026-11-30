# Synthèse des preuves historiques

[Retour aux tests](../README.md) | [Sommaire documentaire](../../../README.md)

Extraction locale du 30 novembre 2026. Les rapports originaux sont conservés hors Git. Cette synthèse ne constitue pas une nouvelle exécution.

Archive : `Esportify_Audit_Complet.zip`
SHA-256 : `FDBBC78079D9D364CC5E5930FAD477271A612C813F33C02CB6E905F7B4DF4BC7`

| Rapport TRX | Exécutés | Réussis | Échoués |
|---|---:|---:|---:|
| AuditEsportify.trx | 180 | 180 | 0 |
| Esportify_Actualisation.trx | 356 | 350 | 6 |
| Evaluation_9cd64eacd959474f80e9b6454041b5b4/validation.trx | 350 | 350 | 0 |

| Rapport Cobertura | Lignes | Branches |
|---|---:|---:|
| Audit250 (467833f2) | 30,71 % | 47,01 % |
| Audit250 (bd99a62f) | 30,70 % | 47,24 % |
| Audit300 | 30,75 % | 47,15 % |
| Audit350Final | 30,83 % | 47,29 % |
| Evaluation_9cd64eacd959474f80e9b6454041b5b4 | 30,59 % | 46,11 % |

Assembly : Esportify.Api. Les valeurs 75,07 % et 61,40 % annoncées auparavant ne sont pas corroborées. Les noms des dossiers ne prouvent pas à eux seuls le nombre de tests exécutés.

### Six échecs de l’actualisation

- Audit50ConditionsCritiquesTests.Administration_PaginationInvalide_Retourne400 : deux cas.
- AuditDerniereSessionTests.Admin_RefusePaginationInvalide.
- AuditAdministrationTournoisApprofondiTests.Administration_PaginationInvalide.
- AuditMetierRealisteTests.PaginationAdmin_RejetteValeursInvalides.
- CommunityEventP04IntegrationTests.EvenementReelEstClotureArchiveUneSeuleFois.

[Interprétation et historique](../Resultats_Tests.md) | [Preuve Release finale](08_Tests_Release.txt)

## Empreintes individuelles des pièces sources

- `Esportify.Api.Tests/TestResults/AuditEsportify.trx` : `744F37E51F68139E56778530D1BD17A7AC268F9948DD3B7918116A7FBAA572BC`
- `Esportify.Api.Tests/TestResults/Esportify_Actualisation.trx` : `0CBEB3846BAA91510E435629817AEECDF625E177D9CEBFF019AF0287AB85FE5E`
- `Esportify.Api.Tests/TestResults/Evaluation_9cd64eacd959474f80e9b6454041b5b4/validation.trx` : `0F7AD4C4FA17C8D1144A914A075F9F50D84C6E657F8DC12E0D17C4542D21CB5E`
- `Esportify.Api.Tests/TestResults/Audit250/467833f2-afaf-4e1b-95b5-17c4ea81513d/coverage.cobertura.xml` : `53B1A16DCE3818A3A1F09DEE70FD831338E90A4A19BF38967384D888EA29D971`
- `Esportify.Api.Tests/TestResults/Audit250/bd99a62f-ca1c-4653-9b81-1dac6c762727/coverage.cobertura.xml` : `28CFA27D8CF4FC108DA814867313A30986396F0C35807500A221A5B3AE82721B`
- `Esportify.Api.Tests/TestResults/Audit300/beb78993-ae4f-4b56-9ea9-c3b98230217e/coverage.cobertura.xml` : `EBA26907207587BB18F58AA81D5AB6F40302AD4D7D960A618C809628A26FCFA0`
- `Esportify.Api.Tests/TestResults/Audit350Final/b2c1dc9a-62b0-4602-a4c2-8253f3926c68/coverage.cobertura.xml` : `0277CF3A559E3160FB16A989DDD68DDAABDADBF312BDDBFE40D3C37249D9A448`
- `Esportify.Api.Tests/TestResults/Evaluation_9cd64eacd959474f80e9b6454041b5b4/9f0af3a1-c8fe-4e3f-bd35-ff39c9b43afd/coverage.cobertura.xml` : `CB6144A3F1EAAA94D89D63C3BE3871ED94A8D0A25D4AF228E00CDE855B64DF78`
