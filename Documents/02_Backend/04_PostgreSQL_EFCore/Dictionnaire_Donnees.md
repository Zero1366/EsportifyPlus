# Esportify+ — Dictionnaire des données

**Document technique — modèle de données EF Core / PostgreSQL et LiteDB.**\
**Mise à jour :** 25 novembre 2026.\
**Périmètre :** modèle enregistré dans le snapshot EF Core fourni et stockage des notes internes.\
**Statut :** relevé statique ; aucune interrogation de la base réelle durant cette revue.

---

## Sommaire

- [1. Périmètre et conventions](#1-périmètre-et-conventions)
- [2. Comptes et autorisations](#2-comptes-et-autorisations)
- [3. Compétitions et participations](#3-compétitions-et-participations)
- [4. Stockage documentaire LiteDB](#4-stockage-documentaire-litedb)
- [5. Sources et limites](#5-sources-et-limites)

---

## 1. Périmètre et conventions

Le snapshot contient **14 tables et 103 colonnes** : sept tables Identity et sept tables métier. LiteDB est distinct de PostgreSQL. La table technique `__EFMigrationsHistory`, gérée par EF Core, ne fait pas partie du modèle métier recensé.

| Convention    | Signification                                                             |
| ------------- | ------------------------------------------------------------------------- |
| PK            | Clé primaire.                                                             |
| FK            | Clé étrangère.                                                            |
| NULL autorisé | Possibilité de stocker une valeur SQL NULL selon le modèle.               |
| Défaut SQL    | Valeur par défaut déclarée dans le snapshot.                              |
| Restrict      | Suppression du parent interdite tant que des lignes dépendantes existent. |
| Cascade       | Suppression des lignes dépendantes avec le parent.                        |

Le modèle comporte **18 index secondaires**, **14 clés primaires**, **16 clés étrangères** et **13 contraintes CHECK**. Les noms des index explicitement configurés sont repris du snapshot ; les autres noms d’index et de clés sont déduits des conventions EF Core et ne sont pas confirmés par interrogation du catalogue PostgreSQL. Les clés primaires disposent de leur propre index, non compté parmi les index secondaires.

Les types SQL sont ceux du snapshot. Les descriptions fonctionnelles sont une synthèse des noms et modèles ; une colonne Identity présente ne prouve pas que la fonctionnalité correspondante est activée. Les règles métier C# ne sont pas toutes des contraintes SQL. Une cellule sans défaut SQL explicite ne signifie pas que la propriété C# ne possède pas de valeur initiale. Les identifiants numériques signalés comme générés à l’ajout utilisent la stratégie Identity de Npgsql déclarée dans le snapshot.

---

## 2. Comptes et autorisations

### AspNetUsers

Comptes Identity et pseudonyme applicatif.

| Colonne                | Type PostgreSQL            | NULL autorisé | Particularité  | Description                                                 |
| ---------------------- | -------------------------- | ------------- | -------------- | ----------------------------------------------------------- |
| `Id`                   | `text`                     | Non           | PK             | Identifiant de l’enregistrement.                            |
| `AccessFailedCount`    | `integer`                  | Non           | —              | Nombre d’échecs de connexion.                               |
| `ConcurrencyStamp`     | `text`                     | Oui           | concurrence EF | Marqueur de concurrence optimiste.                          |
| `DisplayName`          | `character varying(30)`    | Non           | —              | Pseudonyme affiché.                                         |
| `Email`                | `character varying(256)`   | Oui           | —              | Adresse électronique.                                       |
| `EmailConfirmed`       | `boolean`                  | Non           | —              | Confirmation de l’adresse électronique.                     |
| `LockoutEnabled`       | `boolean`                  | Non           | —              | Activation du verrouillage du compte.                       |
| `LockoutEnd`           | `timestamp with time zone` | Oui           | —              | Fin du verrouillage.                                        |
| `NormalizedEmail`      | `character varying(256)`   | Oui           | —              | Adresse électronique normalisée.                            |
| `NormalizedUserName`   | `character varying(256)`   | Oui           | —              | Nom utilisateur normalisé.                                  |
| `PasswordHash`         | `text`                     | Oui           | —              | Empreinte du mot de passe, jamais le mot de passe en clair. |
| `PhoneNumber`          | `text`                     | Oui           | —              | Numéro de téléphone Identity.                               |
| `PhoneNumberConfirmed` | `boolean`                  | Non           | —              | Confirmation du numéro de téléphone.                        |
| `SecurityStamp`        | `text`                     | Oui           | —              | Marqueur de sécurité du compte.                             |
| `TwoFactorEnabled`     | `boolean`                  | Non           | —              | Indicateur Identity de double authentification.             |
| `UserName`             | `character varying(256)`   | Oui           | —              | Nom utilisateur Identity.                                   |

**Clé primaire :** `Id`. Nom conventionnel : `PK_AspNetUsers`.

**Index :**

- `EmailIndex` : `NormalizedEmail` — non unique.
- `UserNameIndex` : `NormalizedUserName` — unique.

### AspNetRoles

Rôles Identity.

| Colonne            | Type PostgreSQL          | NULL autorisé | Particularité  | Description                        |
| ------------------ | ------------------------ | ------------- | -------------- | ---------------------------------- |
| `Id`               | `text`                   | Non           | PK             | Identifiant de l’enregistrement.   |
| `ConcurrencyStamp` | `text`                   | Oui           | concurrence EF | Marqueur de concurrence optimiste. |
| `Name`             | `character varying(256)` | Oui           | —              | Nom ou libellé.                    |
| `NormalizedName`   | `character varying(256)` | Oui           | —              | Nom du rôle normalisé.             |

**Clé primaire :** `Id`. Nom conventionnel : `PK_AspNetRoles`.

**Index :**

- `RoleNameIndex` : `NormalizedName` — unique.

### AspNetUserRoles

Association entre comptes et rôles.

| Colonne  | Type PostgreSQL | NULL autorisé | Particularité | Description     |
| -------- | --------------- | ------------- | ------------- | --------------- |
| `UserId` | `text`          | Non           | PK, FK        | Compte associé. |
| `RoleId` | `text`          | Non           | PK, FK        | Rôle associé.   |

**Clé primaire :** `UserId`, `RoleId`. Nom conventionnel : `PK_AspNetUserRoles`.

**Relations :**

- `FK_AspNetUserRoles_AspNetRoles_RoleId` : `RoleId` → `AspNetRoles.Id` ; `Cascade`.
- `FK_AspNetUserRoles_AspNetUsers_UserId` : `UserId` → `AspNetUsers.Id` ; `Cascade`.

**Index :**

- `IX_AspNetUserRoles_RoleId` : `RoleId` — non unique.

### AspNetUserClaims

Claims associés aux comptes.

| Colonne      | Type PostgreSQL | NULL autorisé | Particularité        | Description                      |
| ------------ | --------------- | ------------- | -------------------- | -------------------------------- |
| `Id`         | `integer`       | Non           | PK, généré à l’ajout | Identifiant de l’enregistrement. |
| `ClaimType`  | `text`          | Oui           | —                    | Type de claim Identity.          |
| `ClaimValue` | `text`          | Oui           | —                    | Valeur du claim.                 |
| `UserId`     | `text`          | Non           | FK                   | Compte associé.                  |

**Clé primaire :** `Id`. Nom conventionnel : `PK_AspNetUserClaims`.

**Relations :**

- `FK_AspNetUserClaims_AspNetUsers_UserId` : `UserId` → `AspNetUsers.Id` ; `Cascade`.

**Index :**

- `IX_AspNetUserClaims_UserId` : `UserId` — non unique.

### AspNetRoleClaims

Claims associés aux rôles.

| Colonne      | Type PostgreSQL | NULL autorisé | Particularité        | Description                      |
| ------------ | --------------- | ------------- | -------------------- | -------------------------------- |
| `Id`         | `integer`       | Non           | PK, généré à l’ajout | Identifiant de l’enregistrement. |
| `ClaimType`  | `text`          | Oui           | —                    | Type de claim Identity.          |
| `ClaimValue` | `text`          | Oui           | —                    | Valeur du claim.                 |
| `RoleId`     | `text`          | Non           | FK                   | Rôle associé.                    |

**Clé primaire :** `Id`. Nom conventionnel : `PK_AspNetRoleClaims`.

**Relations :**

- `FK_AspNetRoleClaims_AspNetRoles_RoleId` : `RoleId` → `AspNetRoles.Id` ; `Cascade`.

**Index :**

- `IX_AspNetRoleClaims_RoleId` : `RoleId` — non unique.

### AspNetUserLogins

Associations avec les fournisseurs de connexion.

| Colonne               | Type PostgreSQL | NULL autorisé | Particularité | Description                           |
| --------------------- | --------------- | ------------- | ------------- | ------------------------------------- |
| `LoginProvider`       | `text`          | Non           | PK            | Fournisseur de connexion ou de jeton. |
| `ProviderKey`         | `text`          | Non           | PK            | Identifiant chez le fournisseur.      |
| `ProviderDisplayName` | `text`          | Oui           | —             | Libellé du fournisseur.               |
| `UserId`              | `text`          | Non           | FK            | Compte associé.                       |

**Clé primaire :** `LoginProvider`, `ProviderKey`. Nom conventionnel : `PK_AspNetUserLogins`.

**Relations :**

- `FK_AspNetUserLogins_AspNetUsers_UserId` : `UserId` → `AspNetUsers.Id` ; `Cascade`.

**Index :**

- `IX_AspNetUserLogins_UserId` : `UserId` — non unique.

### AspNetUserTokens

Jetons rattachés aux comptes.

| Colonne         | Type PostgreSQL | NULL autorisé | Particularité | Description                           |
| --------------- | --------------- | ------------- | ------------- | ------------------------------------- |
| `UserId`        | `text`          | Non           | PK, FK        | Compte associé.                       |
| `LoginProvider` | `text`          | Non           | PK            | Fournisseur de connexion ou de jeton. |
| `Name`          | `text`          | Non           | PK            | Nom ou libellé.                       |
| `Value`         | `text`          | Oui           | —             | Valeur du jeton Identity.             |

**Clé primaire :** `UserId`, `LoginProvider`, `Name`. Nom conventionnel : `PK_AspNetUserTokens`.

**Relations :**

- `FK_AspNetUserTokens_AspNetUsers_UserId` : `UserId` → `AspNetUsers.Id` ; `Cascade`.

---

## 3. Compétitions et participations

### Tournaments

Tournois, visibilité, calendrier et résultats.

| Colonne                 | Type PostgreSQL            | NULL autorisé | Particularité        | Description                                                            |
| ----------------------- | -------------------------- | ------------- | -------------------- | ---------------------------------------------------------------------- |
| `Id`                    | `integer`                  | Non           | PK, généré à l’ajout | Identifiant de l’enregistrement.                                       |
| `AdminId`               | `text`                     | Non           | FK                   | Compte propriétaire du tournoi ; le nom ne garantit pas le rôle Admin. |
| `CompletedAt`           | `timestamp with time zone` | Oui           | —                    | Date de clôture.                                                       |
| `Description`           | `character varying(1000)`  | Non           | —                    | Description du contenu.                                                |
| `IsCompleted`           | `boolean`                  | Non           | —                    | Indicateur de clôture.                                                 |
| `IsOfficial`            | `boolean`                  | Non           | défaut SQL `true`    | Indicateur officiel.                                                   |
| `IsQuickMode`           | `boolean`                  | Non           | défaut SQL `false`   | Mode rapide du tournoi.                                                |
| `IsSimulated`           | `boolean`                  | Non           | —                    | Indicateur de simulation.                                              |
| `IsVisible`             | `boolean`                  | Non           | défaut SQL `true`    | Visibilité de la compétition.                                          |
| `MatchDurationMinutes`  | `integer`                  | Oui           | —                    | Durée du match en minutes.                                             |
| `MaxPlayers`            | `integer`                  | Non           | —                    | Capacité maximale.                                                     |
| `MvpPlayerName`         | `character varying(100)`   | Oui           | —                    | Nom du meilleur joueur.                                                |
| `Name`                  | `character varying(100)`   | Non           | —                    | Nom ou libellé.                                                        |
| `QuickStartDate`        | `timestamp with time zone` | Oui           | —                    | Date de lancement rapide.                                              |
| `RoundsPlayed`          | `integer`                  | Oui           | —                    | Nombre de manches jouées.                                              |
| `SimulatedPlayersCount` | `integer`                  | Non           | —                    | Nombre de joueurs simulés.                                             |
| `StartDate`             | `timestamp with time zone` | Non           | —                    | Date de début.                                                         |
| `TeamOneName`           | `character varying(100)`   | Oui           | —                    | Nom de la première équipe.                                             |
| `TeamOneScore`          | `integer`                  | Oui           | —                    | Score de la première équipe.                                           |
| `TeamTwoName`           | `character varying(100)`   | Oui           | —                    | Nom de la seconde équipe.                                              |
| `TeamTwoScore`          | `integer`                  | Oui           | —                    | Score de la seconde équipe.                                            |

**Clé primaire :** `Id`. Nom conventionnel : `PK_Tournaments`.

**Relations :**

- `FK_Tournaments_AspNetUsers_AdminId` : `AdminId` → `AspNetUsers.Id` ; `Restrict`.

**Index :**

- `IX_Tournaments_AdminId` : `AdminId` — non unique.

**Contraintes CHECK :**

- `CK_Tournaments_CompletedResult` : `("IsCompleted" = FALSE AND "TeamOneName" IS NULL AND "TeamTwoName" IS NULL AND "TeamOneScore" IS NULL AND "TeamTwoScore" IS NULL AND "CompletedAt" IS NULL) OR ("IsCompleted" = TRUE AND "TeamOneName" IS NOT NULL AND length(btrim("TeamOneName")) > 0 AND "TeamTwoName" IS NOT NULL AND length(btrim("TeamTwoName")) > 0 AND "TeamOneScore" IS NOT NULL AND "TeamTwoScore" IS NOT NULL AND "CompletedAt" IS NOT NULL)`.
- `CK_Tournaments_MaxPlayers` : `"MaxPlayers" BETWEEN 2 AND 128`.
- `CK_Tournaments_QuickMode` : `("IsQuickMode" = FALSE AND "QuickStartDate" IS NULL) OR ("IsQuickMode" = TRUE AND "IsOfficial" = TRUE AND "IsSimulated" = TRUE AND "QuickStartDate" IS NOT NULL AND "StartDate" > "QuickStartDate")`.
- `CK_Tournaments_Scores` : `("TeamOneScore" IS NULL OR "TeamOneScore" >= 0) AND ("TeamTwoScore" IS NULL OR "TeamTwoScore" >= 0)`.
- `CK_Tournaments_SimulatedPlayers` : `"SimulatedPlayersCount" >= 0 AND "SimulatedPlayersCount" <= "MaxPlayers"`.
- `CK_Tournaments_SimulationOfficial` : `NOT "IsSimulated" OR "IsOfficial"`.

### TournamentRegistrations

Inscriptions des joueurs aux tournois.

| Colonne        | Type PostgreSQL            | NULL autorisé | Particularité        | Description                      |
| -------------- | -------------------------- | ------------- | -------------------- | -------------------------------- |
| `Id`           | `integer`                  | Non           | PK, généré à l’ajout | Identifiant de l’enregistrement. |
| `PlayerId`     | `text`                     | Non           | FK                   | Compte participant.              |
| `RegisteredAt` | `timestamp with time zone` | Non           | —                    | Date d’inscription.              |
| `TournamentId` | `integer`                  | Non           | FK                   | Tournoi associé.                 |

**Clé primaire :** `Id`. Nom conventionnel : `PK_TournamentRegistrations`.

**Relations :**

- `FK_TournamentRegistrations_AspNetUsers_PlayerId` : `PlayerId` → `AspNetUsers.Id` ; `Restrict`.
- `FK_TournamentRegistrations_Tournaments_TournamentId` : `TournamentId` → `Tournaments.Id` ; `Cascade`.

**Index :**

- `IX_TournamentRegistrations_TournamentId` : `TournamentId` — non unique.
- `IX_TournamentRegistrations_PlayerId_TournamentId` : `PlayerId`, `TournamentId` — unique.

### FriendlyMatches

Matchs amicaux et capacité.

| Colonne       | Type PostgreSQL            | NULL autorisé | Particularité        | Description                      |
| ------------- | -------------------------- | ------------- | -------------------- | -------------------------------- |
| `Id`          | `integer`                  | Non           | PK, généré à l’ajout | Identifiant de l’enregistrement. |
| `CreatorId`   | `text`                     | Non           | FK                   | Compte créateur.                 |
| `Description` | `character varying(1000)`  | Non           | —                    | Description du contenu.          |
| `GameName`    | `character varying(100)`   | Non           | —                    | Nom du jeu.                      |
| `MaxPlayers`  | `integer`                  | Non           | —                    | Capacité maximale.               |
| `Name`        | `character varying(100)`   | Non           | —                    | Nom ou libellé.                  |
| `StartDate`   | `timestamp with time zone` | Non           | —                    | Date de début.                   |

**Clé primaire :** `Id`. Nom conventionnel : `PK_FriendlyMatches`.

**Relations :**

- `FK_FriendlyMatches_AspNetUsers_CreatorId` : `CreatorId` → `AspNetUsers.Id` ; `Restrict`.

**Index :**

- `IX_FriendlyMatches_CreatorId` : `CreatorId` — non unique.

**Contraintes CHECK :**

- `CK_FriendlyMatches_MaxPlayers` : `"MaxPlayers" BETWEEN 2 AND 128`.

### FriendlyMatchRegistrations

Participation aux matchs amicaux.

| Colonne           | Type PostgreSQL            | NULL autorisé | Particularité        | Description                      |
| ----------------- | -------------------------- | ------------- | -------------------- | -------------------------------- |
| `Id`              | `integer`                  | Non           | PK, généré à l’ajout | Identifiant de l’enregistrement. |
| `FriendlyMatchId` | `integer`                  | Non           | FK                   | Match amical associé.            |
| `JoinedAt`        | `timestamp with time zone` | Non           | —                    | Date de participation.           |
| `PlayerId`        | `text`                     | Non           | FK                   | Compte participant.              |

**Clé primaire :** `Id`. Nom conventionnel : `PK_FriendlyMatchRegistrations`.

**Relations :**

- `FK_FriendlyMatchRegistrations_FriendlyMatches_FriendlyMatchId` : `FriendlyMatchId` → `FriendlyMatches.Id` ; `Cascade`.
- `FK_FriendlyMatchRegistrations_AspNetUsers_PlayerId` : `PlayerId` → `AspNetUsers.Id` ; `Restrict`.

**Index :**

- `IX_FriendlyMatchRegistrations_PlayerId` : `PlayerId` — non unique.
- `IX_FriendlyMatchRegistrations_FriendlyMatchId_PlayerId` : `FriendlyMatchId`, `PlayerId` — unique.

### CommunityEvents

Événements communautaires, simulation et dons.

| Colonne                 | Type PostgreSQL            | NULL autorisé | Particularité        | Description                      |
| ----------------------- | -------------------------- | ------------- | -------------------- | -------------------------------- |
| `Id`                    | `integer`                  | Non           | PK, généré à l’ajout | Identifiant de l’enregistrement. |
| `Category`              | `character varying(20)`    | Non           | —                    | Catégorie de l’événement.        |
| `CharityCause`          | `character varying(200)`   | Oui           | —                    | Cause caritative éventuelle.     |
| `CompletedAt`           | `timestamp with time zone` | Oui           | —                    | Date de clôture.                 |
| `CreatorId`             | `text`                     | Non           | FK                   | Compte créateur.                 |
| `Description`           | `character varying(1000)`  | Non           | —                    | Description du contenu.          |
| `DonationGoal`          | `numeric`                  | Non           | —                    | Objectif de dons.                |
| `EndDate`               | `timestamp with time zone` | Non           | —                    | Date de fin.                     |
| `IsCompleted`           | `boolean`                  | Non           | —                    | Indicateur de clôture.           |
| `IsOfficial`            | `boolean`                  | Non           | —                    | Indicateur officiel.             |
| `IsQuick`               | `boolean`                  | Non           | —                    | Mode rapide de l’événement.      |
| `IsSimulated`           | `boolean`                  | Non           | —                    | Indicateur de simulation.        |
| `IsVisible`             | `boolean`                  | Non           | défaut SQL `true`    | Visibilité de la compétition.    |
| `Name`                  | `character varying(120)`   | Non           | —                    | Nom ou libellé.                  |
| `SimulatedDonations`    | `numeric`                  | Non           | —                    | Montant des dons simulés.        |
| `SimulatedGamesCount`   | `integer`                  | Non           | —                    | Nombre de parties simulées.      |
| `SimulatedPlayersCount` | `integer`                  | Non           | —                    | Nombre de joueurs simulés.       |
| `StartDate`             | `timestamp with time zone` | Non           | —                    | Date de début.                   |

**Clé primaire :** `Id`. Nom conventionnel : `PK_CommunityEvents`.

**Relations :**

- `FK_CommunityEvents_AspNetUsers_CreatorId` : `CreatorId` → `AspNetUsers.Id` ; `Restrict`.

**Index :**

- `IX_CommunityEvents_CreatorId` : `CreatorId` — non unique.

**Contraintes CHECK :**

- `CK_CommunityEvents_Category` : `"Category" IN ('Classic', 'Charity')`.
- `CK_CommunityEvents_Completion` : `("IsCompleted" = TRUE AND "CompletedAt" IS NOT NULL) OR ("IsCompleted" = FALSE AND "CompletedAt" IS NULL)`.
- `CK_CommunityEvents_Counters` : `"SimulatedPlayersCount" >= 0 AND "SimulatedGamesCount" >= 0`.
- `CK_CommunityEvents_Dates` : `"EndDate" > "StartDate"`.
- `CK_CommunityEvents_Donations` : `"DonationGoal" >= 0 AND "SimulatedDonations" >= 0`.
- `CK_CommunityEvents_Simulation` : `NOT "IsSimulated" OR "IsOfficial"`.

### CommunityEventRegistrations

Inscriptions aux événements communautaires.

| Colonne            | Type PostgreSQL            | NULL autorisé | Particularité        | Description                      |
| ------------------ | -------------------------- | ------------- | -------------------- | -------------------------------- |
| `Id`               | `integer`                  | Non           | PK, généré à l’ajout | Identifiant de l’enregistrement. |
| `CommunityEventId` | `integer`                  | Non           | FK                   | Événement associé.               |
| `PlayerId`         | `text`                     | Non           | FK                   | Compte participant.              |
| `RegisteredAt`     | `timestamp with time zone` | Non           | —                    | Date d’inscription.              |

**Clé primaire :** `Id`. Nom conventionnel : `PK_CommunityEventRegistrations`.

**Relations :**

- `FK_CommunityEventRegistrations_CommunityEvents_CommunityEventId` : `CommunityEventId` → `CommunityEvents.Id` ; `Cascade`.
- `FK_CommunityEventRegistrations_AspNetUsers_PlayerId` : `PlayerId` → `AspNetUsers.Id` ; `Restrict`.

**Index :**

- `IX_CommunityEventRegistrations_PlayerId` : `PlayerId` — non unique.
- `IX_CommunityEventRegistrations_CommunityEventId_PlayerId` : `CommunityEventId`, `PlayerId` — unique.

### CommunityEventActivities

Journal d’activité des événements.

| Colonne            | Type PostgreSQL            | NULL autorisé | Particularité        | Description                       |
| ------------------ | -------------------------- | ------------- | -------------------- | --------------------------------- |
| `Id`               | `bigint`                   | Non           | PK, généré à l’ajout | Identifiant de l’enregistrement.  |
| `ActivityType`     | `character varying(32)`    | Non           | —                    | Type d’activité.                  |
| `Amount`           | `numeric`                  | Non           | —                    | Montant associé à l’activité.     |
| `CommunityEventId` | `integer`                  | Non           | FK                   | Événement associé.                |
| `Description`      | `character varying(400)`   | Non           | —                    | Description du contenu.           |
| `OccurredAt`       | `timestamp with time zone` | Non           | —                    | Date de survenue de l’activité.   |
| `SequenceNumber`   | `bigint`                   | Non           | —                    | Numéro de séquence de l’activité. |

**Clé primaire :** `Id`. Nom conventionnel : `PK_CommunityEventActivities`.

**Relations :**

- `FK_CommunityEventActivities_CommunityEvents_CommunityEventId` : `CommunityEventId` → `CommunityEvents.Id` ; `Cascade`.

**Index :**

- `IX_CommunityEventActivities_CommunityEventId_OccurredAt` : `CommunityEventId`, `OccurredAt` — non unique.
- `IX_CommunityEventActivities_CommunityEventId_SequenceNumber` : `CommunityEventId`, `SequenceNumber` — unique.

---

## 4. Stockage documentaire LiteDB

Collection `project_notes`, modèle `ProjectNote`, fichier local configurable par `ProjectNotes:DatabasePath` (défaut : `App_Data/nosql/project_notes.db`).

| Propriété C#   | Type CLR   | Règle applicative                            |
| -------------- | ---------- | -------------------------------------------- |
| `Id`           | `Guid`     | Identifiant généré par `Guid.NewGuid()`.     |
| `Title`        | `string`   | Obligatoire, trim, 100 caractères maximum.   |
| `Content`      | `string`   | Obligatoire, trim, 5 000 caractères maximum. |
| `CreatedAtUtc` | `DateTime` | Date UTC de création.                        |

Le chemin configuré doit être absolu ; en environnement `Testing`, il est obligatoire et doit se trouver dans le répertoire temporaire. Les notes sont triées par date de création décroissante puis par identifiant. Lecture, création et suppression via `ProjectNotesService`. Les notes ne possèdent pas de clé étrangère PostgreSQL. Leur accès est réservé aux administrateurs au niveau des interfaces concernées. Les types ci-dessus sont les types C#, pas une introspection BSON.

---

## 5. Sources et limites

- `Esportify-Sources.xml` : `backend/Migrations/AppDbContextModelSnapshot.cs`, `backend/Models/ProjectNote.cs`, `backend/Services/ProjectNotesServices.cs`.
- `docs.zip` : `docs/06_PostgreSQL/backend/Migrations/AppDbContextModelSnapshot.cs.reference.sql`.

Les noms et types des colonnes de la référence native ont été comparés au snapshot fourni. Les index et les relations sont également relevés dans le snapshot ; les noms conventionnels sont indiqués comme tels. Le snapshot reste la source de référence. Aucune donnée personnelle, valeur de jeton ou secret de connexion n’est reproduit.

La conformité de la base effectivement déployée, les migrations appliquées et la persistance des volumes nécessitent des preuves séparées. Le MCD et le MLD seront construits à partir de ce modèle.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
