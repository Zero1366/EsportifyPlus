
# Architecture front-end — Esportify+

**Auteur :** DENAES Cyril\
**Projet :** Esportify+\
**Technologies :** ASP.NET Core Razor Pages, Bootstrap 5.3.8, SCSS et JavaScript

---

## 1. Présentation de l'architecture

J'ai développé l'interface d'Esportify+ avec **ASP.NET Core Razor Pages**, qui permet de générer les pages HTML côté serveur.

Chaque page Razor repose généralement sur deux fichiers :

| Fichier | Rôle |
|---|---|
| `.cshtml` | Définit la structure HTML et l'affichage des données. |
| `.cshtml.cs` | Contient le code C# chargé de préparer les données et de traiter les requêtes. |

Le navigateur affiche ensuite le HTML généré, applique les styles CSS et exécute les scripts JavaScript nécessaires aux interactions.

Les règles métier et les autorisations restent contrôlées côté serveur.

## 2. Organisation des fichiers

Le front-end est organisé principalement autour des répertoires suivants :

| Emplacement | Responsabilité |
|---|---|
| `Pages/` | Contient les pages Razor : accueil, compétitions, authentification et administration. |
| `Pages/Shared/_Layout.cshtml` | Définit la structure commune, la navigation et le pied de page. |
| `Styles/` | Regroupe les fichiers SCSS utilisés pour personnaliser l'interface. |
| `wwwroot/css/` | Contient les fichiers CSS compilés. |
| `wwwroot/js/` | Contient les scripts JavaScript exécutés dans le navigateur. |

### Gestion de l'apparence

J'utilise **Bootstrap 5.3.8** pour la mise en page responsive et certains composants de l'interface.

Les styles personnalisés sont organisés dans des fichiers SCSS, notamment :

- `site.scss` : styles généraux de l'application ;
- `header.scss` : présentation de l'en-tête ;
- `accessibility.scss` : adaptations liées à l'accessibilité.

Les fichiers SCSS sont compilés en CSS avant leur utilisation par le navigateur. Je conserve les fichiers SCSS comme sources et ne modifie pas directement les CSS générés.

## 3. Structure commune et gestion de l'affichage

Le fichier `_Layout.cshtml` centralise les éléments communs aux différentes pages :

- l'en-tête et la navigation ;
- la zone principale du contenu ;
- le pied de page ;
- les ressources CSS et JavaScript nécessaires.

L'interface adapte les liens et les actions visibles selon le profil de l'utilisateur :

| Profil | Affichage |
|---|---|
| Visiteur | Pages publiques et accès aux formulaires d'authentification. |
| Joueur connecté | Consultation des compétitions et accès aux fonctionnalités autorisées. |
| Administrateur | Accès aux interfaces de gestion et d'administration. |

Cette adaptation de l'affichage ne remplace pas la sécurité : **les autorisations sont également vérifiées côté serveur**.

## 4. Références techniques

Les éléments de cette architecture sont consultables dans les fichiers du projet :

| Élément | Référence |
|---|---|
| Pages Razor et modèles C# | `backend/Pages/` |
| Structure commune | `backend/Pages/Shared/_Layout.cshtml` |
| Styles SCSS | `backend/Styles/` |
| Ressources CSS et JavaScript | `backend/wwwroot/` |
| Schéma d'architecture front-end | `Schema_architecture_frontend.svg` |
| Preuves des interfaces | Document 10 — Captures et preuves en localhost |

**Dépôt du projet :** https://github.com/Zero1366/EsportifyPlus

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
