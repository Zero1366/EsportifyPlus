# Esportify+ — Commandes techniques

Référence technique — 25 novembre 2026. Sources : export C# et SCSS `Esportify-Sources.xml` et compte rendu de maintenance du 24 novembre. PowerShell 7.2+ recommandé pour la saisie masquée. Les exemples utilisant PostgreSQL supposent un client compatible avec la version du serveur et un accès autorisé. Les chemins et ports d’exemple sont à adapter. Commandes PowerShell depuis la racine du dépôt, sauf indication contraire. Les commandes de maintenance proposées ne constituent pas toutes des opérations déjà testées. Voir `Deploiement_Docker.md` pour le premier déploiement et les paramètres privés.

## Sommaire

- [1. Compilation .NET](#1-compilation-net)
- [2. Tests automatisés](#2-tests-automatisés)
- [3. Entity Framework Core](#3-entity-framework-core)
- [4. PostgreSQL — diagnostic en lecture seule](#4-postgresql--diagnostic-en-lecture-seule)
- [5. Sauvegarde PostgreSQL](#5-sauvegarde-postgresql)
- [6. LiteDB et Data Protection](#6-litedb-et-data-protection)
- [7. Maintenance Docker](#7-maintenance-docker)
- [8. Git et GitHub](#8-git-et-github)
- [9. SCSS et Bootstrap](#9-scss-et-bootstrap)
- [10. Diagnostic](#10-diagnostic)
- [11. Dépendances et sécurité](#11-dépendances-et-sécurité)
- [12. Ordre recommandé avant une modification](#12-ordre-recommandé-avant-une-modification)
- [13. Traçabilité et critères de clôture](#13-traçabilité-et-critères-de-clôture)

---

## 1. Compilation .NET

```
dotnet --info
if ($LASTEXITCODE -ne 0) { throw "SDK .NET inaccessible" }
dotnet restore .\Esportify.Api.Tests\Esportify.Api.Tests.csproj
if ($LASTEXITCODE -ne 0) { throw 'Restauration NuGet échouée' }
dotnet build .\Esportify.Api.Tests\Esportify.Api.Tests.csproj -c Release --no-restore --no-incremental
if ($LASTEXITCODE -ne 0) { throw 'Compilation échouée' }
```

Le projet de tests référence le projet applicatif : sa compilation construit les deux projets. Les chemins des deux fichiers `.csproj` sont confirmés dans l’export.

Pour le développement local, après configuration de la connexion et du certificat :

```
dotnet run --project .\backend\Esportify.Api.csproj
```

## 2. Tests automatisés

```
dotnet test .\Esportify.Api.Tests\Esportify.Api.Tests.csproj -c Release --no-build
if ($LASTEXITCODE -ne 0) { throw "Tests en échec" }
```

Compiler avant cette commande. Vérifier la configuration de test et la cible `esportify_test`, jamais la base principale. Le garde P04 autorise un test d'écriture explicite uniquement après vérification de la base de test :

```
$env:ESPORTIFY_P04_WRITE_TEST = 'YES_TEST_DB_ONLY'
try {
    dotnet test .\Esportify.Api.Tests\Esportify.Api.Tests.csproj -c Release --no-build
    if ($LASTEXITCODE -ne 0) { throw "Tests en échec" }
} finally {
    Remove-Item Env:ESPORTIFY_P04_WRITE_TEST -ErrorAction SilentlyContinue
}
```

Campagne Release communiquée du 24 novembre : 275 tests réussis sur 275. Ce résultat précède les dernières modifications documentaires du code ; aucun nouveau résultat n’est revendiqué ici. Ne pas confondre cette campagne avec une validation exhaustive de tous les parcours manuels.

## 3. Entity Framework Core

```
dotnet ef --version
if ($LASTEXITCODE -ne 0) { throw "Outil EF Core indisponible" }
```

Les commandes de migration nécessitent les variables de conception ci-dessous. La fabrique `AppDbContextDesignTimeFactory` exige une connexion explicitant Host, Port, Database, Username ; le rôle doit être `esportify_owner`. La cible de test doit être locale.

Exemple de préparation pour la base de test (adapter le port au serveur réel, saisir la connexion sans la publier ; `-MaskInput` nécessite PowerShell 7.2 ou ultérieur) :

```
$env:ESPORTIFY_DESIGNTIME_TARGET = 'esportify_test'
$env:ESPORTIFY_DESIGNTIME_HOST = '127.0.0.1'
$env:ESPORTIFY_DESIGNTIME_PORT = '5432'
$env:ESPORTIFY_DESIGNTIME_CONNECTION = Read-Host 'Connexion PostgreSQL de test avec esportify_owner' -MaskInput
```

Commandes de maintenance à utiliser uniquement en cas d'évolution du modèle :

```
dotnet ef migrations list --project backend/Esportify.Api.csproj --startup-project backend/Esportify.Api.csproj
if ($LASTEXITCODE -ne 0) { throw "Liste des migrations échouée" }
dotnet ef migrations script --idempotent --project backend/Esportify.Api.csproj --startup-project backend/Esportify.Api.csproj --output migration-review.sql
if ($LASTEXITCODE -ne 0) { throw "Export SQL échoué" }
```

Relire le script, vérifier les migrations et sauvegarder avant tout `database update`. Pour la base principale `esportify`, la fabrique exige en plus `ESPORTIFY_MAIN_MIGRATION_CONFIRM=I_HAVE_VALIDATED_BACKUP`. Ne définir cette confirmation qu'après validation effective de la sauvegarde et de la cible. La procédure détaillée figure dans `Deploiement_Docker.md`. Ne pas créer de migration sans modification du modèle.

### Application contrôlée des migrations

Après configuration de la cible de test ci-dessus, exécuter les commandes suivantes. Ne pas poursuivre si une commande échoue. La base de test doit être dédiée et préparée selon `Deploiement_Docker.md`.

```
$efArgs = @('--project','backend/Esportify.Api.csproj','--startup-project','backend/Esportify.Api.csproj')
try {
    dotnet ef migrations list @efArgs
    if ($LASTEXITCODE -ne 0) { throw 'Liste des migrations échouée' }
    dotnet ef database update @efArgs
    if ($LASTEXITCODE -ne 0) { throw 'Migration échouée' }
    dotnet ef migrations list @efArgs
    if ($LASTEXITCODE -ne 0) { throw 'Vérification échouée' }
} finally {
    'ESPORTIFY_DESIGNTIME_CONNECTION','ESPORTIFY_DESIGNTIME_TARGET','ESPORTIFY_DESIGNTIME_HOST','ESPORTIFY_DESIGNTIME_PORT','ESPORTIFY_MAIN_MIGRATION_CONFIRM' | ForEach-Object { Remove-Item "Env:$_" -ErrorAction SilentlyContinue }
}
```

Configurer de nouveau les variables avant chaque intervention. Pour une migration principale, suivre `Deploiement_Docker.md` : sauvegarde validée, arrêt des écritures, connexion owner, cible `esportify`, confirmation explicite, revue du SQL puis application. Ne jamais réutiliser aveuglément une connexion de test. Vérifier l’historique EF et les droits du rôle applicatif après migration. Un retour au code précédent ne restaure pas automatiquement le schéma ; une migration inverse peut perdre des données.

## 4. PostgreSQL — diagnostic en lecture seule

Depuis pgAdmin, ouvrir Query Tool sur la base voulue :

```
SELECT current_database(), current_user;
SELECT version();
SELECT table_name FROM information_schema.tables
WHERE table_schema = 'public' ORDER BY table_name;
SELECT * FROM public."__EFMigrationsHistory" ORDER BY "MigrationId";
```

Le dernier SELECT suppose que les migrations ont déjà créé leur table d'historique. Scripts existants : `backend/database/database-sql/esportify_test_all_migrations.sql` (un autre script `verification-postgresql.pgsql` a été mentionné dans les documents antérieurs, mais sa présence dans cet export n’est pas confirmée). Le script de test historique contient 13 migrations alors que l’export actuel en comporte 15 ; ne pas le considérer comme exhaustif sans actualisation. Relire leurs opérations avant exécution ; ne jamais lancer un script de test sur la base principale.

## 5. Sauvegarde PostgreSQL

Exemple pour un serveur PostgreSQL accessible depuis l'hôte, avec les outils clients PostgreSQL installés. Adapter hôte, port, utilisateur et chemin. Utiliser un compte autorisé à lire l'ensemble des objets nécessaires. Le mot de passe est demandé par le client. Stocker hors du dépôt, dans un dossier privé existant :

```
pg_dump -h 127.0.0.1 -p 5432 -U esportify_owner -W -Fc -f "D:\Sauvegardes\esportify.dump" esportify
if ($LASTEXITCODE -ne 0) { throw "Sauvegarde échouée" }
pg_restore -l "D:\Sauvegardes\esportify.dump"
if ($LASTEXITCODE -ne 0) { throw "Lecture du dump échouée" }
```

Vérifier le code de sortie de chaque commande. La liste du dump n'est pas une preuve de restauration. Pour un test réel, créer une base isolée neuve avec un compte habilité, puis restaurer avec `pg_restore --exit-on-error --no-owner --no-privileges` en adaptant les paramètres de connexion et `-d` à cette base isolée. Contrôler les données et les droits ; les rôles serveur ne sont pas inclus dans un dump d'une seule base. Ne jamais écraser la base principale pour tester une sauvegarde. Si PostgreSQL est conteneurisé, adapter la procédure au conteneur et à son réseau (`Deploiement_Docker.md`).

### Restauration PostgreSQL isolée

Exemple sur le serveur local, avec un compte d’administration autorisé à créer une base (ici `postgres`, à adapter). Le nom horodaté évite d’écraser une base existante. Le dossier privé contenant le dump doit déjà exister. Ne pas utiliser `--clean` sur la base principale.

```
$pgHost = '127.0.0.1'
$pgPort = 5432
$pgAdmin = 'postgres'
$restoreDb = 'esportify_restore_' + (Get-Date -Format 'yyyyMMddHHmmss')
$dump = 'D:\Sauvegardes\esportify.dump'
if (-not (Test-Path -LiteralPath $dump -PathType Leaf)) { throw 'Dump absent' }
createdb -h $pgHost -p $pgPort -U $pgAdmin -W $restoreDb
if ($LASTEXITCODE -ne 0) { throw 'Création échouée' }
pg_restore -h $pgHost -p $pgPort -U $pgAdmin -W --exit-on-error --single-transaction --no-owner --no-privileges -d $restoreDb $dump
if ($LASTEXITCODE -ne 0) { throw 'Restauration échouée : ne pas basculer' }
psql -h $pgHost -p $pgPort -U $pgAdmin -W -d $restoreDb -c 'SELECT current_database(), current_user;'
if ($LASTEXITCODE -ne 0) { throw 'Contrôle échoué' }
```

Dans pgAdmin, contrôler les tables, les migrations, les données attendues et leur intégrité. Cette restauration de contrôle ne rétablit volontairement ni propriétaires ni ACL. Pour une reprise réelle, recréer/vérifier les rôles serveur, propriétaires, droits et configuration selon `Deploiement_Docker.md` avant toute bascule. La fabrique EF n’accepte que `esportify` et `esportify_test` : ne pas utiliser la base horodatée pour les commandes EF. Une restauration applicative complète exige un environnement isolé compatible. Conserver la base principale intacte jusqu’à validation et planifier la bascule ; ne pas lancer une restauration destructive sur la base active.

## 6. LiteDB et Data Protection

```
docker exec esportify-plus ls -lh /app/App_Data/nosql
docker exec esportify-plus ls -l /app/data/keys
docker volume inspect esportify-notes
docker volume inspect esportify-dataprotection
```

Fichier LiteDB : `/app/App_Data/nosql/project_notes.db`. Volume des notes : `esportify-notes`. Volume des clés : `esportify-dataprotection`. Pour une copie cohérente, arrêter l'application et tout autre processus écrivant dans ces volumes. Exemple de sauvegarde à froid dans un dossier privé (adapter le chemin ; prévoir une interruption du service) :

```
$backup = Join-Path 'D:\Sauvegardes' (Get-Date -Format 'yyyyMMdd-HHmmss')
New-Item -ItemType Directory -Path $backup -ErrorAction Stop | Out-Null
docker stop esportify-plus
if ($LASTEXITCODE -ne 0) { throw 'Arrêt impossible' }
try {
    docker cp esportify-plus:/app/App_Data (Join-Path $backup 'App_Data')
    if ($LASTEXITCODE -ne 0) { throw 'Copie LiteDB échouée' }
    docker cp esportify-plus:/app/data/keys (Join-Path $backup 'keys')
    if ($LASTEXITCODE -ne 0) { throw 'Copie des clés échouée' }
} finally {
    docker start esportify-plus
    if ($LASTEXITCODE -ne 0) { throw 'Redémarrage échoué : intervention requise' }
}
```

Protéger les copies, notamment les clés cryptographiques. Une restauration doit être testée dans des volumes isolés avec les permissions du compte `app` et la configuration Data Protection correspondante. Ne jamais supprimer les volumes actifs pour résoudre un problème de démarrage.

### Restauration des volumes sur une cible isolée

Les copies à froid doivent contenir `App_Data/nosql/project_notes.db` et le dossier `keys`. Ne pas copier de fichiers pendant une écriture. Utiliser PowerShell et adapter le chemin de sauvegarde. Les volumes créés ci-dessous sont nouveaux et ne remplacent pas les volumes actifs. L’image finale fournit le compte Linux `app` ; les commandes de restauration utilisent temporairement root uniquement pour copier et rétablir les permissions. Le conteneur auxiliaire ne démarre pas l’application.

```
$backup = (Resolve-Path 'D:\Sauvegardes\20261124-180000').Path
if (-not (Test-Path (Join-Path $backup 'App_Data/nosql/project_notes.db') -PathType Leaf)) { throw 'LiteDB absent' }
if (-not (Get-ChildItem (Join-Path $backup 'keys') -Filter 'key-*.xml' -File -ErrorAction Stop)) { throw 'Clés absentes' }
$suffix = Get-Date -Format 'yyyyMMddHHmmss'
$notesRestore = "esportify-notes-restore-$suffix"
$keysRestore = "esportify-keys-restore-$suffix"
foreach ($volume in @($notesRestore,$keysRestore)) {
    docker volume create $volume
    if ($LASTEXITCODE -ne 0) { throw 'Création volume échouée' }
}
docker run --rm --user 0 --entrypoint /bin/sh `
    --mount "type=bind,source=$backup,target=/backup,readonly" `
    --mount "type=volume,source=$notesRestore,target=/restore-notes" `
    --mount "type=volume,source=$keysRestore,target=/restore-keys" `
    esportify-plus:latest -ec 'cp -a /backup/App_Data/. /restore-notes/; cp -a /backup/keys/. /restore-keys/; chown -R app:app /restore-notes /restore-keys; chmod 700 /restore-keys; find /restore-keys -type f -exec chmod 600 {} +; test -s /restore-notes/nosql/project_notes.db'
if ($LASTEXITCODE -ne 0) { throw 'Restauration volumes échouée' }
docker run --rm --user app --entrypoint /bin/sh `
    --mount "type=volume,source=$notesRestore,target=/app/App_Data" `
    --mount "type=volume,source=$keysRestore,target=/app/data/keys" `
    esportify-plus:latest -ec 'test -r /app/App_Data/nosql/project_notes.db; test -w /app/App_Data/nosql; test -w /app/data/keys; ls -l /app/data/keys'
if ($LASTEXITCODE -ne 0) { throw 'Permissions à corriger' }
```

Ces contrôles ne démarrent pas le logiciel et ne prouvent pas le déchiffrement des sessions. Avant toute reprise réelle, valider les notes et les clés dans une instance isolée, conserver la configuration cryptographique et les éventuels certificats de protection des clés, puis arrêter l’application active et recréer son conteneur selon `Deploiement_Docker.md` en remplaçant uniquement les noms des volumes concernés. Garder les anciens volumes pour le retour arrière. Une ancienne copie des clés peut invalider des sessions plus récentes.

### Vérifier la remise en service après sauvegarde

```
docker ps --filter 'name=^/esportify-plus$'
docker logs --tail 60 esportify-plus
curl.exe --fail --silent --show-error --output NUL https://localhost:8443/
if ($LASTEXITCODE -ne 0) { throw 'Contrôle HTTPS échoué' }
```

Vérifier aussi la connexion et les notes depuis le navigateur. Si le certificat local n’est pas approuvé par curl, corriger la confiance ou vérifier dans le navigateur sans ignorer les alertes TLS.

## 7. Maintenance Docker

```
docker ps
docker ps -a
docker logs --tail 60 esportify-plus
docker stats --no-stream esportify-plus
docker inspect --format '{{.HostConfig.RestartPolicy.Name}}' esportify-plus
docker exec esportify-plus dpkg-query -W libgssapi-krb5-2
```

Redémarrage simple (interruption temporaire) : `docker restart esportify-plus`.

Reconstruction :

```
docker build --no-cache -t esportify-plus:latest -f backend/Dockerfile backend
if ($LASTEXITCODE -ne 0) { throw "Construction Docker échouée" }
```

La construction ne remplace pas le conteneur existant. Suivre la procédure de redéploiement `Deploiement_Docker.md` : sauvegarder, conserver la configuration et les montages, arrêter et renommer l'ancien conteneur, créer le nouveau puis vérifier les logs et HTTPS. Ne pas faire tourner deux applications sur les mêmes données en même temps. Retour arrière : arrêter la nouvelle version, la renommer, rétablir le nom de l'ancienne puis la démarrer, uniquement si la structure des données reste compatible.

## 8. Git et GitHub

```
git status --short
git diff --check
git diff --stat
git log -5 --oneline
git status -sb
```

Avant publication : ajouter explicitement les fichiers concernés, vérifier `git diff --cached`, créer le commit puis `git push origin main` si la branche de travail est bien main. Ne pas publier les secrets, dumps, certificats, exports Repomix ou documents locaux exclus. Éviter `git add .` lorsque des modifications indépendantes sont présentes.

### Publication et récupération Git

Exemple pour une modification volontaire du Dockerfile, depuis la racine :

```
if ((git branch --show-current) -ne "main") { throw "Branche différente de main" }
if (git diff --cached --name-only) { throw "Index déjà occupé : vérifier les fichiers" }
git add -- backend/Dockerfile
if ($LASTEXITCODE -ne 0) { throw "Ajout Git échoué" }
git diff --cached --check
if ($LASTEXITCODE -ne 0) { throw "Diff Git invalide" }
git diff --cached --stat
# Relire le diff avant de poursuivre : git diff --cached
git commit -m "fix: maintenance Docker"
if ($LASTEXITCODE -ne 0) { throw "Commit échoué" }
git push origin main
if ($LASTEXITCODE -ne 0) { throw "Publication échouée" }
git status -sb
```

Vérifier la branche et l’index avant commit. Arrêter si une commande échoue. Pour récupérer les mises à jour, protéger d’abord le travail local et utiliser `git fetch origin` puis `git pull --ff-only` sur la branche correcte. Pour annuler un commit déjà publié, examiner `git show <commit>` puis utiliser `git revert <commit>` (remplacer le paramètre par le SHA réel), tester et publier le nouveau commit. Ne pas utiliser de force push ni `reset --hard` pour une maintenance ordinaire. Un retour Git ne restaure aucune donnée.

## 9. SCSS et Bootstrap

Depuis `backend` :

```
Set-Location backend
if ((Test-Path package.json) -and (Test-Path package-lock.json)) {
    npm ci
    if ($LASTEXITCODE -ne 0) { throw "Installation npm échouée" }
}
$sass = Join-Path (Get-Location).Path "node_modules/.bin/sass.cmd"
if (-not (Test-Path -LiteralPath $sass)) {
    throw "Sass local absent : vérifier les dépendances du dépôt avant installation"
}
& $sass Styles:wwwroot/css --no-source-map
if ($LASTEXITCODE -ne 0) { throw "Compilation SCSS échouée" }
# Mode surveillance (facultatif, Ctrl+C pour arrêter) :
# & $sass --watch Styles:wwwroot/css --no-source-map
```

Le répertoire `Styles` et les CSS correspondants sont confirmés dans l’export. La présence de `package.json` et du lockfile n’est pas vérifiable dans cet export ; `npm ci` suppose un lockfile cohérent et Sass installé via le projet. La procédure vérifie ces prérequis et utilise le compilateur local pour éviter un téléchargement implicite par npx. Si Sass est installé autrement sur le poste, vérifier sa version et son chemin avant utilisation. Modifier les sources SCSS, jamais le CSS compilé directement. Revenir à la racine avec `Set-Location ..`.

## 10. Diagnostic

| Symptôme                 | Contrôle prioritaire                                                |
| ------------------------ | ------------------------------------------------------------------- |
| Application inaccessible | `docker ps`, logs, port 8443, certificat HTTPS                      |
| Erreur PostgreSQL        | serveur accessible, chaîne de connexion, rôle et droits, migrations |
| Notes absentes           | volume esportify-notes, chemin et permissions                       |
| Sessions invalidées      | volume Data Protection, configuration et clés                       |
| Interface non actualisée | recompilation Sass, cache navigateur, console et réseau             |
| Erreur de compilation    | sortie dotnet build, fichier et ligne concernés                     |

Adresse locale : https://localhost:8443. Ne pas désactiver la validation TLS pour masquer un défaut de certificat. Ne pas publier de logs contenant des données privées.

### Diagnostic réseau et HTTPS

```
Test-NetConnection -ComputerName localhost -Port 8443
Get-NetTCPConnection -LocalPort 8443 -State Listen -ErrorAction SilentlyContinue
docker port esportify-plus
# Adapter le serveur et le port PostgreSQL à la configuration réelle :
Test-NetConnection -ComputerName 127.0.0.1 -Port 5432
pg_isready -h 127.0.0.1 -p 5432
curl.exe -I https://localhost:8443/
```

Un port ouvert ou `pg_isready` ne prouve pas une authentification réussie. Contrôler la connexion SQL avec le rôle prévu. La connectivité depuis Windows ne garantit pas celle depuis le réseau Docker. Vérifier les journaux applicatifs et la configuration réseau sans afficher les variables secrètes.

## 11. Dépendances et sécurité

```
foreach ($project in @('.\backend\Esportify.Api.csproj','.\Esportify.Api.Tests\Esportify.Api.Tests.csproj')) {
    dotnet list $project package --vulnerable --include-transitive
    if ($LASTEXITCODE -ne 0) { throw "Audit NuGet échoué : $project" }
    dotnet list $project package --outdated
    if ($LASTEXITCODE -ne 0) { throw "Inventaire NuGet échoué : $project" }
}
```

La dernière vérification communiquée n'a signalé aucune vulnérabilité NuGet connue dans les sources consultées. Ce résultat est daté, et ne prouve pas l'absence de toute faille. Examiner séparément les dépendances npm et les mises à jour de l'image Docker ; tester avant mise à niveau.

Pour les dépendances front-end, depuis `backend` :

```
Push-Location backend
try {
    if (-not ((Test-Path package.json) -and (Test-Path package-lock.json))) { throw 'Lockfile absent : vérifier la procédure npm du dépôt' }
    npm audit
    npm outdated
} finally { Pop-Location }
```

`npm audit` peut retourner un code non nul lorsque des vulnérabilités sont signalées ; `npm outdated` peut le faire lorsque des mises à jour existent. Lire les résultats. Ne pas appliquer `npm audit fix --force` automatiquement. Les tests métier sont exécutés avec .NET ; ne pas assimiler `npm test` à la suite métier .NET. Pour Docker, vérifier régulièrement les mises à jour des images de base et reconstruire après revue. Aucun résultat d’audit npm ou d’image n’est revendiqué ici.

## 12. Ordre recommandé avant une modification

1. Identifier la cible, la version et le défaut.
2. Sauvegarder et vérifier la possibilité de retour arrière si les données sont concernées.
3. Modifier uniquement les fichiers nécessaires.
4. Compiler, effectuer les tests ciblés et la régression Release.
5. Contrôler les différences Git, publier les fichiers choisis.
6. Redéployer si nécessaire et contrôler le service.

Ne pas exécuter sans analyse les commandes de suppression de volumes, de bases ou de nettoyage global Docker. Les exemples de sauvegarde et de restauration ci-dessus restent à valider dans un environnement isolé ; ils ne sont pas présentés comme des preuves de tests réalisés.

## 13. Traçabilité et critères de clôture

Sources contrôlées statiquement : `backend/Dockerfile`, `backend/Data/AppDbContextDesignTimeFactory.cs`, `Esportify.Api.Tests/CommunityEventP04IntegrationTests.cs`, `backend/Styles/` et le dossier des migrations dans l’export `Esportify-Sources.xml` (172 fichiers). Les deux projets `.csproj` et leur référence sont confirmés. Les commandes ne dépendent plus de la solution `.slnx`. Les fichiers npm et la configuration effective de la machine ne sont pas confirmés ; la procédure Sass vérifie les prérequis localement. Les commandes ci-dessus n’ont pas été exécutées lors de cette revue.

| Contrôle                                      | État de référence                                           |
| --------------------------------------------- | ----------------------------------------------------------- |
| Compilation Release et 275 tests              | Réussis lors de la campagne communiquée du 24/11/2026       |
| Audit NuGet                                   | Aucune vulnérabilité connue signalée lors de cette campagne |
| Déploiement HTTPS et persistance              | Vérifiés sur le poste de travail                            |
| Restauration PostgreSQL et volumes isolés     | Procédures documentées, non exécutées ici                   |
| Audit npm, installation vierge, charge réelle | Non validés par une exécution dans cette documentation      |

Pour chaque intervention, noter la date, le commit, la cible, la sauvegarde, les commandes, les résultats, les anomalies et la décision de remise en service. Conserver les preuves sans secrets.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
