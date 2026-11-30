# Esportify+ — Matrice des permissions

**Mise à jour :** 25 novembre 2026.\
**Source :** export `Esportify-Sources.xml` (172 fichiers).\
**Statut :** analyse statique du code ; aucun test ni changement applicatif exécuté lors de cette rédaction.

## Sommaire

- [1. Convention de lecture](#1-convention-de-lecture)
- [2. Pages et comptes](#2-pages-et-comptes)
- [3. Tournois et inscriptions](#3-tournois-et-inscriptions)
- [4. Matchs amicaux](#4-matchs-amicaux)
- [5. Événements communautaires](#5-événements-communautaires)
- [6. Administration et notes](#6-administration-et-notes)
- [7. Inventaire des autorisations API](#7-inventaire-des-autorisations-api)
- [8. Vérifications de la matrice](#8-vérifications-de-la-matrice)

---

## 1. Convention de lecture

La matrice décrit les autorisations déclarées et les conditions métier des neuf contrôleurs API, ainsi que les principales pages Razor. Le visiteur n'a pas de rôle Identity. Les rôles Player et Admin sont distincts ; Admin n'hérite pas automatiquement de Player. Une autorisation de rôle ne garantit pas le succès d'une action : le serveur vérifie également les paramètres, la propriété, la visibilité et le cycle de vie.

**Oui** = rôle autorisé ; **Conditionnel** = rôle autorisé avec règles métier ; **Non** = rôle non autorisé. **Public** = aucune authentification explicite exigée, sans dispenser des validations ou du CSRF sur les écritures concernées.

## 2. Pages et comptes

| Page ou action                                               | Visiteur | Player | Admin  |
| ------------------------------------------------------------ | -------- | ------ | ------ |
| Accueil et À propos                                          | Oui      | Oui    | Oui    |
| Connexion, inscription, confirmation, renvoi et récupération | Public   | Public | Public |
| Tournois et événements                                       | Non      | Oui    | Oui    |
| Administration                                               | Non      | Non    | Oui    |
| Déconnexion et profil API                                    | Non      | Oui    | Oui    |
| Test d'accès Admin                                           | Non      | Non    | Oui    |
| Jeton CSRF API                                               | Public   | Public | Public |

Les parcours publics peuvent présenter une interface ou un comportement différent selon l'état de session. La matrice ne promet pas qu'un compte déjà connecté pourra créer un autre compte sans autres validations.

## 3. Tournois et inscriptions

| Action API                                           | Visiteur | Player                                | Admin                       |
| ---------------------------------------------------- | -------- | ------------------------------------- | --------------------------- |
| Consulter liste / détail                             | Non      | Conditionnel                          | Oui                         |
| Créer tournoi classique                              | Non      | Oui, communautaire                    | Oui, officiel               |
| Créer simulation / démonstration immédiate ou rapide | Non      | Non                                   | Conditionnel                |
| Modifier tournoi                                     | Non      | Propre tournoi communautaire          | Conditionnel                |
| Modifier visibilité                                  | Non      | Propriétaire                          | Oui                         |
| Supprimer tournoi non archivé                        | Non      | Propriétaire, conditions et quota     | Conditions métier           |
| Supprimer tournoi archivé                            | Non      | Propriétaire, conditions et quota     | Conditions métier           |
| Clôturer avec résultats                              | Non      | Propre tournoi communautaire          | Conditions métier           |
| S'inscrire / se désinscrire                          | Non      | Conditionnel, inscription personnelle | Non                         |
| Compter inscriptions                                 | Non      | Conditionnel                          | Oui, si ressource existante |
| Consulter sa propre inscription                      | Non      | Conditionnel                          | Non                         |

Les listes et détails filtrent les tournois visibles ou appartenant au demandeur ; Admin peut voir les tournois masqués. `TournamentLifecyclePolicy.CanManage` autorise Admin à gérer les tournois officiels et communautaires et limite Player à ses propres tournois communautaires. La visibilité et la suppression utilisent une vérification spécifique Admin ou propriétaire. Les inscriptions excluent les tournois simulés et appliquent leurs propres conditions, notamment le délai de cinq minutes, le doublon et la capacité. La clôture manuelle concerne les tournois non simulés ayant commencé et non déjà terminés.

## 4. Matchs amicaux

| Action API                 | Visiteur | Player                | Admin |
| -------------------------- | -------- | --------------------- | ----- |
| Lister / consulter         | Non      | Oui                   | Oui   |
| Créer                      | Non      | Oui                   | Non   |
| Modifier / supprimer       | Non      | Propriétaire et délai | Non   |
| Rejoindre / quitter        | Non      | Conditionnel          | Non   |
| Compter participants       | Non      | Oui                   | Oui   |
| Consulter sa participation | Non      | Oui                   | Non   |

La création inscrit automatiquement le créateur. Seul le créateur peut modifier ou supprimer le match ; il ne peut pas le quitter par l'action `Leave`. Les inscriptions suivent les contrôles de délai, doublon et capacité. L'administrateur n'a pas de dérogation générale aux actions explicitement réservées à Player.

## 5. Événements communautaires

| Action API                    | Visiteur | Player                            | Admin             |
| ----------------------------- | -------- | --------------------------------- | ----------------- |
| Lister / consulter            | Non      | Conditionnel                      | Oui               |
| Créer                         | Non      | Communautaire                     | Conditionnel      |
| Modifier                      | Non      | Propre événement, conditions      | Conditions métier |
| Modifier visibilité           | Non      | Propriétaire                      | Oui               |
| Supprimer / supprimer archive | Non      | Propriétaire, conditions et quota | Conditions métier |
| Compter participants          | Non      | Conditionnel                      | Oui               |
| Consulter sa participation    | Non      | Conditionnel                      | Non               |
| Participer / se désinscrire   | Non      | Conditionnel                      | Non               |

La visibilité des listes et détails est contrôlée par `IsVisible`, l'identifiant du créateur ou le rôle Admin. La simulation est réservée à un événement officiel géré par Admin ; les conditions de catégorie, dates, mode rapide et état restent applicables. La participation personnelle utilise le rôle Player et les règles propres à l'événement. Une ressource masquée n'est pas une ressource supprimée.

## 6. Administration et notes

| Action API                                    | Visiteur       | Player         | Admin                          |
| --------------------------------------------- | -------------- | -------------- | ------------------------------ |
| Lister, paginer, rechercher comptes / joueurs | Non            | Non            | Oui                            |
| Consulter compte / joueur                     | Non            | Non            | Oui                            |
| Suspendre / réactiver                         | Non            | Non            | Conditions sur le compte cible |
| Supprimer compte                              | Non            | Non            | Conditions sur le compte cible |
| Lire / créer / supprimer notes LiteDB         | Non            | Non            | Oui                            |
| Modifier une note                             | Non disponible | Non disponible | Non disponible                 |

Les protections de `AdminController` limitent les actions sensibles sur les comptes Admin et les dépendances métier. Les notes sont réservées à Admin via `ProjectNotesController` et `ProjectNotesService` ; aucun endpoint de modification n'est recensé.

## 7. Inventaire des autorisations API

Le tableau est généré à partir des attributs HTTP et Authorize des contrôleurs dans l'export. Les constantes de rôles de `TournamentsController` sont résolues en Admin et Player. Les actions publiques restent soumises aux validations applicables. `Connecté` correspond à `[Authorize]` sans restriction de rôle supplémentaire.

| Contrôleur | Méthode HTTP | Modèle relatif de route | Autorisation déclarée | CSRF explicite |
| ---------- | ------------ | ----------------------- | --------------------- | -------------- |

| `AdminController` | GET | `users` | Admin | Non |
| `AdminController` | GET | `users/paged` | Admin | Non |
| `AdminController` | GET | `users/{id}` | Admin | Non |
| `AdminController` | POST | `users/{id}/suspend` | Admin | Oui |
| `AdminController` | POST | `users/{id}/reactivate` | Admin | Oui |
| `AdminController` | DELETE | `users/{id}` | Admin | Oui |
| `AdminController` | GET | `players` | Admin | Non |
| `AdminController` | GET | `players/{id}` | Admin | Non |
| `AuthController` | POST | `Login` | Public | Oui |
| `AuthController` | POST | `logout` | Connecté | Oui |
| `AuthController` | GET | `me` | Connecté | Non |
| `AuthController` | GET | `admin-test` | Admin | Non |
| `AuthRegistrationController` | POST | `register` | Public | Oui |
| `AuthRegistrationController` | POST | `resend-confirmation` | Public | Oui |
| `CommunityEventsController` | GET | `/` | Player / Admin | Non |
| `CommunityEventsController` | GET | `{id:int}` | Player / Admin | Non |
| `CommunityEventsController` | POST | `/` | Player / Admin | Oui |
| `CommunityEventsController` | PUT | `{id:int}` | Player / Admin | Oui |
| `CommunityEventsController` | PUT | `{id:int}/visibility` | Player / Admin | Oui |
| `CommunityEventsController` | DELETE | `{id:int}` | Player / Admin | Oui |
| `CommunityEventsController` | DELETE | `{id:int}/archive` | Player / Admin | Oui |
| `CommunityEventsController` | GET | `{id:int}/participants` | Player / Admin | Non |
| `CommunityEventsController` | GET | `{id:int}/participants/mine` | Player | Non |
| `CommunityEventsController` | POST | `{id:int}/participants` | Player | Oui |
| `CommunityEventsController` | DELETE | `{id:int}/participants` | Player | Oui |
| `FriendlyMatchesController` | GET | `/` | Player / Admin | Non |
| `FriendlyMatchesController` | GET | `{id:int}` | Player / Admin | Non |
| `FriendlyMatchesController` | POST | `/` | Player | Oui |
| `FriendlyMatchesController` | PUT | `{id:int}` | Player | Oui |
| `FriendlyMatchesController` | DELETE | `{id:int}` | Player | Oui |
| `FriendlyMatchesController` | POST | `{id:int}/join` | Player | Oui |
| `FriendlyMatchesController` | DELETE | `{id:int}/leave` | Player | Oui |
| `FriendlyMatchesController` | GET | `{id:int}/participants/count` | Player / Admin | Non |
| `FriendlyMatchesController` | GET | `{id:int}/participants/mine` | Player | Non |
| `ProjectNotesController` | GET | `/` | Admin | Non |
| `ProjectNotesController` | POST | `/` | Admin | Oui |
| `ProjectNotesController` | DELETE | `{id:guid}` | Admin | Oui |
| `SecurityController` | GET | `csrf` | Public | Non |
| `TournamentRegistrationsController` | POST | `/` | Player | Oui |
| `TournamentRegistrationsController` | DELETE | `/` | Player | Oui |
| `TournamentRegistrationsController` | GET | `count` | Player / Admin | Non |
| `TournamentRegistrationsController` | GET | `mine` | Player | Non |
| `TournamentsController` | POST | `/` | Player / Admin | Oui |
| `TournamentsController` | POST | `demo-immediate` | Admin | Oui |
| `TournamentsController` | POST | `demo-quick` | Admin | Oui |
| `TournamentsController` | GET | `/` | Player / Admin | Non |
| `TournamentsController` | GET | `{id:int}` | Player / Admin | Non |
| `TournamentsController` | PUT | `{id:int}` | Player / Admin | Oui |
| `TournamentsController` | PUT | `{id:int}/visibility` | Player / Admin | Oui |
| `TournamentsController` | DELETE | `{id:int}` | Player / Admin | Oui |
| `TournamentsController` | DELETE | `{id:int}/archive` | Player / Admin | Oui |
| `TournamentsController` | POST | `{id:int}/complete` | Player / Admin | Oui |

## 8. Vérifications de la matrice

Contrôles à effectuer sur les comptes de démonstration pendant la campagne finale : visiteur vers une page protégée, Player vers une API Admin, Player vers la modification d'une ressource appartenant à un autre joueur, Admin vers une action réservée à Player, accès à une compétition masquée, écriture sans jeton CSRF. Observer les refus côté serveur ; selon la nature de l'endpoint, un refus peut être un 401, un 403, une redirection d'authentification ou un 404 de masquage. Ne pas assimiler toutes les erreurs métier à des refus d'autorisation.

Les sources de référence sont les neuf fichiers `backend/Controllers/*Controller.cs`, les PageModels protégés, `TournamentLifecyclePolicy.cs` et les services de participation. Voir également l'inventaire CRUD et les routes HTTP existants. Aucun test n'a été rejoué ; les captures seront associées lors du contrôle final. Une seule preuve pertinente de refus peut servir à plusieurs documents.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
