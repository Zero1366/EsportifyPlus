# Esportify+ — Déploiement Docker

**Mise à jour : 25 novembre 2026**\
**Sources :** `Esportify-Sources.xml` (`backend/Dockerfile`, `Program.cs`, `AppDbContextDesignTimeFactory.cs`) et compte rendu du 24 novembre.\
**Statut :** revue documentaire ; aucune commande Docker exécutée pendant cette mise à jour. Les résultats historiques sont ceux communiqués dans le compte rendu, non des mesures répétées ici.\
**Périmètre :** déploiement local conteneurisé, en environnement ASP.NET Core Production.

## Sommaire

- [1. Architecture de déploiement](#1-architecture-de-déploiement)
- [2. Construction de l'image](#2-construction-de-limage)
- [3. Configuration du conteneur final](#3-configuration-du-conteneur-final)
- [4. Persistance et sécurité](#4-persistance-et-sécurité)
- [5. Corrections apportées lors de la validation finale](#5-corrections-apportées-lors-de-la-validation-finale)
- [6. Commandes de validation](#6-commandes-de-validation)
- [7. Résultats constatés le 24 novembre 2026](#7-résultats-constatés-le-24-novembre-2026)
- [8. Preuves à associer](#8-preuves-à-associer)
- [9. Installation sur une machine vierge (procédure proposée)](#9-installation-sur-une-machine-vierge-procédure-proposée)

---

## 1. Architecture de déploiement

Le port 8443 est publié uniquement sur l'adresse de boucle locale `127.0.0.1`. Le conteneur exécute l'application Razor Pages et ses API. PostgreSQL est joint via la connexion existante ; son emplacement exact et ses paramètres ne sont pas reproduits ici. LiteDB conserve les notes du projet dans un volume Docker distinct.

## 2. Construction de l'image

Le fichier `backend/Dockerfile` utilise deux étapes :

- Image SDK .NET 10 : restauration NuGet et publication en Release.
- Image ASP.NET Core 10 : exécution des fichiers publiés, installation de `libgssapi-krb5-2`, création des répertoires persistants et exécution avec l'utilisateur non privilégié $APP_UID.

Le Dockerfile définit une écoute HTTP par défaut ; le lancement final la remplace explicitement par HTTPS. Les variables `ASPNETCORE_HTTP_PORTS` et `ASPNETCORE_HTTPS_PORTS` sont vides pour éviter un conflit avec `ASPNETCORE_URLS`.

Depuis la racine du dépôt :

```
docker build --no-cache -t esportify-plus:latest -f backend/Dockerfile backend
if ($LASTEXITCODE -ne 0) { throw 'Construction Docker échouée' }
```

## 3. Configuration du conteneur final

| Paramètre              | Valeur                                        |
| ---------------------- | --------------------------------------------- |
| Image                  | `esportify-plus:latest`                       |
| Conteneur              | `esportify-plus`                              |
| Environnement          | `Production`                                  |
| Réseau                 | `bridge`                                      |
| Publication            | `127.0.0.1:8443:8080`                         |
| Écoute ASP.NET Core    | `https://+:8080`                              |
| Redémarrage            | `unless-stopped`                              |
| Volume LiteDB          | `esportify-notes` → `/app/App_Data`           |
| Volume Data Protection | `esportify-dataprotection` → `/app/data/keys` |
| Certificat HTTPS       | `/https/esportify-docker.pfx` (lecture seule) |

La connexion PostgreSQL et le certificat sont repris de la configuration existante. Les paramètres SMTP éventuels sont également conservés ; aucun envoi SMTP réel n’a été vérifié lors de ce déploiement. Les mots de passe et les valeurs réelles des secrets ne figurent pas dans ce document.

### Reconstruction avec conservation de la configuration existante

La procédure de reconstruction ci-dessous reprend les variables du conteneur existant sans les afficher, écarte les anciennes variables de ports et conserve le certificat et les volumes. Elle suppose un conteneur existant correctement configuré ; elle ne constitue pas une procédure d'installation vierge.

```
$rawInspect = docker inspect esportify-plus
if ($LASTEXITCODE -ne 0) { throw 'Conteneur initial inaccessible' }
$oldContainer = ($rawInspect | ConvertFrom-Json)[0]
$certificate = @($oldContainer.Mounts | Where-Object {
    $_.Destination -eq '/https/esportify-docker.pfx' -and $_.Type -eq 'bind' -and -not $_.RW
})
if ($certificate.Count -ne 1) { throw 'Montage certificat non conforme' }
foreach ($mount in @(@{Name='esportify-notes'; Path='/app/App_Data'}, @{Name='esportify-dataprotection'; Path='/app/data/keys'})) {
    if (-not ($oldContainer.Mounts | Where-Object {
        $_.Type -eq 'volume' -and $_.Name -eq $mount.Name -and $_.Destination -eq $mount.Path
    })) { throw "Volume attendu absent : $($mount.Name)" }
}
$dockerEnvArgs = @()
foreach ($entry in $oldContainer.Config.Env) {
    if ($entry -notmatch '^(ASPNETCORE_(HTTP_PORTS|HTTPS_PORTS|URLS|ENVIRONMENT)|DOTNET_ENVIRONMENT)=') {
        $dockerEnvArgs += @('--env', $entry)
    }
}
$backupName = 'esportify-plus-backup-' + (Get-Date -Format 'yyyyMMdd-HHmmss')
```

Vérifier les sauvegardes selon `Commandes_Techniques.md`, la configuration effective du réseau et les autres montages éventuels. La procédure suppose exclusivement les trois montages documentés et le réseau bridge. Si la configuration diffère, adapter avant toute interruption. Les variables reprises peuvent contenir des secrets : ne pas afficher ni enregistrer $rawInspect, $oldContainer ou $dockerEnvArgs. Les arguments de processus et la configuration Docker restent accessibles aux comptes privilégiés.

```
docker image inspect esportify-plus:latest --format '{{.Id}}'
if ($LASTEXITCODE -ne 0) { throw 'Image indisponible' }
docker stop esportify-plus
if ($LASTEXITCODE -ne 0) { throw 'Arrêt impossible' }
docker rename esportify-plus $backupName
if ($LASTEXITCODE -ne 0) { throw 'Renommage échoué : vérifier le conteneur arrêté' }
docker run -d `
    --name esportify-plus `
    --restart unless-stopped `
    --network bridge `
    -p 127.0.0.1:8443:8080 `
    --mount 'type=volume,source=esportify-notes,target=/app/App_Data' `
    --mount 'type=volume,source=esportify-dataprotection,target=/app/data/keys' `
    --mount "type=bind,source=$($certificate[0].Source),target=/https/esportify-docker.pfx,readonly" `
    --env 'ASPNETCORE_ENVIRONMENT=Production' `
    --env 'ASPNETCORE_URLS=https://+:8080' `
    @dockerEnvArgs `
    esportify-plus:latest
$runExit = $LASTEXITCODE
Remove-Variable rawInspect,oldContainer,dockerEnvArgs -ErrorAction SilentlyContinue
if ($runExit -ne 0) { throw "Création échouée : contrôler le nouveau conteneur et préparer le retour à $backupName" }
```

Le succès de `docker run -d` ne garantit pas le démarrage de l'application. Contrôler les journaux et l'accès HTTPS selon la section 6. En cas d'échec, identifier précisément le nouveau conteneur, l'arrêter s'il existe, le renommer avec un nom distinct, puis redonner son nom initial à l'ancien conteneur et le démarrer. Ne procéder au retour arrière que si les données et le schéma restent compatibles avec l'ancienne image. Conserver les deux conteneurs et les sauvegardes jusqu'à validation.

Ne pas exécuter cette procédure si les prérequis ne sont pas réunis. Les anciens conteneurs sont conservés pour faciliter un retour arrière (arrêter le nouveau, le renommer, rétablir le nom de l’ancien, puis le démarrer) ; ils ne constituent pas une sauvegarde indépendante des bases partagées. Ne pas démarrer simultanément deux instances utilisant la même base LiteDB.

## 4. Persistance et sécurité

- PostgreSQL conserve les données relationnelles indépendamment du remplacement du conteneur.
- LiteDB : fichier `/app/App_Data/nosql/project_notes.db` dans le volume `esportify-notes`.
- Data Protection : clés XML conservées dans `esportify-dataprotection`, notamment pour permettre la continuité des cookies et jetons protégés, sous réserve d'une configuration compatible.
- HTTPS : certificat monté en lecture seule ; accès local uniquement.
- Vérifier `.gitignore` et `.dockerignore` dans le dépôt local avant publication ou construction : configurations sensibles, bases locales, certificats et exports Repomix doivent rester exclus. Ces fichiers ne figurent pas dans l’export inspecté ; les exclusions effectives et l’historique Git ne sont pas certifiés. Le `COPY . .` du Dockerfile impose de contrôler le contexte de construction `backend` pour éviter d’inclure des secrets dans les couches de l’image.

## 5. Corrections apportées lors de la validation finale

| Anomalie observée                                | Correction                                              | Résultat observé                           |
| ------------------------------------------------ | ------------------------------------------------------- | ------------------------------------------ |
| Bibliothèque `libgssapi_krb5.so.2` manquante     | Installation de `libgssapi-krb5-2` dans l'image runtime | Message absent des derniers journaux       |
| Avertissement de priorité `HTTP_PORTS` / `URLS`  | Configuration d'écoute unique au lancement HTTPS        | Avertissement absent des derniers journaux |
| Risque de perte de données lors d'une recréation | Réutilisation des volumes nommés                        | Fichier LiteDB et clé existante retrouvés  |

## 6. Commandes de validation

```
docker ps
docker logs --tail 60 esportify-plus
docker exec esportify-plus ls -lh /app/App_Data/nosql
docker exec esportify-plus ls -l /app/data/keys
docker exec esportify-plus dpkg-query -W libgssapi-krb5-2
docker port esportify-plus
curl.exe --fail --silent --show-error --output NUL https://localhost:8443/
if ($LASTEXITCODE -ne 0) { throw 'Contrôle HTTPS échoué : vérifier la confiance du certificat' }
```

Adresse de vérification : `https://localhost:8443`.

## 7. Résultats constatés le 24 novembre 2026

| Contrôle                                  | Résultat                                                                       |
| ----------------------------------------- | ------------------------------------------------------------------------------ |
| Compilation Release locale                | Réussie, 3,5 s                                                                 |
| Tests automatisés Release                 | 275 réussis, 0 échec, 0 ignoré                                                 |
| Audit NuGet direct et transitif           | Aucun paquet vulnérable signalé par les sources consultées                     |
| Construction Docker après ajout de GSSAPI | Réussie                                                                        |
| Démarrage final                           | Conteneur actif, environnement Production                                      |
| HTTPS                                     | Écoute sur le port 8080 du conteneur, publication locale 8443                  |
| PostgreSQL                                | Requêtes EF Core réussies dans les journaux                                    |
| LiteDB                                    | Fichier de 32 Ko retrouvé après recréation                                     |
| Data Protection                           | Clé préexistante du 19 novembre retrouvée                                      |
| Vérifications navigateur                  | Fonctionnement confirmé par l'utilisateur, notamment consultation des archives |

La campagne Release rapportée précède les dernières modifications documentaires du code ; elle ne constitue pas un nouveau résultat de tests pour cette version. La présence du paquet GSSAPI ne démontre pas une authentification Kerberos effective. La politique de redémarrage automatique a été configurée mais n’a pas fait l’objet d’un test de redémarrage de Docker Desktop. Les journaux du dernier démarrage ne présentent pas les deux anomalies corrigées. Les parcours manuels n'ont pas tous été rejoués ; aucun test de charge exhaustif ni audit complet des secrets n'a été effectué. Le déploiement documenté est local, et non une mise en ligne publique.

## 8. Preuves à associer

Preuves à conserver si déjà disponibles : compilation Release, résultat des 275 tests, audit NuGet, construction Docker, installation du paquet GSSAPI, `docker ps`, journaux de démarrage, présence des fichiers persistants et affichage du site HTTPS. Masquer les secrets et les données personnelles éventuelles avant diffusion.

## 9. Installation sur une machine vierge (procédure proposée)

**Statut : à tester de bout en bout sur une autre machine.** Le déploiement du 24 novembre a réutilisé une base et des volumes existants. La procédure suivante propose PostgreSQL dans un second conteneur, sur un réseau privé nommé `esportify-net` (différent du réseau `bridge` du déploiement observé). PostgreSQL 17 est une version proposée pour cette installation, pas une version relevée sur le serveur existant. Ne pas exécuter ces commandes sur l'installation actuelle sans adaptation.

### 9.1 Prérequis et récupération du projet

Installer Docker Desktop (conteneurs Linux), Git, le SDK .NET 10 et PowerShell. PowerShell 7.2 ou ultérieur est nécessaire pour `Read-Host -MaskInput`. Prévoir un compte SMTP capable d'envoyer les liens de confirmation et de réinitialisation. Vérifier que les ports locaux 5432 et 8443 sont libres et qu’aucun conteneur, réseau ou volume portant les noms de cette procédure n’existe déjà. Sinon, interrompre la procédure et préparer une installation séparée ; `docker volume create` peut réutiliser un volume existant.

```
docker version
dotnet --version
git clone https://github.com/Zero1366/EsportifyPlus.git
Set-Location EsportifyPlus
dotnet tool install --global dotnet-ef --version 10.0.0
```

Si `dotnet-ef` est déjà installé, vérifier sa version avec `dotnet ef --version` plutôt que le réinstaller. Vérifier que le dépôt contient le Dockerfile final et les migrations EF Core. Utiliser le dossier racine pour les commandes suivantes.

### 9.2 Préparer PostgreSQL

Créer un réseau dédié et un fichier de configuration hors du dépôt. Le mot de passe du superutilisateur PostgreSQL doit être fort, unique et remplacé localement. Les mots de passe d'exemple ci-dessous ne sont pas des valeurs à utiliser.

```
$privateDir = Join-Path $HOME 'esportify-local'
New-Item -ItemType Directory -Force -Path $privateDir | Out-Null
$pgEnv = Join-Path $privateDir 'postgres.env'
notepad $pgEnv
```

Contenu de `postgres.env` (remplacer le marqueur avant d'enregistrer) :

```
POSTGRES_USER=postgres
POSTGRES_PASSWORD=REMPLACER_SECRET_POSTGRES
POSTGRES_DB=postgres
```

Protéger le répertoire avec les permissions Windows appropriées (compte utilisateur et administrateurs autorisés seulement). Les fichiers d'environnement restent en clair sur disque et les variables des conteneurs sont accessibles aux personnes disposant d'un accès Docker : ne pas diffuser les sorties de `docker inspect` complètes.

```
docker network create esportify-net
if ($LASTEXITCODE -ne 0) { throw 'Création réseau échouée' }
docker volume create esportify-postgres
if ($LASTEXITCODE -ne 0) { throw 'Création volume échouée' }
docker run -d --name esportify-postgres `
    --restart unless-stopped `
    --network esportify-net `
    -p 127.0.0.1:5432:5432 `
    --env-file $pgEnv `
    --mount 'type=volume,source=esportify-postgres,target=/var/lib/postgresql/data' `
    postgres:17
if ($LASTEXITCODE -ne 0) { throw 'Création PostgreSQL échouée' }

docker exec esportify-postgres pg_isready -U postgres
```

Attendre que PostgreSQL accepte les connexions. Ouvrir une session SQL avec le superutilisateur local du conteneur :

```
docker exec -it esportify-postgres psql -U postgres -d postgres
```

Dans **psql**, et non dans PowerShell, activer l’arrêt sur erreur avec `\set ON_ERROR_STOP on`, puis créer les deux rôles et la base (les commandes `\password` demandent les mots de passe sans les afficher) :

```
\set ON_ERROR_STOP on
CREATE ROLE esportify_owner LOGIN;
\password esportify_owner
CREATE ROLE esportify_app LOGIN;
\password esportify_app
CREATE DATABASE esportify OWNER esportify_owner;
CREATE DATABASE esportify_test OWNER esportify_owner;
REVOKE CONNECT, TEMPORARY ON DATABASE esportify FROM PUBLIC;
GRANT CONNECT ON DATABASE esportify TO esportify_app;
\connect esportify
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
GRANT USAGE ON SCHEMA public TO esportify_app;
\quit
```

Ces rôles ne sont pas superutilisateurs. Le propriétaire sert aux migrations ; l'application utilise un rôle séparé sans droits de création de tables. Ne pas recréer ces objets sur une base existante. La base esportify_test est réservée aux tests ; ne pas y connecter le conteneur web de démonstration. Préparer ses migrations et droits séparément avant tout test d’écriture, selon `Commandes_Techniques.md`.

### 9.3 Initialiser le schéma EF Core

`Program.cs` initialise les rôles Identity mais ne lance pas automatiquement les migrations. La fabrique `AppDbContextDesignTimeFactory` impose explicitement l'hôte, le port, la base cible et le rôle `esportify_owner`. Sur cette installation neuve, vérifier que la base `esportify` est vide et sauvegarder son état initial avant d'autoriser les migrations. Sur une base existante, une sauvegarde validée est indispensable.

```
docker exec esportify-postgres pg_dump -U postgres -Fc -f /tmp/esportify-initial.dump esportify
if ($LASTEXITCODE -ne 0) { throw 'Dump initial échoué' }
docker cp esportify-postgres:/tmp/esportify-initial.dump (Join-Path $privateDir 'esportify-initial.dump')
if ($LASTEXITCODE -ne 0) { throw 'Copie du dump échouée' }
docker exec esportify-postgres pg_restore -l /tmp/esportify-initial.dump
if ($LASTEXITCODE -ne 0) { throw 'Lecture du dump échouée' }
```

Vérifier les codes de sortie et la lisibilité du dump. Avant de définir la confirmation de sauvegarde, effectuer une restauration de contrôle sur une base neuve isolée selon la section 5 de `Commandes_Techniques.md`, avec les paramètres adaptés au serveur PostgreSQL créé ici. La liste du dump seule ne suffit pas. Saisir la chaîne de connexion du propriétaire localement, sans la publier (gérer les caractères spéciaux avec les règles de chaînes Npgsql).

```
$env:ESPORTIFY_DESIGNTIME_CONNECTION = Read-Host 'Connexion owner (Host=127.0.0.1;Port=5432;Database=esportify;Username=esportify_owner;Password=...)' -MaskInput
$env:ESPORTIFY_DESIGNTIME_TARGET = 'esportify'
$env:ESPORTIFY_DESIGNTIME_HOST = '127.0.0.1'
$env:ESPORTIFY_DESIGNTIME_PORT = '5432'
$env:ASPNETCORE_ENVIRONMENT = 'Migration'
# Seulement après les vérifications de la sauvegarde et de la cible :
$env:ESPORTIFY_MAIN_MIGRATION_CONFIRM = 'I_HAVE_VALIDATED_BACKUP'
try {
    dotnet ef migrations script --idempotent --project backend/Esportify.Api.csproj --startup-project backend/Esportify.Api.csproj --output (Join-Path $privateDir "migration-review.sql")
    if ($LASTEXITCODE -ne 0) { throw 'Export SQL échoué' }
    if ((Read-Host "Après lecture du SQL et validation de la cible, saisir APPLIQUER") -cne "APPLIQUER") { throw 'Migration annulée' }
    dotnet ef database update --project backend/Esportify.Api.csproj --startup-project backend/Esportify.Api.csproj
    if ($LASTEXITCODE -ne 0) { throw 'Migration échouée : arrêter la procédure.' }
}
finally {
    'ESPORTIFY_DESIGNTIME_CONNECTION','ESPORTIFY_DESIGNTIME_TARGET','ESPORTIFY_DESIGNTIME_HOST','ESPORTIFY_DESIGNTIME_PORT','ESPORTIFY_MAIN_MIGRATION_CONFIRM','ASPNETCORE_ENVIRONMENT' | ForEach-Object { Remove-Item "Env:$_" -ErrorAction SilentlyContinue }
}
```

Les migrations créent les tables, contraintes et index. Attribuer ensuite les droits d'exploitation au rôle applicatif. Depuis PowerShell :

```
docker exec -it esportify-postgres psql -U postgres -d esportify
```

Dans psql :

```
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO esportify_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO esportify_app;
ALTER DEFAULT PRIVILEGES FOR ROLE esportify_owner IN SCHEMA public
    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO esportify_app;
ALTER DEFAULT PRIVILEGES FOR ROLE esportify_owner IN SCHEMA public
    GRANT USAGE, SELECT ON SEQUENCES TO esportify_app;
\quit
```

Vérifier les droits et l'historique des migrations avant de démarrer l'application. Ces droits incluent les tables techniques Identity et EF ; limiter les privilèges selon les besoins réels. Ces droits sont un profil CRUD général proposé pour l'installation ; un audit plus fin des droits par table reste possible.

### 9.4 Certificat HTTPS et configuration locale

Créer un certificat de développement .NET pour `localhost` et l'approuver sur la machine Windows. Il est destiné à la démonstration locale et non à un serveur public.

```
$cert = Join-Path $privateDir 'esportify-docker.pfx'
$certPassword = Read-Host 'Mot de passe du PFX' -MaskInput
dotnet dev-certs https --trust -ep $cert -p $certPassword
if ($LASTEXITCODE -ne 0) { throw 'Création du certificat échouée.' }
Remove-Variable certPassword
$appEnv = Join-Path $privateDir 'app.env'
notepad $appEnv
```

Le mot de passe passé au programme de création du certificat peut être accessible aux outils d'inspection des processus pendant son exécution. Ne pas le saisir en clair dans la commande ni conserver un historique contenant des valeurs secrètes.

Contenu de `app.env` à compléter localement. Ne laisser aucun marqueur `REMPLACER_`. Les fichiers env doivent être conservés hors du dépôt et du contexte Docker ; vérifier leurs permissions, les valeurs nécessaires et les règles d’échappement Npgsql. La connexion PostgreSQL utilise le nom du conteneur sur le réseau privé, pas `localhost`. Le compte SMTP et le port doivent correspondre au fournisseur choisi ; `UseSsl=false` exige STARTTLS dans ce projet, `true` utilise TLS implicite.

```
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=https://+:8080
ASPNETCORE_HTTP_PORTS=
ASPNETCORE_HTTPS_PORTS=
ASPNETCORE_Kestrel__Certificates__Default__Path=/https/esportify-docker.pfx
ASPNETCORE_Kestrel__Certificates__Default__Password=REMPLACER_SECRET_PFX
ConnectionStrings__DefaultConnection=Host=esportify-postgres;Port=5432;Database=esportify;Username=esportify_app;Password=REMPLACER_SECRET_APP
DataProtection__KeysPath=/app/data/keys
Email__PublicBaseUrl=https://localhost:8443
Email__Smtp__Host=REMPLACER_HOTE_SMTP
Email__Smtp__Port=587
Email__Smtp__UserName=REMPLACER_COMPTE_SMTP
Email__Smtp__Password=REMPLACER_SECRET_SMTP
Email__Smtp__FromAddress=REMPLACER_ADRESSE_EXPEDITEUR
Email__Smtp__UseSsl=false
BootstrapAdmin__Email=REMPLACER_ADRESSE_ADMIN
```

`BootstrapAdmin__Email` ne crée aucun compte automatiquement. L'adresse doit correspondre au joueur inscrit et confirmé avant promotion. Les liens `localhost` doivent être ouverts depuis le PC qui héberge le site. Vérifier que le fichier PFX est lisible par l'utilisateur non privilégié du conteneur, sans rendre les autres secrets publics.

### 9.5 Construire et démarrer l'application

```
docker build --no-cache -t esportify-plus:latest -f backend/Dockerfile backend
if ($LASTEXITCODE -ne 0) { throw 'Construction échouée.' }
docker volume create esportify-notes
if ($LASTEXITCODE -ne 0) { throw 'Création volume notes échouée' }
docker volume create esportify-dataprotection
if ($LASTEXITCODE -ne 0) { throw 'Création volume clés échouée' }

docker run -d `
    --name esportify-plus `
    --restart unless-stopped `
    --network esportify-net `
    -p 127.0.0.1:8443:8080 `
    --env-file $appEnv `
    --mount 'type=volume,source=esportify-notes,target=/app/App_Data' `
    --mount 'type=volume,source=esportify-dataprotection,target=/app/data/keys' `
    --mount "type=bind,source=$cert,target=/https/esportify-docker.pfx,readonly" `
    esportify-plus:latest
if ($LASTEXITCODE -ne 0) { throw 'Création conteneur web échouée' }
```

Contrôler `docker ps`, `docker logs --tail 60 esportify-plus`, puis ouvrir `https://localhost:8443`. Les volumes neufs héritent normalement des répertoires préparés dans l'image ; vérifier les permissions et l'absence d'erreurs d'écriture. Ne pas utiliser `--privileged` ni passer le conteneur en root pour contourner un défaut de permissions.

### 9.6 Initialiser le premier administrateur

Le code `AdminBootstrapper` n'invente pas un compte : il exige un joueur existant, confirmé, non verrouillé et portant le rôle `Player`. Créer ce compte via `/Inscription`, ouvrir le lien de confirmation reçu par e-mail, puis se déconnecter. La valeur `BootstrapAdmin__Email` doit correspondre exactement à cette adresse.

Lancer la commande ponctuelle avec la même image, le même réseau, les mêmes variables et les mêmes volumes. Arrêter l'instance web pendant l'opération pour éviter les accès concurrents à LiteDB. Le mode bootstrap est interdit hors Development dans `Program.cs`. La surcharge Development ci-dessous concerne exclusivement le conteneur ponctuel, sans publication de port ; le conteneur web reste en Production. Le mode bootstrap quitte le processus après promotion.

```
docker stop esportify-plus
if ($LASTEXITCODE -ne 0) { throw 'Arrêt du service échoué' }
docker run --rm `
    --network esportify-net `
    --env-file $appEnv `
    --mount 'type=volume,source=esportify-notes,target=/app/App_Data' `
    --mount 'type=volume,source=esportify-dataprotection,target=/app/data/keys' `
    --mount "type=bind,source=$cert,target=/https/esportify-docker.pfx,readonly" `
    --env ASPNETCORE_ENVIRONMENT=Development `
    esportify-plus:latest --bootstrap-admin=true
if ($LASTEXITCODE -ne 0) { throw 'Bootstrap échoué : examiner le diagnostic avant de poursuivre.' }
docker start esportify-plus
if ($LASTEXITCODE -ne 0) { throw 'Redémarrage échoué' }
```

Se reconnecter et vérifier l'accès à `/Administration`. Le rôle `Player` est retiré lors de la promotion et le SecurityStamp est renouvelé. Ne pas modifier directement les tables Identity ni contourner la confirmation de l'adresse. En cas d'échec SMTP, corriger la configuration puis demander un nouveau lien.

### 9.7 Contrôles et limites

- Vérifier les parcours visiteur, joueur et administrateur ; vérifier l'inscription, la confirmation et la réinitialisation par e-mail.
- Créer une note temporaire dans l'administration avant de vérifier le fichier LiteDB (il peut être créé au premier accès). Redémarrer le conteneur puis vérifier les données et les clés.
- Vérifier la pagination, les logs et le redémarrage automatique ; tester la sauvegarde et la restauration dans un environnement isolé.
- Les volumes ne constituent pas des sauvegardes indépendantes. Ne jamais utiliser `docker volume prune` pour nettoyer cette installation.
- Ce scénario de premier lancement, les commandes de création des rôles et le réseau privé proposé n'ont pas été exécutés ici. Ils complètent la documentation existante sans prétendre constituer une preuve de validation sur machine vierge.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
