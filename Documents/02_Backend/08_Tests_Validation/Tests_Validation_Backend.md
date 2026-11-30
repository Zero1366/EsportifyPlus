# Esportify+ — Tests et validation du back-end

**Périmètre :** projet `Esportify.Api.Tests`, application `backend/` — ASP.NET Core 10.\
**Base documentaire :** export Repomix `EsportifyPlus.xml` du 24 novembre 2026.\
**Nature de cette revue :** examen statique des tests et de leur infrastructure. Aucun `dotnet test` n'a été exécuté pour produire ce document.

## 1. Pourquoi plusieurs niveaux de tests ?

Un test unitaire vérifie une règle ou un composant sans démarrer nécessairement toute l'application. Un test d'intégration s'intéresse à plusieurs composants qui fonctionnent ensemble. Un test HTTP examine une requête réellement envoyée à l'hôte de test ASP.NET Core, depuis son entrée jusqu'à la réponse. Certains scénarios vérifient aussi les changements enregistrés dans PostgreSQL. **Ces niveaux ne sont pas interchangeables** : vérifier une méthode de validation ne démontre pas qu'un parcours utilisateur fonctionne de bout en bout dans un navigateur.

Le projet utilise **xUnit** (`[Fact]`, `[Theory]`), `Microsoft.AspNetCore.Mvc.Testing` pour les parcours HTTP, et `coverlet.collector` pour la collecte de couverture. L'existence de ces packages ne constitue pas, à elle seule, une mesure de couverture.

## 2. Comment démarre un test d'intégration ?

`EsportifyWebApplicationFactory` construit un hôte ASP.NET Core en environnement `Testing`. Elle exige une connexion explicite à la base PostgreSQL de test, lue depuis `ESPORTIFY_TEST_CONNECTION` ou `ConnectionStrings:IntegrationTest` (user secrets). Elle configure également un **fichier LiteDB temporaire propre à la factory**, remplace l'expéditeur SMTP par `TestEmailSender` et force une validation rapprochée du security stamp pour les vérifications d'authentification.

Dans `Program.cs`, les services hébergés de simulation ne démarrent pas en environnement `Testing`. Il ne faut donc pas confondre les tests qui **appellent explicitement** les services de simulation avec une observation de leurs tâches automatiques en conditions normales.

`TestDatabaseFixture.InitializeAsync()` refuse de poursuivre si le fournisseur n'est pas PostgreSQL, si la base ne s'appelle pas `esportify_test`, si la connexion échoue ou si des migrations sont en attente. La fixture prépare ensuite des comptes de test avec les rôles **Admin** et **Player**. Elle n'applique pas elle-même les migrations. Les scénarios doivent nettoyer les données qu'ils créent, sans vider arbitrairement la base.

**Conséquence :** un test connecté n'est reproductible que lorsque la base de test est disponible, configurée et migrée. Un échec de connexion n'est pas nécessairement une régression du code métier.

## 3. Du scénario à la preuve : mécanisme d'un test HTTP

Prenons le cas d'une inscription à un tournoi, illustré notamment par `TournamentConcurrencyTests.cs` :

1. Une fixture prépare les comptes et vérifie l'isolation de la base de test.
2. Le scénario crée un tournoi temporaire, puis authentifie plusieurs joueurs.
3. Les clients envoient des requêtes d'inscription au contrôleur HTTP.
4. Le serveur vérifie le rôle, les règles métier et les contraintes de persistance.
5. Les assertions vérifient les réponses HTTP ; le test peut ensuite relire la table `TournamentRegistrations` avec EF Core pour examiner les inscriptions réellement enregistrées.
6. Un bloc `finally` nettoie les enregistrements temporaires afin de ne pas altérer les scénarios suivants.

Cet enchaînement permet de vérifier une propriété métier plus fortement qu'en inspectant seulement une méthode isolée : la réponse de l'API **et** l'état de la base sont examinés.

## 4. Mécanismes effectivement couverts dans le code

### Identité, sécurité et administration

`AuthenticationPageTests`, `RegistrationPageTests`, `AccountRecoveryHttpIntegrationTests`, `SecurityStampTests` et `RateLimitingPageTests` exercent des comportements liés aux formulaires et à l'identité. `AdministrationSecurityTests`, `NegativeSecurityAndValidationTests` et plusieurs audits ciblés examinent les restrictions de rôles, les opérations administratives et les scénarios refusés.

L'objectif de ces tests est de contrôler non seulement qu'une action valide aboutit, mais aussi qu'une action interdite n'est **pas** exécutée. Les assertions sur les codes 400, 401, 403, 404, 409 ou 429 ne doivent être citées qu'avec le scénario qui les produit : un code seul ne démontre pas une protection complète.

### Tournois, inscriptions et concurrence

`TournamentRegistrationTests`, `TournamentConcurrencyTests`, `AuditModificationTournoisTests`, `AuditClotureTournoisTests`, `FinalLifecycleRulesTests` et les tests de simulation portent notamment sur les inscriptions, les capacités, les changements d'état et les opérations proches des échéances. Les tests concurrents sont importants pour vérifier qu'une place ne peut pas être attribuée deux fois malgré des requêtes simultanées.

### Événements et matchs amicaux

Les classes `CommunityEventValidationTests`, `CommunityEventP04IntegrationTests`, `CommunityEventReadRealDatabaseTests`, `AuditModificationMatchsTests` et `AuditEvenementsMatchsProtectionsTests` examinent les règles de validation, la lecture des événements, les comportements des matchs amicaux et leurs restrictions. Certains scénarios relisent les données via le vrai fournisseur PostgreSQL de test.

### Persistance, isolation et traitements automatiques

`LiteDbIsolationTests` vérifie l'utilisation d'un fichier de notes temporaire distinct de l'emplacement applicatif principal. `AppDbContextDesignTimeFactoryTests` vérifie des comportements de configuration de la base. `SimulationServicesIntegrationTests` invoque les services de simulation dans des scénarios contrôlés. `ProductionErrorTests` vérifie qu'une erreur interne ne dévoile pas un message sensible dans la réponse API.

**Limite importante :** le code comporte des tests de types différents ; leur seule présence ne signifie pas qu'ils ont tous été exécutés avec succès sur la dernière version du projet.

## 5. Lecture correcte des résultats

Le rapport historique TRX retrouvé confirme 350/350 tests réussis. Le rapport Cobertura associé à Evaluation atteste 30,59 % des lignes et 46,11 % des branches. Les anciens taux annoncés de 75,07 % et 61,40 % ne sont pas corroborés. Cette revue Repomix reste une analyse statique, non une nouvelle exécution. Voir [les résultats et preuves](../Tests/Resultats_Tests.md).

Pour établir un résultat vérifiable, il faut conserver ensemble : la commande de lancement, la date, le commit ou l'état des sources, la sortie de `dotnet test`, le nombre de tests réussis/échoués/ignorés et, si elle a été collectée, la couverture avec son outil et son périmètre. Il faut aussi distinguer un test réellement connecté à PostgreSQL d'un test utilisant des objets simulés ou une base en mémoire.

### Commandes de vérification (à exécuter sur la machine de développement)

À la racine de la solution :

```powershell
dotnet test .\Esportify.Api.Tests\Esportify.Api.Tests.csproj --configuration Release
```

Pour demander une collecte de couverture, si le collecteur est disponible :

```powershell
dotnet test .\Esportify.Api.Tests\Esportify.Api.Tests.csproj --configuration Release --collect:"XPlat Code Coverage"
```

**Prérequis :** PostgreSQL de test accessible, base `esportify_test` à jour et configuration de connexion de test explicite. Ne pas utiliser la chaîne de connexion de production. Les commandes ci-dessus sont des consignes de reproduction, pas des exécutions attestées.

## 6. Validation manuelle : ce qu'elle doit prouver

Les tests automatisés ne remplacent pas le contrôle visuel ni l'utilisation réelle du site. La validation manuelle pourra comprendre : accès visiteur et pages publiques, création de compte et confirmation e-mail, connexion/déconnexion, accès aux rubriques Player/Admin, création et gestion de compétitions, messages d'erreur visibles, fonctionnement en HTTPS, comportement responsive et fonctionnement dans Docker.

Pour chaque vérification, consigner la **date**, le **profil**, la **fonction testée**, les **étapes**, le **résultat attendu**, le **résultat observé** et la **preuve correspondante**. Une capture d'interface montre un état à l'écran ; elle ne suffit pas à prouver l'autorisation côté serveur ni la transaction en base.

La validation manuelle listée ici est un **plan de vérification**, et non une attestation que ces actions ont toutes été réalisées pendant la présente revue.

## 7. Limites et traçabilité

| Type de preuve | Ce qu'elle permet de conclure | Ce qu'elle ne démontre pas seule |
|---|---|---|
| Code de test | Scénario et assertions programmés | Réussite à la dernière exécution |
| Résultat `dotnet test` daté | Réussite/échec des cas exécutés | Absence de toute faille ou de tout bug |
| Couverture collectée | Part de code instrumenté parcouru | Qualité des assertions et exhaustivité métier |
| Lecture PostgreSQL de test | État de la base de test après opération | Bon fonctionnement de la production |
| Capture du navigateur | État visible de l'interface | Contrôles serveur et persistance |

**Fichiers sources essentiels :** `Esportify.Api.Tests/Esportify.Api.Tests.csproj`, `EsportifyWebApplicationFactory.cs`, `TestDatabaseFixture.cs`, `TournamentConcurrencyTests.cs`, `LiteDbIsolationTests.cs`, `CommunityEventReadRealDatabaseTests.cs`, `RateLimitingPageTests.cs`, `ProductionErrorTests.cs` et `backend/Program.cs`.

**Conclusion :** Esportify+ possède une infrastructure de tests variée et des scénarios consacrés aux risques métier et de sécurité. La validation finale nécessite toutefois une sortie d'exécution datée et des preuves manuelles distinctes. Le présent document décrit le **mécanisme de vérification**, pas une certification générale du produit.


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

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
