# Esportify+ — PostgreSQL et migrations EF Core

**Document technique — sources :** `Esportify-Sources.xml` et documentation native `docs.zip`.\
**Mise à jour :** 25 novembre 2026.\
**Périmètre :** modèle relationnel, migrations et procédures de maintenance du schéma.\
**Statut :** relevé statique des sources ; commandes de maintenance non exécutées lors de cette revue.

---

## Sommaire

- [1. Environnement technique](#1-environnement-technique)
- [2. Historique des migrations](#2-historique-des-migrations)
- [3. Cohérence du modèle et du script SQL](#3-cohérence-du-modèle-et-du-script-sql)
- [4. Protection de la cible PostgreSQL](#4-protection-de-la-cible-postgresql)
- [5. Procédure de migration](#5-procédure-de-migration)
- [6. Vérification et retour arrière](#6-vérification-et-retour-arrière)
- [7. Sources et limites](#7-sources-et-limites)

---

## 1. Environnement technique

L'application utilise Entity Framework Core (EF Core) et le fournisseur Npgsql pour gérer son modèle relationnel PostgreSQL. Les migrations versionnent les modifications du schéma indépendamment du code métier. Elles sont conservées dans `backend/Migrations/`.

| Composant                  | Référence                                 |
| -------------------------- | ----------------------------------------- |
| Framework applicatif       | ASP.NET Core 10 (`net10.0`)               |
| EF Core Design             | 10.0.0                                    |
| Identity EF Core           | 10.0.0                                    |
| Fournisseur Npgsql EF Core | 10.0.0                                    |
| Contexte                   | `Data/AppDbContext.cs`                    |
| Fabrique de conception     | `Data/AppDbContextDesignTimeFactory.cs`   |
| Modèle enregistré          | `Migrations/AppDbContextModelSnapshot.cs` |
| Base de test dédiée        | `esportify_test`                          |
| Base principale            | `esportify`                               |
| Rôle de migration          | `esportify_owner`                         |

La version du serveur PostgreSQL réellement utilisé doit être relevée sur le serveur. Elle ne peut pas être déduite de la version du fournisseur Npgsql.

Chaque migration comporte une méthode `Up` (application) et une méthode `Down` (retour arrière prévu par le code). Le snapshot représente le dernier modèle EF Core enregistré. La table technique `__EFMigrationsHistory` mémorise les migrations appliquées à une base particulière ; elle ne prouve pas à elle seule que le schéma réel est intact.

Le stockage LiteDB et les clés DataProtection ne relèvent pas des migrations PostgreSQL. Leur sauvegarde est traitée dans `Sauvegarde_Restauration.md`.

---

## 2. Historique des migrations

L'export des sources contient **15 migrations**, du 15 octobre au 18 novembre 2026. Le tableau décrit les opérations `Up` relevées dans leurs fichiers, dans leur ordre d'application.

| N°  | Identifiant EF Core                                 | Évolution du schéma                                                                                                   |
| --- | --------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------- |
| 1   | `20261015111322_InitialIdentity`                    | Création des sept tables Identity, de leurs clés et index.                                                            |
| 2   | `20261018212117_AddTournaments`                     | Création de `Tournaments` avec la relation vers le compte organisateur.                                               |
| 3   | `20261019114857_RenameOrganizerToAdmin`             | Renommage de `OrganizerId` en `AdminId`, de son index et de sa clé étrangère.                                         |
| 4   | `20261020180736_AddTournamentRegistrations`         | Création de `TournamentRegistrations`, relations joueur/tournoi et index unique du couple joueur-tournoi.             |
| 5   | `20261023140147_LimitDisplayNameLength`             | Limitation de `AspNetUsers.DisplayName` à 30 caractères.                                                              |
| 6   | `20261027153639_AddFriendlyMatches`                 | Création de `FriendlyMatches` et ajout du contrôle de capacité des tournois.                                          |
| 7   | `20261027224100_AddTournamentResults`               | Ajout des résultats, scores, équipes et date de clôture ; contrôles de cohérence et capacité.                         |
| 8   | `20261028193042_AddTournamentPerformanceStats`      | Ajout de `MatchDurationMinutes`, `MvpPlayerName` et `RoundsPlayed`.                                                   |
| 9   | `20261029123551_AddTournamentSimulation`            | Ajout de `IsSimulated`, `SimulatedPlayersCount` et contrôle du nombre simulé.                                         |
| 10  | `20261029234918_AddFriendlyMatchRegistrations`      | Création de `FriendlyMatchRegistrations`, index unique de participation et contrôle de capacité des matchs.           |
| 11  | `20261030123257_AddCommunityEvents`                 | Création de `CommunityEvents` avec contraintes sur dates, dons, compteurs, simulation et clôture.                     |
| 12  | `20261101150216_AddEventParticipationAndActivity`   | Ajout de `Category` ; création des activités et inscriptions communautaires, clés, index et contrôle de catégorie.    |
| 13  | `20261101150753_AddTournamentOfficialCommunityType` | Ajout de `IsOfficial` aux tournois et contrainte réservant les simulations aux tournois officiels.                    |
| 14  | `20261117204621_AddTournamentQuickMode`             | Ajout de `IsQuickMode`, `QuickStartDate`, contrainte de cohérence et ajout conditionnel de `CommunityEvents.IsQuick`. |
| 15  | `20261118235736_AddTournamentAndEventVisibility`    | Ajout de `IsVisible` aux tournois et événements, avec valeur initiale vraie.                                          |

### Points de vigilance

- La réduction de `DisplayName` à 30 caractères exige que les valeurs existantes respectent cette longueur.
- Les contraintes ajoutées aux tables existantes peuvent échouer si les données antérieures ne respectent pas les nouvelles règles.
- `AddTournamentQuickMode` ajoute `CommunityEvents.IsQuick` uniquement si la colonne n'existe pas dans le schéma `public`. Sa méthode `Down` la conserve volontairement : elle pouvait préexister. Le retour arrière n'est donc pas une inversion intégrale de cette opération conditionnelle.
- `AddTournamentAndEventVisibility` initialise les colonnes de visibilité à `true` ; les enregistrements existants deviennent visibles lors de l'ajout des colonnes.

Le dictionnaire des données et le MLD décrivent les tables métier et Identity issues du modèle final. Il est inutile de recopier toutes leurs colonnes dans cet historique.

---

## 3. Cohérence du modèle et du script SQL

| Source                                                    | Constat                                                |
| --------------------------------------------------------- | ------------------------------------------------------ |
| Fichiers C# de migrations                                 | 15 migrations recensées                                |
| `AppDbContextModelSnapshot.cs`                            | Modèle de référence enregistré                         |
| `database/database-sql/esportify_test_all_migrations.sql` | 13 identifiants de migration insérés dans l'historique |
| Base PostgreSQL réelle                                    | Non interrogée pendant cette revue                     |

> **Écart documentaire constaté :** le script SQL existant s'arrête à `20261101150753_AddTournamentOfficialCommunityType`. Il ne contient pas les migrations du 17 et du 18 novembre (mode rapide et visibilité). Malgré son nom, il ne constitue donc pas un script complet de l'état actuel. Il faut régénérer un script à partir des migrations C# avant toute nouvelle installation fondée sur SQL. Le script existant n'est pas modifié par ce document.

Le snapshot ne doit pas être utilisé comme preuve de l'état réel de la base. Les migrations, le modèle et les objets PostgreSQL doivent être comparés séparément.

---

## 4. Protection de la cible PostgreSQL

La classe `AppDbContextDesignTimeFactory` impose les contrôles suivants lors de la création du contexte par les outils EF Core.

| Variable d'environnement           | Rôle et validation                                                             |
| ---------------------------------- | ------------------------------------------------------------------------------ |
| `ESPORTIFY_DESIGNTIME_CONNECTION`  | Connexion PostgreSQL explicite, avec `Host`, `Port`, `Database` et `Username`. |
| `ESPORTIFY_DESIGNTIME_TARGET`      | `esportify_test` (par défaut si absente) ou `esportify`.                       |
| `ESPORTIFY_DESIGNTIME_HOST`        | Hôte obligatoire, identique à celui de la connexion ; un seul hôte.            |
| `ESPORTIFY_DESIGNTIME_PORT`        | Port obligatoire compris entre 1 et 65535, identique à celui de la connexion.  |
| `ESPORTIFY_MAIN_MIGRATION_CONFIRM` | Pour la cible principale uniquement : `I_HAVE_VALIDATED_BACKUP`.               |

Le nom de la base et le rôle de connexion sont contrôlés ; seul `esportify_owner` est accepté pour ces opérations. La cible de test exige un hôte local (`localhost`, `127.0.0.1` ou `::1`). Le rôle applicatif `esportify_app` n'est pas accepté par cette fabrique.

La confirmation de sauvegarde est un verrou déclaratif : elle ne vérifie pas automatiquement l'existence ni la restaurabilité d'un fichier de sauvegarde. Ne la définir qu'après une vérification réelle.

Ces protections concernent la fabrique de conception ; elles ne remplacent pas les permissions PostgreSQL et ne s'appliquent pas automatiquement aux scripts SQL exécutés directement dans pgAdmin.

---

## 5. Procédure de migration

Les commandes ci-dessous sont des procédures proposées pour la maintenance. Elles sont à lancer depuis la racine du dépôt, dans PowerShell. Elles ne sont pas une liste de commandes exécutées pendant cette revue.

### 5.1 Préparation et contrôle en test

Prérequis : SDK .NET 10, outil `dotnet-ef` compatible avec EF Core 10, serveur local, base de test dédiée et rôle autorisé. Adapter le port au serveur réel. `Read-Host -MaskInput` nécessite PowerShell 7.2 ou ultérieur.

```
dotnet ef --version
if ($LASTEXITCODE -ne 0) { throw 'Outil EF Core indisponible' }

dotnet build backend/Esportify.Api.csproj
if ($LASTEXITCODE -ne 0) { throw 'Compilation échouée : migration annulée' }
```

Arrêter la procédure si la compilation échoue. Configurer ensuite la destination et saisir la chaîne de connexion de test avec le rôle `esportify_owner`, sans l'inscrire dans un fichier partagé ni dans le dépôt.

```
$efArgs = @('--project', 'backend/Esportify.Api.csproj',
            '--startup-project', 'backend/Esportify.Api.csproj')
try {
    Remove-Item Env:ESPORTIFY_MAIN_MIGRATION_CONFIRM -ErrorAction SilentlyContinue
    $env:ESPORTIFY_DESIGNTIME_TARGET = 'esportify_test'
    $env:ESPORTIFY_DESIGNTIME_HOST = '127.0.0.1'
    $env:ESPORTIFY_DESIGNTIME_PORT = '5432'
    $env:ESPORTIFY_DESIGNTIME_CONNECTION = Read-Host 'Connexion PostgreSQL de test' -MaskInput

    dotnet ef migrations list @efArgs
    if ($LASTEXITCODE -ne 0) { throw 'Liste des migrations échouée' }

    dotnet ef migrations has-pending-model-changes @efArgs
    if ($LASTEXITCODE -ne 0) { throw 'Modèle à vérifier avant migration' }

    $reviewPath = Join-Path ([System.IO.Path]::GetTempPath()) 'Esportify-migration-review.sql'
    dotnet ef migrations script --idempotent @efArgs --output $reviewPath
    if ($LASTEXITCODE -ne 0) { throw 'Génération SQL échouée' }

    Write-Host "Script SQL à relire : $reviewPath"
    # Relire le SQL et vérifier la destination avant de poursuivre.
    if ((Read-Host 'SQL relu et base de test confirmée ? Saisir OUI') -cne 'OUI') {
        throw 'Migration annulée'
    }
    dotnet ef database update @efArgs
    if ($LASTEXITCODE -ne 0) { throw 'Migration échouée' }
    dotnet ef migrations list @efArgs
    if ($LASTEXITCODE -ne 0) { throw 'Contrôle final échoué' }
} finally {
    'ESPORTIFY_DESIGNTIME_CONNECTION', 'ESPORTIFY_DESIGNTIME_TARGET',
    'ESPORTIFY_DESIGNTIME_HOST', 'ESPORTIFY_DESIGNTIME_PORT',
    'ESPORTIFY_MAIN_MIGRATION_CONFIRM' | ForEach-Object {
        Remove-Item "Env:$_" -ErrorAction SilentlyContinue
    }
}
```

Le script idempotent se fonde sur l'historique des migrations pour appliquer celles qui manquent. Il doit être relu et testé ; il ne corrige pas nécessairement un schéma modifié manuellement. Le fichier SQL de revue est généré dans le répertoire temporaire du système, hors du dépôt. La procédure efface les cinq variables de conception en fin de session de travail ; utiliser un terminal dédié pour ne pas perdre une configuration préexistante.

### 5.2 Création d'une migration future

Uniquement après une modification volontaire du modèle, avec les variables de conception configurées pour le test :

```
dotnet ef migrations add NomDeLaModification --project backend/Esportify.Api.csproj --startup-project backend/Esportify.Api.csproj
```

Relire `Up`, `Down` et le snapshot, puis vérifier les données existantes et tester la migration. Il n'est pas nécessaire de créer une migration pour un changement exclusivement documentaire.

### 5.3 Application sur la base principale

1. Identifier la destination exacte et vérifier les droits du rôle de migration.
2. Planifier une interruption des écritures si nécessaire et valider une sauvegarde restaurable.
3. Vérifier sur la base de test les mêmes migrations et relire le SQL correspondant.
4. Configurer les variables de conception pour `esportify`, l'hôte et le port réels, et la connexion owner. Ne pas réutiliser la connexion de test.
5. Définir la confirmation `ESPORTIFY_MAIN_MIGRATION_CONFIRM` seulement après validation effective de la sauvegarde.
6. Appliquer les migrations avec `dotnet ef database update` et les mêmes arguments de projet, puis contrôler l'historique, les contraintes et les droits applicatifs. En cas d'échec, ne pas poursuivre aveuglément.
7. Effacer les variables sensibles de la session après intervention, puis vérifier les parcours applicatifs avant reprise du service.

La procédure de sauvegarde et de restauration sera détaillée dans le document associé. Le code `Program.cs` relevé ne contient pas d'appel automatique à `Database.Migrate()` ; l'initialisation Identity n'est pas une migration du schéma.

---

## 6. Vérification et retour arrière

### 6.1 Contrôles en lecture seule

Dans pgAdmin, ouvrir Query Tool sur la destination voulue et vérifier d'abord son identité :

```
SELECT current_database(), current_user;
SELECT version();
```

Si l'historique EF existe dans le schéma `public` :

```
SELECT "MigrationId", "ProductVersion"
FROM public."__EFMigrationsHistory"
ORDER BY "MigrationId";
```

Comparer les identifiants aux 15 migrations de la section 2. Ne pas se limiter au nombre de lignes.

```
SELECT table_name
FROM information_schema.tables
WHERE table_schema = 'public' AND table_type = 'BASE TABLE'
ORDER BY table_name;

SELECT table_name, column_name, data_type, is_nullable
FROM information_schema.columns
WHERE table_schema = 'public'
  AND table_name IN ('Tournaments', 'CommunityEvents')
ORDER BY table_name, ordinal_position;

SELECT conrelid::regclass AS table_name,
       conname, pg_get_constraintdef(oid) AS definition
FROM pg_constraint
WHERE connamespace = 'public'::regnamespace
ORDER BY table_name, conname;

-- Index physiques : définition, unicité et état de validité.
SELECT t.relname AS table_name,
       i.relname AS index_name,
       ix.indisunique AS is_unique,
       ix.indisprimary AS is_primary,
       ix.indisvalid AS is_valid,
       pg_get_indexdef(ix.indexrelid) AS definition
FROM pg_index AS ix
JOIN pg_class AS t ON t.oid = ix.indrelid
JOIN pg_class AS i ON i.oid = ix.indexrelid
JOIN pg_namespace AS n ON n.oid = t.relnamespace
WHERE n.nspname = 'public'
ORDER BY table_name, index_name;
```

Vérifier notamment `Tournaments.IsQuickMode`, `Tournaments.QuickStartDate`, `CommunityEvents.IsQuick` et `IsVisible` sur les deux tables. Comparer les noms, définitions et propriétés des index (y compris les index des clés primaires) au dictionnaire des données ; vérifier leur validité et les contraintes ; tester ensuite les opérations métier sur l'environnement prévu.

### 6.2 Retour arrière

Une migration inverse peut supprimer des colonnes ou des tables, et donc perdre des données. Le retour au code applicatif précédent ne restaure pas automatiquement le schéma.

Pour examiner une migration inverse, EF Core permet de générer un script en indiquant une migration de départ plus récente que la destination. Ne jamais appliquer ce script à la base principale sans analyse des pertes possibles, sauvegarde vérifiée et procédure de reprise. La restauration d'une sauvegarde validée dans un environnement isolé est à privilégier pour contrôler un scénario de récupération.

---

## 7. Sources et limites

- `Esportify-Sources.xml` : `backend/Migrations/` (15 migrations et snapshot), `backend/Data/AppDbContext.cs`, `backend/Data/AppDbContextDesignTimeFactory.cs`, `backend/Program.cs`, `backend/Esportify.Api.csproj` et `backend/database/database-sql/esportify_test_all_migrations.sql`.
- `docs.zip` : `docs/01_CSharp/08_Migrations/Esportify.Api.xml` et références PostgreSQL dans `docs/06_PostgreSQL/`.
- `Esportify.Api.Tests/AppDbContextDesignTimeFactoryTests.cs` : tests présents pour la destination de test, la confirmation principale, le port, l'hôte et le rôle.
- `Dictionnaire_Donnees.md` : détails du modèle relationnel ; `Sauvegarde_Restauration.md` : procédure de récupération associée.

**Vérification effectuée :** identification des 15 migrations et lecture des opérations de modification du schéma ; comparaison des identifiants avec le script SQL existant ; lecture de la fabrique de conception et de sa configuration.

**Non vérifié durant cette revue :** application des migrations sur une base vierge, état réel de la base principale, exécution des commandes proposées, résultat des tests et restauration effective. Les commentaires et références générés ne remplacent pas les sources C# ni les preuves d'exécution.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
