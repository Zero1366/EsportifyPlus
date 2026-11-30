# Esportify+ — Sauvegarde et restauration

**Document technique — sources :** `Esportify-Sources.xml`, documentation native `docs.zip` et procédures de maintenance existantes.\
**Mise à jour :** 25 novembre 2026.\
**Périmètre :** PostgreSQL, LiteDB, clés ASP.NET Core DataProtection et persistance Docker.\
**Statut :** revue statique et procédures proposées ; sauvegardes et restaurations non exécutées lors de cette revue.

---

## Sommaire

- [1. Présentation](#1-présentation)
- [2. Inventaire des données](#2-inventaire-des-données)
- [3. Sauvegarde PostgreSQL](#3-sauvegarde-postgresql)
- [4. Restauration PostgreSQL](#4-restauration-postgresql)
- [5. Sauvegarde LiteDB](#5-sauvegarde-litedb)
- [6. Restauration LiteDB](#6-restauration-litedb)
- [7. Protection DataProtection](#7-protection-dataprotection)
- [8. Persistance Docker](#8-persistance-docker)
- [9. Politique de sauvegarde](#9-politique-de-sauvegarde)
- [10. Vérification après restauration](#10-vérification-après-restauration)
- [11. Sources et limites](#11-sources-et-limites)

---

## 1. Présentation

La sauvegarde permet de récupérer les données après une panne, une suppression accidentelle, une migration défectueuse ou une perte du stockage. La restauration doit être contrôlée sur une cible isolée avant toute remise en service. La persistance Docker, le dépôt Git et les migrations EF Core ne remplacent pas une sauvegarde des données.

Les commandes suivantes sont destinées à PowerShell 7 sur Windows, avec les clients PostgreSQL et Docker disponibles. Les chemins, comptes et ports sont des exemples à adapter ; aucun mot de passe n'est fourni. Exécuter les blocs dans un terminal dédié, dans leur ordre, et interrompre la procédure en cas d'erreur.

---

## 2. Inventaire des données

| Élément        | Emplacement ou configuration                                                                | Contenu                                                                 |
| -------------- | ------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------- |
| PostgreSQL     | `esportify` ; test : `esportify_test`                                                       | Comptes, rôles, tournois, matchs, événements, inscriptions et résultats |
| LiteDB         | `App_Data/nosql/project_notes.db` sous la racine de contenu, sauf configuration explicite   | Collection `project_notes`                                              |
| DataProtection | `DataProtection:KeysPath` ; Docker : `/app/data/keys`                                       | Clés utilisées notamment par les mécanismes de protection ASP.NET Core  |
| Configuration  | Paramètres de déploiement, connexion PostgreSQL, SMTP, certificat HTTPS et secrets associés | Informations nécessaires à la reprise                                   |

Le service `ProjectNotesService` accepte un chemin absolu via `ProjectNotes:DatabasePath`. En environnement `Testing`, il exige un chemin absolu situé sous le répertoire temporaire. Le chemin des clés DataProtection doit également être absolu lorsqu'il est configuré ; sans chemin explicite, le comportement par défaut du framework est conservé. La configuration explicite de persistance des clés est ignorée dans l'environnement `Testing`.

Les noms des volumes `esportify-notes` et `esportify-dataprotection` proviennent de la documentation de déploiement existante, non du Dockerfile lui-même. Vérifier les montages réels avant intervention.

---

## 3. Sauvegarde PostgreSQL

### 3.1 Préparation

Utiliser un client `pg_dump` compatible avec la version du serveur (pas plus ancien que sa version majeure). Vérifier la destination, les droits de lecture de tous les objets nécessaires, l'espace libre et la confidentialité du dossier de sauvegarde. Pour une sauvegarde coordonnée des trois stockages, suspendre les écritures applicatives pendant toute la collecte, y compris celles des autres instances et tâches de fond. Un dump PostgreSQL seul fournit une vue cohérente de la base sans nécessiter systématiquement l'arrêt de l'application.

### 3.1.1 Contrôle automatique des empreintes des répertoires

Charger ces fonctions dans le terminal PowerShell dédié. Les manifestes JSON doivent être conservés dans un registre privé distinct des données, protégé contre la modification. Ils ne doivent pas être placés dans le répertoire qu'ils décrivent. Les chemins sont relatifs pour permettre la vérification après déplacement. Utiliser des dossiers ordinaires, sans liens symboliques ni jonctions.

```
function Get-BackupInventory([string]$Root) {
    $base = (Resolve-Path -LiteralPath $Root -ErrorAction Stop).Path
    $files = @(Get-ChildItem -LiteralPath $base -File -Recurse -Force -ErrorAction Stop)
    if ($files.Count -eq 0) { throw 'Répertoire vide' }
    foreach ($file in $files) {
        [pscustomobject]@{
            Path = [System.IO.Path]::GetRelativePath($base, $file.FullName).Replace('\','/')
            SHA256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256 -ErrorAction Stop).Hash
        }
    }
}
function Assert-BackupInventory([string]$Root, [string]$Manifest) {
    $expected = @(Get-Content -LiteralPath $Manifest -Raw -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop)
    $actual = @(Get-BackupInventory $Root)
    if ($expected.Count -eq 0 -or $expected.Count -ne $actual.Count -or
        (Compare-Object $expected $actual -Property Path,SHA256 -CaseSensitive)) {
        throw 'Inventaire ou empreintes non conformes'
    }
}
```

Après chaque collecte, produire un manifeste avec `@(Get-BackupInventory $backup) | ConvertTo-Json -Depth 4` et enregistrer le résultat dans un nouveau fichier du registre privé. Avant toute restauration de répertoire, demander le chemin du manifeste de confiance et appeler `Assert-BackupInventory` sur le dossier complet de collecte. Un manifeste ne remplace pas une sauvegarde restaurable.

### 3.2 Sauvegarde au format personnalisé

Exemple avec PostgreSQL accessible depuis Windows. Le dossier racine privé doit exister, avec des droits restreints, hors du dépôt Git. Le client demande le mot de passe.

```
$pgHost = '127.0.0.1'
$pgPort = 5432
$pgUser = 'esportify_owner'
$backupRoot = 'D:\Sauvegardes\EsportifyPlus'
if (-not (Test-Path -LiteralPath $backupRoot -PathType Container)) {
    throw 'Dossier privé de sauvegarde absent'
}
$backup = Join-Path $backupRoot ([guid]::NewGuid().ToString())
New-Item -ItemType Directory -Path $backup -ErrorAction Stop | Out-Null
$dump = Join-Path $backup 'esportify.dump'

psql -X -h $pgHost -p $pgPort -U $pgUser -W -d esportify -v ON_ERROR_STOP=1 -c 'SELECT current_database(), current_user, version();'
if ($LASTEXITCODE -ne 0) { throw 'Connexion à vérifier' }
if ((Read-Host 'Serveur et base principale vérifiés ? Saisir OUI') -cne 'OUI') {
    throw 'Sauvegarde annulée'
}
pg_dump -h $pgHost -p $pgPort -U $pgUser -W -Fc -f $dump esportify
if ($LASTEXITCODE -ne 0) { throw 'Dump échoué : ne pas valider cette copie' }
if ((Get-Item -LiteralPath $dump -ErrorAction Stop).Length -eq 0) {
    throw 'Dump vide'
}
pg_restore --list $dump
if ($LASTEXITCODE -ne 0) { throw 'Archive illisible' }
Get-FileHash -LiteralPath $dump -Algorithm SHA256
```

Conserver le chemin et l'empreinte dans un registre privé. Le format personnalisé (`-Fc`) est un format d'archive destiné à `pg_restore`, et non un script SQL à ouvrir dans Query Tool. La lecture du catalogue et le calcul de l'empreinte ne démontrent pas la restaurabilité. Les rôles serveur et leurs paramètres globaux ne sont pas inclus dans un dump d'une seule base. Documenter leur recréation sécurisée, ainsi que les extensions et privilèges requis.

### 3.3 Alternative pgAdmin

Sélectionner la base `esportify` sur le serveur vérifié, ouvrir **Backup**, choisir le format Custom, préciser un chemin privé accessible à l'instance pgAdmin et lancer l'opération. Vérifier le journal et le statut de sortie. Conserver l'archive hors du dépôt. La procédure de restauration reste obligatoire pour qualifier la sauvegarde.

---

## 4. Restauration PostgreSQL

### 4.1 Restauration de contrôle

Utiliser une base neuve, sur un serveur de contrôle identifié, de préférence distinct de la production. Le compte d'administration doit pouvoir créer la base et restaurer ses objets. Adapter les variables et indiquer le dump précédemment vérifié. Ne jamais utiliser `--clean` sur la base active.

```
$pgHost = '127.0.0.1'
$pgPort = 5432
$pgAdmin = 'postgres'
$dump = Read-Host 'Chemin du dump validé'
if (-not (Test-Path -LiteralPath $dump -PathType Leaf)) { throw 'Dump absent' }
$expectedHash = Read-Host 'SHA-256 du dump issu du registre privé de confiance'
if ($expectedHash -notmatch '^[a-fA-F0-9]{64}$' -or
    (Get-FileHash -LiteralPath $dump -Algorithm SHA256).Hash -ne $expectedHash) {
    throw 'Empreinte du dump non conforme'
}
$restoreDb = 'esportify_restore_' + [guid]::NewGuid().ToString('N')
if ((Read-Host 'Serveur de contrôle et empreinte vérifiés ? Saisir OUI') -cne 'OUI') {
    throw 'Restauration annulée'
}
createdb -h $pgHost -p $pgPort -U $pgAdmin -W -T template0 $restoreDb
if ($LASTEXITCODE -ne 0) { throw 'Création de la cible échouée' }
pg_restore -h $pgHost -p $pgPort -U $pgAdmin -W --exit-on-error --single-transaction --no-owner --no-privileges -d $restoreDb $dump
if ($LASTEXITCODE -ne 0) { throw 'Restauration échouée : aucune bascule' }
psql -X -h $pgHost -p $pgPort -U $pgAdmin -W -d $restoreDb -v ON_ERROR_STOP=1 -c 'SELECT current_database(), current_user;'
if ($LASTEXITCODE -ne 0) { throw 'Contrôle de connexion échoué' }
Write-Host "Base isolée : $restoreDb"
```

La restauration de contrôle omet volontairement les propriétaires et ACL d'origine. Elle ne constitue donc pas une remise en production complète. Vérifier l'encodage, les paramètres régionaux, les extensions, les rôles, les propriétaires et les droits nécessaires avant une reprise réelle. La fabrique EF Core du projet n'accepte que les cibles `esportify` et `esportify_test` : ne pas lancer les migrations EF sur cette base au nom unique. Les contrôles SQL directs sont possibles.

### 4.2 Reprise réelle

Conserver la base active et les sauvegardes originales. Préparer un environnement isolé compatible, rétablir les rôles et droits applicatifs (dont `esportify_app`), puis vérifier les migrations, données et parcours. Arrêter les écritures avant la bascule et conserver une solution de retour arrière. Ne pas utiliser les identifiants de production dans une instance de test exposée ; neutraliser SMTP et les simulations ou isoler leurs effets. Toute perte d'écritures postérieures à la sauvegarde doit être évaluée avant la décision de reprise.

---

## 5. Sauvegarde LiteDB

La collection `project_notes` est gérée par `backend/Services/ProjectNotesServices.cs`. Le fichier de base doit être copié à froid, après arrêt de tous les processus qui l'utilisent. Copier le répertoire complet afin de préserver les éventuels fichiers associés ; ne pas se limiter à une copie à chaud du fichier `.db`.

Dans Docker, utiliser la sauvegarde coordonnée de la section 8. Hors Docker, identifier le chemin effectif, arrêter l'application, puis copier le répertoire vers un dossier privé neuf.

```
$notesPath = Read-Host 'Chemin absolu effectif du fichier LiteDB'
if (-not (Test-Path -LiteralPath $notesPath -PathType Leaf)) { throw 'Fichier LiteDB absent' }
if ((Read-Host 'Tous les processus utilisateurs sont arrêtés ? Saisir OUI') -cne 'OUI') {
    throw 'Copie annulée'
}
$notesBackup = Join-Path $backup 'LiteDB'
if (Test-Path -LiteralPath $notesBackup) { throw 'Destination déjà existante' }
Copy-Item -LiteralPath (Split-Path -Parent $notesPath) -Destination $notesBackup -Recurse -ErrorAction Stop
Get-ChildItem -LiteralPath $notesBackup -File -Recurse | Get-FileHash -Algorithm SHA256
```

Le chemin $backup correspond au dossier privé neuf préparé à la section 3. Redémarrer l'application uniquement après la fin de la collecte coordonnée, si elle était active avant l'intervention.

---

## 6. Restauration LiteDB

Restaurer d'abord le répertoire sauvegardé dans une nouvelle destination, sans écraser la base active. Hors Docker, configurer `ProjectNotes:DatabasePath` avec le chemin absolu du fichier restauré, attribuer les permissions nécessaires au compte applicatif, puis démarrer une instance isolée. En environnement `Testing`, la destination doit être située sous le répertoire temporaire. En Docker, utiliser les nouveaux volumes décrits en section 8.

Exemple hors Docker, après chargement des fonctions de la section 3.1.1, avec PowerShell 7 et une destination privée isolée :

```
$backup = (Resolve-Path -LiteralPath (Read-Host 'Dossier de collecte') -ErrorAction Stop).Path
Assert-BackupInventory $backup (Read-Host 'Manifeste de confiance')
$source = Join-Path $backup 'LiteDB'
$name = Read-Host 'Nom du fichier LiteDB sauvegardé (sans chemin)'
if ([IO.Path]::GetFileName($name) -ne $name -or $name -in @('.','..','')) { throw 'Nom invalide' }
if (-not (Test-Path -LiteralPath (Join-Path $source $name) -PathType Leaf)) { throw 'Base absente' }
$privateRoot = (Resolve-Path -LiteralPath (Read-Host 'Répertoire privé de restauration isolée') -ErrorAction Stop).Path
$target = Join-Path $privateRoot ('notes-restore-' + [guid]::NewGuid().ToString('N'))
Copy-Item -LiteralPath $source -Destination $target -Recurse -Force -ErrorAction Stop
if (Compare-Object @(Get-BackupInventory $source) @(Get-BackupInventory $target) -Property Path,SHA256 -CaseSensitive) { throw 'Copie non conforme' }
Write-Host (Join-Path $target $name)
```

Configurer le chemin affiché uniquement pour l'instance isolée et contrôler ses ACL avec `Get-Acl`. Ne démarrer qu'après vérification des droits de lecture et d'écriture du compte applicatif. Pour `Testing`, choisir une racine privée sous le répertoire temporaire.

Contrôler l'ouverture de la collection et la présence des notes attendues (identifiant, titre, contenu, date UTC). Tester la création et la suppression d'une note de contrôle uniquement sur la copie isolée. Ne pas afficher le contenu des notes dans les captures publiques. Conserver l'ancienne base jusqu'à validation de la reprise.

---

## 7. Protection DataProtection

`Program.cs` utilise `PersistKeysToFileSystem` lorsque `DataProtection:KeysPath` est configuré hors environnement `Testing`. Le Dockerfile définit `DataProtection__KeysPath=/app/data/keys`.

Sauvegarder le répertoire complet des clés avec les mêmes mesures de confidentialité que pour les secrets. La persistance explicite sur le système de fichiers ne garantit pas le chiffrement des clés au repos ; aucune protection explicite des clés par certificat n'est déclarée dans cette méthode du code inspecté. Vérifier les protections effectives de l'environnement. Ne jamais publier les fichiers XML des clés.

Pour restaurer, conserver les clés originales, les permissions du compte applicatif et les paramètres de protection compatibles (notamment le discriminateur d'application, le chemin de contenu et les éventuels certificats utilisés pour protéger les clés). Copier vers un emplacement isolé avant de démarrer l'application. Ne pas remplacer des clés plus récentes sans évaluer les conséquences.

### 7.1 Sauvegarde hors Docker

Arrêter tous les processus utilisant le jeu de clés pour une collecte coordonnée. Identifier le chemin effectif (sans supposer le chemin par défaut), puis copier dans la collecte privée préparée en section 3.

```
$keysPath = (Resolve-Path -LiteralPath (Read-Host 'Répertoire effectif des clés') -ErrorAction Stop).Path
if (-not (Get-ChildItem -LiteralPath $keysPath -Filter 'key-*.xml' -File -ErrorAction Stop)) { throw 'Clés absentes' }
if ((Read-Host 'Tous les écrivains arrêtés ? Saisir OUI') -cne 'OUI') { throw 'Copie annulée' }
$keysBackup = Join-Path $backup 'keys'
if (Test-Path -LiteralPath $keysBackup) { throw 'Destination existante' }
Copy-Item -LiteralPath $keysPath -Destination $keysBackup -Recurse -Force -ErrorAction Stop
if (Compare-Object @(Get-BackupInventory $keysPath) @(Get-BackupInventory $keysBackup) -Property Path,SHA256 -CaseSensitive) { throw 'Copie non conforme' }
```

Créer le manifeste final de la collecte selon la section 3.1.1 après toutes les copies.

### 7.2 Restauration hors Docker

```
$backup = (Resolve-Path -LiteralPath (Read-Host 'Dossier de collecte') -ErrorAction Stop).Path
Assert-BackupInventory $backup (Read-Host 'Manifeste de confiance')
$source = Join-Path $backup 'keys'
if (-not (Get-ChildItem -LiteralPath $source -Filter 'key-*.xml' -File -ErrorAction Stop)) { throw 'Clés absentes' }
$privateRoot = (Resolve-Path -LiteralPath (Read-Host 'Répertoire privé de restauration isolée') -ErrorAction Stop).Path
$target = Join-Path $privateRoot ('keys-restore-' + [guid]::NewGuid().ToString('N'))
Copy-Item -LiteralPath $source -Destination $target -Recurse -Force -ErrorAction Stop
if (Compare-Object @(Get-BackupInventory $source) @(Get-BackupInventory $target) -Property Path,SHA256 -CaseSensitive) { throw 'Copie non conforme' }
Get-Acl -LiteralPath $target
Write-Host $target
```

Vérifier les ACL du répertoire et des fichiers, limiter les droits au compte applicatif et aux administrateurs autorisés, puis configurer `DataProtection:KeysPath` pour l'instance isolée hors `Testing`. Ne pas afficher le contenu des clés. Si un certificat protège les clés, sa récupération sécurisée est également nécessaire.

La perte ou la restauration d'un ancien jeu de clés peut empêcher la lecture de cookies ou de jetons émis avec des clés absentes. La conservation des clés ne garantit pas à elle seule la validité de toutes les sessions : expiration, configuration Identity et état de la base interviennent également. Une connexion neuve ne prouve pas la capacité de relire un ancien cookie ; prévoir un test de continuité spécifique en environnement isolé.

---

## 8. Persistance Docker

### 8.1 Identification des montages

Le Dockerfile crée `/app/App_Data/nosql` et `/app/data/keys`, avec un compte non-root pour l'application. Les montages suivants correspondent au déploiement documenté ; confirmer leur présence réelle.

```
docker inspect --format '{{json .Mounts}}' esportify-plus
if ($LASTEXITCODE -ne 0) { throw 'Inspection du conteneur échouée' }
docker volume inspect esportify-notes esportify-dataprotection
if ($LASTEXITCODE -ne 0) { throw 'Volumes à vérifier' }
```

| Volume documenté           | Destination dans le conteneur |
| -------------------------- | ----------------------------- |
| `esportify-notes`          | `/app/App_Data`               |
| `esportify-dataprotection` | `/app/data/keys`              |

Si un chemin configuré diffère de ces destinations, adapter la procédure à la configuration réelle. Ne pas utiliser `docker volume prune` pour résoudre un incident de stockage. La suppression d'un conteneur n'est pas équivalente à la suppression d'un volume nommé.

### 8.2 Sauvegarde à froid des volumes

Exécuter le bloc suivant après vérification des montages et arrêt de tous les autres écrivains. Pour une sauvegarde coordonnée, arrêter le conteneur avant le dump PostgreSQL de la section 3, puis effectuer les copies ci-dessous avant le redémarrage. Ce bloc suppose que le conteneur est déjà arrêté et que $backup est le dossier privé de la collecte.

```
$state = docker inspect --format '{{.State.Running}}' esportify-plus
if ($LASTEXITCODE -ne 0 -or $state -ne 'false') { throw 'Conteneur non arrêté ou inaccessible' }
foreach ($name in @('App_Data','keys')) {
    if (Test-Path -LiteralPath (Join-Path $backup $name)) { throw 'Destination déjà existante' }
}
docker cp esportify-plus:/app/App_Data (Join-Path $backup 'App_Data')
if ($LASTEXITCODE -ne 0) { throw 'Copie LiteDB échouée' }
docker cp esportify-plus:/app/data/keys (Join-Path $backup 'keys')
if ($LASTEXITCODE -ne 0) { throw 'Copie des clés échouée' }
if (-not (Test-Path -LiteralPath (Join-Path $backup 'App_Data/nosql/project_notes.db') -PathType Leaf)) {
    throw 'Fichier LiteDB absent de la copie'
}
if (-not (Get-ChildItem -LiteralPath (Join-Path $backup 'keys') -Filter 'key-*.xml' -File -ErrorAction Stop)) {
    throw 'Clés absentes de la copie'
}
Get-ChildItem -LiteralPath $backup -File -Recurse | Get-FileHash -Algorithm SHA256
```

Pour arrêter puis remettre en service le conteneur, utiliser respectivement `docker stop esportify-plus` et `docker start esportify-plus`, en contrôlant $LASTEXITCODE après chaque commande. En cas d'échec de copie, identifier la collecte comme incomplète et organiser la reprise du service initial sans restaurer une copie partielle. Ne redémarrer que si le conteneur était initialement actif. Vérifier ensuite les journaux et l'accès HTTPS.

### 8.3 Restauration dans des volumes neufs

Adapter le chemin de sauvegarde et confirmer l'image locale. Les noms uniques évitent d'écraser les volumes actifs. Le conteneur auxiliaire ne lance pas l'application et n'a pas besoin de réseau. L'exécution temporaire en root est réservée à la remise en place des fichiers et permissions ; l'application reste non-root.

```
$backup = (Resolve-Path -LiteralPath (Read-Host 'Dossier de sauvegarde validé') -ErrorAction Stop).Path
Assert-BackupInventory $backup (Read-Host 'Manifeste de confiance')
if (-not (Test-Path -LiteralPath (Join-Path $backup 'App_Data/nosql/project_notes.db') -PathType Leaf)) { throw 'LiteDB absent' }
if (-not (Get-ChildItem -LiteralPath (Join-Path $backup 'keys') -Filter 'key-*.xml' -File -ErrorAction Stop)) { throw 'Clés absentes' }
$suffix = [guid]::NewGuid().ToString('N')
$notesRestore = "esportify-notes-restore-$suffix"
$keysRestore = "esportify-keys-restore-$suffix"
foreach ($volume in @($notesRestore,$keysRestore)) {
    docker volume create $volume
    if ($LASTEXITCODE -ne 0) { throw 'Création de volume échouée' }
}
docker run --rm --network none --user 0 --entrypoint /bin/sh `
    --mount "type=bind,source=$backup,target=/backup,readonly" `
    --mount "type=volume,source=$notesRestore,target=/restore-notes" `
    --mount "type=volume,source=$keysRestore,target=/restore-keys" `
    esportify-plus:latest -ec 'cp -a /backup/App_Data/. /restore-notes/; cp -a /backup/keys/. /restore-keys/; chown -R app:app /restore-notes /restore-keys; chmod 700 /restore-notes/nosql /restore-keys; find /restore-notes/nosql /restore-keys -type f -exec chmod 600 {} +; test -s /restore-notes/nosql/project_notes.db'
if ($LASTEXITCODE -ne 0) { throw 'Restauration des volumes échouée' }
docker run --rm --network none --user app --entrypoint /bin/sh `
    --mount "type=volume,source=$notesRestore,target=/app/App_Data" `
    --mount "type=volume,source=$keysRestore,target=/app/data/keys" `
    esportify-plus:latest -ec 'test -r /app/App_Data/nosql/project_notes.db; test -w /app/App_Data/nosql/project_notes.db; test -w /app/App_Data/nosql; test -w /app/data/keys; for k in /app/data/keys/key-*.xml; do test -s "$k"; test -r "$k"; done'
if ($LASTEXITCODE -ne 0) { throw 'Contrôle des fichiers ou permissions échoué' }
Write-Host "Volumes de contrôle : $notesRestore ; $keysRestore"
```

Ces contrôles ne prouvent ni l'intégrité logique LiteDB ni la capacité à déchiffrer un ancien cookie. Vérifier les empreintes des fichiers restaurés avec le registre de sauvegarde, puis tester une instance isolée avec la configuration de déploiement compatible. Pour une reprise réelle, conserver les anciens volumes et recréer le conteneur conformément à la documentation Docker, avec les nouveaux montages validés. Le certificat HTTPS et les secrets nécessaires au redéploiement doivent être récupérés séparément depuis leur stockage sécurisé.

---

## 9. Politique de sauvegarde

La politique suivante est une proposition de maintenance, et non une automatisation existante attestée par les sources.

| Mesure                           | Proposition                                                                                           |
| -------------------------------- | ----------------------------------------------------------------------------------------------------- |
| Fréquence                        | Quotidienne si des données sont modifiées ; systématique avant une migration ou intervention à risque |
| Conservation                     | 7 copies quotidiennes et 4 hebdomadaires, à adapter aux obligations et à l'espace disponible          |
| Stockage                         | Trois copies des données, sur deux types de support, dont une copie hors site protégée                |
| Confidentialité                  | Chiffrement des sauvegardes, accès limités, secrets séparés du dépôt Git                              |
| Contrôle                         | Empreinte SHA-256, journal de sortie et test périodique de restauration isolée                        |
| Objectif de perte maximale (RPO) | 24 heures à titre indicatif avec une sauvegarde quotidienne réussie                                   |
| Objectif de reprise (RTO)        | À définir et mesurer lors d'un exercice réel                                                          |

La règle de conservation ne doit pas entraîner la suppression de la dernière copie restaurable. Une empreinte conservée dans un registre protégé permet de détecter une altération, mais ne remplace pas le chiffrement, la protection des accès ou la restauration. Enregistrer l'heure UTC, la version applicative, la version PostgreSQL, la cible, les fichiers, leur taille, leur empreinte et le résultat des opérations. Prévoir un contrôle après chaque changement de schéma ou de configuration de stockage.

---

## 10. Vérification après restauration

### 10.1 Contrôles SQL sur la base isolée

```
SELECT current_database(), current_user;
SELECT version();
SELECT "MigrationId", "ProductVersion"
FROM public."__EFMigrationsHistory"
ORDER BY "MigrationId";

SELECT table_name
FROM information_schema.tables
WHERE table_schema = 'public' AND table_type = 'BASE TABLE'
ORDER BY table_name;

SELECT 'AspNetUsers' AS table_name, COUNT(*) AS row_count FROM public."AspNetUsers"
UNION ALL SELECT 'AspNetRoles', COUNT(*) FROM public."AspNetRoles"
UNION ALL SELECT 'AspNetUserRoles', COUNT(*) FROM public."AspNetUserRoles"
UNION ALL SELECT 'AspNetUserClaims', COUNT(*) FROM public."AspNetUserClaims"
UNION ALL SELECT 'AspNetRoleClaims', COUNT(*) FROM public."AspNetRoleClaims"
UNION ALL SELECT 'AspNetUserLogins', COUNT(*) FROM public."AspNetUserLogins"
UNION ALL SELECT 'AspNetUserTokens', COUNT(*) FROM public."AspNetUserTokens"
UNION ALL SELECT 'Tournaments', COUNT(*) FROM public."Tournaments"
UNION ALL SELECT 'TournamentRegistrations', COUNT(*) FROM public."TournamentRegistrations"
UNION ALL SELECT 'FriendlyMatches', COUNT(*) FROM public."FriendlyMatches"
UNION ALL SELECT 'FriendlyMatchRegistrations', COUNT(*) FROM public."FriendlyMatchRegistrations"
UNION ALL SELECT 'CommunityEvents', COUNT(*) FROM public."CommunityEvents"
UNION ALL SELECT 'CommunityEventRegistrations', COUNT(*) FROM public."CommunityEventRegistrations"
UNION ALL SELECT 'CommunityEventActivities', COUNT(*) FROM public."CommunityEventActivities";
```

Comparer les identifiants de migration au registre de sauvegarde et à `PostgreSQL_Migrations.md` (15 migrations dans les sources du 25 novembre). Une sauvegarde plus ancienne peut légitimement en contenir moins. Comparer les comptes de lignes aux mesures prises au moment de la sauvegarde (exécuter les mêmes requêtes en section 10.1 sur la source pendant la suspension des écritures pour une comparaison exacte), vérifier les 14 tables métier et Identity, les contraintes et les index selon le document de migrations. L'égalité des comptes ne suffit pas à garantir l'identité des données.

### 10.2 Contrôles applicatifs

| Contrôle               | Résultat attendu                                                                                |
| ---------------------- | ----------------------------------------------------------------------------------------------- |
| Démarrage et HTTPS     | Application accessible sans erreur bloquante ni contournement TLS                               |
| Authentification       | Connexion de comptes de contrôle et respect des rôles Admin / Player                            |
| Compétitions           | Consultation des tournois, matchs et événements restaurés                                       |
| Inscriptions           | Données et relations cohérentes ; test d'écriture sur copie isolée uniquement                   |
| LiteDB                 | Notes attendues lisibles et création/suppression de contrôle possibles                          |
| DataProtection         | Clés présentes, accessibles et test de lecture d'un ancien cookie de contrôle lorsque pertinent |
| Permissions PostgreSQL | Rôle applicatif opérationnel avec les seuls droits nécessaires                                  |

Pour le conteneur actif après remise en service, vérifier `docker ps`, les journaux avec `docker logs --tail 60 esportify-plus` et l'accès HTTPS sur l'adresse réelle. Ne pas diffuser des journaux contenant des secrets ou des données personnelles.

### 10.3 Registre des preuves à constituer

| Preuve                                        | Statut dans cette revue         |
| --------------------------------------------- | ------------------------------- |
| Dump PostgreSQL créé et empreinte enregistrée | Non exécuté                     |
| Restauration PostgreSQL isolée                | Non exécutée                    |
| Historique et intégrité du schéma restauré    | Non contrôlés en direct         |
| Inspection des montages Docker                | À relever sur l'instance réelle |
| Copie et restauration des notes LiteDB        | Non exécutées                   |
| Copie et restauration des clés DataProtection | Non exécutées                   |
| Parcours applicatifs après restauration       | Non exécutés                    |

Les captures doivent montrer la réussite des commandes et les contrôles attendus, sans mots de passe, contenu des clés, données personnelles ni notes privées. Les preuves de persistance ou de démarrage antérieures ne constituent pas une preuve de restauration complète.

---

## 11. Sources et limites

- `Esportify-Sources.xml` : `backend/Services/ProjectNotesServices.cs`, `backend/Models/ProjectNote.cs`, `backend/Program.cs`, `backend/Dockerfile`, `backend/Data/AppDbContextDesignTimeFactory.cs`, `backend/Migrations/`.
- `docs.zip` : références natives sous `docs/06_PostgreSQL/` et `docs/07_Docker/`.
- Documentation existante : `PostgreSQL_Migrations.md`, `Dictionnaire_Donnees.md`, `09_Docker_Deploiement_Complet.md`, `10_Maintenance_Commandes_EsportifyPlus.md`.

**Vérification effectuée :** lecture des chemins de stockage, de la configuration DataProtection, du Dockerfile et des procédures existantes. Les noms de volumes sont issus de la documentation de déploiement ; leur présence effective reste à vérifier sur l'instance.

**Limites :** aucune commande PostgreSQL ou Docker exécutée contre l'environnement réel, aucun test de restauration, aucune mesure RPO/RTO, aucune validation des permissions effectives ni de la protection des sauvegardes au repos. La procédure proposée doit être éprouvée sur une cible isolée avant d'être considérée comme opérationnelle. Aucune modification du code, du schéma ou des données n'a été réalisée.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
