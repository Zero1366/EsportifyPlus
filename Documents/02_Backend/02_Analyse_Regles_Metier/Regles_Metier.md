# Esportify+ — Comprendre les mécanismes des règles métier

**Périmètre :** code source `backend/` de l'archive *EsportifyPlus-main (2)*, version examinée le 24 novembre 2026.\
**Objet :** expliquer le déroulement des traitements côté serveur, leurs conditions d'acceptation et leurs refus.\
**Auteur du projet :** DENAES Cyril.

## 1. Comment une règle métier est appliquée

Une règle métier n'est pas seulement une condition inscrite dans un formulaire. Dans Esportify+, elle est évaluée **sur le serveur**, au moment où une opération est demandée. C'est important : les informations affichées dans le navigateur peuvent avoir changé entre l'ouverture d'une page et l'envoi d'une requête.

Le traitement suit généralement quatre étapes :

1. **Identifier l'action et son auteur.** Le contrôleur reçoit la requête HTTP. L'authentification et les attributs `[Authorize]` limitent l'accès selon le rôle, par exemple `Player` ou `Admin`.
2. **Valider ce qui est demandé.** Les DTO et modèles imposent les champs nécessaires, les longueurs et les bornes numériques. Le contrôleur ou le service vérifie ensuite les conditions qui dépendent du contexte, notamment les dates.
3. **Relire l'état réel en base.** Avant une modification sensible, le serveur vérifie si le contenu existe toujours, qui en est propriétaire, s'il a commencé, s'il est terminé ou s'il possède déjà des participants.
4. **Enregistrer ou refuser.** Si toutes les conditions sont satisfaites, la modification est sauvegardée. Sinon, le serveur renvoie un refus adapté, sans considérer qu'un bouton visible dans l'interface constitue une autorisation.

La séparation est volontaire : **le rôle autorise une catégorie d'actions, mais l'état métier détermine si une action précise reste possible**. Un joueur peut être autorisé à modifier son tournoi et recevoir malgré tout un refus parce que ce tournoi est trop proche de son démarrage.

*Points d'entrée représentatifs :* `Controllers/TournamentsController.cs`, `Controllers/CommunityEventsController.cs`, `Controllers/FriendlyMatchesController.cs`.

## 2. Tournois : de la création à la clôture

### 2.1 Pourquoi la création vérifie la date et le rôle

Lorsqu'un utilisateur soumet un tournoi, `TournamentsController.Create()` vérifie d'abord les informations transmises : nom de **3 à 100 caractères**, description de **10 à 1 000 caractères**, capacité de **2 à 128 participants** et date valide. Il contrôle ensuite que le démarrage est prévu **à plus de cinq minutes** de l'instant courant.

Ce délai constitue une marge de préparation. Il évite qu'un tournoi classique soit créé alors que son lancement est imminent. Le serveur détermine lui-même le type de tournoi à partir du rôle connecté : une création par `Player` devient **communautaire**, tandis que celle d'un `Admin` devient **officielle**. Un joueur ne peut pas activer la simulation en transmettant simplement `IsSimulated = true` dans sa requête : le contrôleur refuse cette tentative.

Une fois ces conditions validées, une entité `Tournament` est créée et enregistrée avec son propriétaire, sa date et ses indicateurs (`IsOfficial`, `IsSimulated`, `IsCompleted`).

### 2.2 Pourquoi les inscriptions et la gestion n'ont pas le même délai

Esportify+ distingue **participer** à une compétition et **modifier son organisation**. Deux mécanismes les encadrent :

- Le service `TournamentRegistrationService` ferme les **inscriptions et désinscriptions cinq minutes avant le début**.
- `TournamentLifecyclePolicy.IsManagementLocked()` verrouille la **modification et la suppression classiques trois minutes avant le début**.

Ce n'est pas une incohérence : il s'agit de deux décisions différentes. Les joueurs cessent de modifier la liste des participants plus tôt, alors que le responsable dispose d'une courte période supplémentaire pour gérer le tournoi.

**Exemple :** pour un tournoi prévu à 18 h 00, l'inscription est refusée à partir de 17 h 55 ; la gestion classique devient verrouillée à partir de 17 h 57. Ces heures illustrent les seuils : c'est toujours `DateTime.UtcNow` qui sert de référence au serveur.

La méthode `TournamentLifecyclePolicy.CanManage()` vérifie séparément **qui peut gérer** le tournoi. Un `Admin` peut gérer les tournois officiels et communautaires ; un `Player` ne peut gérer que les tournois communautaires dont il est propriétaire. La propriété n'annule pas le verrouillage temporel. Enfin, le statut `IsCompleted` empêche une nouvelle modification métier d'un tournoi terminé.

**Nuance sur la suppression :** une archive terminée ne passe plus par la suppression ordinaire, mais une route **explicite de suppression d'archive** existe (`DELETE .../archive`). Elle impose ses propres contrôles ; l'Admin peut notamment traiter une archive contenant des inscriptions réelles, tandis que les suppressions ordinaires et celles des joueurs restent protégées.

### 2.3 Comment une inscription évite les doublons et les places dépassées

Quand un joueur s'inscrit, `TournamentRegistrationService.RegisterAsync()` ouvre une **transaction PostgreSQL** puis relit le tournoi en verrouillant sa ligne (`SELECT ... FOR UPDATE`). Le service vérifie successivement :

- que le tournoi existe, n'est pas simulé et reste ouvert aux inscriptions ;
- que ce joueur n'est pas déjà inscrit ;
- que le nombre de places occupées, **inscriptions réelles plus participants simulés**, reste inférieur à `MaxPlayers`.

Si une condition échoue, le service renvoie un état précis (`AlreadyRegistered`, `TournamentFull`, `TournamentStarted`, etc.). Dans le cas contraire, il insère l'inscription, sauvegarde et valide la transaction.

Le verrou de base de données a un rôle concret : **deux requêtes simultanées ne doivent pas toutes les deux croire qu'il reste la dernière place**. La désinscription utilise le même principe de relecture et de transaction, avec un contrôle supplémentaire : l'inscription du joueur doit réellement exister.

*Code :* `Services/TournamentRegistrationService.cs` (`RegisterAsync()`, `UnregisterAsync()`, `FindLockedTournamentAsync()`).

### 2.4 Ce qui change dans une simulation rapide

La démonstration rapide est une fonctionnalité distincte d'un tournoi classique. `TournamentsController.CreateQuickDemo()` est réservé à l'administration. Le système prévoit **cinq minutes de préparation** puis **quinze minutes de simulation**.

Deux dates doivent être distinguées : `QuickStartDate` correspond au **lancement réel** de la simulation, tandis que `StartDate` représente, dans ce mode particulier, sa **fin prévue**. Cette convention, propre à l'implémentation, explique pourquoi la politique de gestion consulte `QuickStartDate` pour verrouiller les changements **une minute avant le lancement**.

Un tournoi rapide est simulé et n'accueille pas d'inscriptions réelles. Les résultats de la simulation sont pris en charge par les services dédiés. Une autre route crée une **démonstration immédiate** : elle ne doit pas être confondue avec la démonstration rapide différée.

*Code :* `Controllers/TournamentsController.cs`, `Services/TournamentLifecyclePolicy.cs`, `Services/TournamentSimulationService.cs`.

## 3. Événements : cohérence des catégories, des dates et des participations

### 3.1 Une création conditionnée par le type d'événement

`CommunityEventService.CreateAsync()` ne se contente pas d'enregistrer un formulaire. Il appelle une validation qui contrôle le nom (**3 à 120 caractères**), la description (**10 à 1 000 caractères**), la catégorie et les dates.

Les catégories sont `Classic` et `Charity`. Un événement `Charity` exige une **cause caritative** de 200 caractères maximum et doit être **officiel**. Les événements officiels sont réservés à un `Admin`. Les informations de dons prévues par le modèle correspondent à des **montants fictifs**, et non à un système de paiement réel. Les données simulées ne sont admises que dans les configurations officielles autorisées.

En mode classique, les dates doivent être exprimées en UTC, la fin doit être postérieure au début et la création exige **plus de cinq minutes** avant le démarrage. En mode rapide, le serveur **ignore les dates fournies par le client pour les recalculer** : cinq minutes de préparation puis quinze minutes d'événement. Cela empêche de créer un prétendu événement rapide en lui imposant librement d'autres horaires.

### 3.2 Pourquoi une modification peut être refusée après une création valide

Le contrôleur relit l'événement dans une transaction et vérifie le propriétaire ou le rôle `Admin`, ainsi que son état et le temps restant. La gestion d'un événement classique se verrouille **trois minutes avant son début** ; le mode rapide utilise **une minute**. Un événement terminé ou dont la date de fin est atteinte n'est plus modifiable par la procédure habituelle.

Des règles de cohérence protègent également l'historique :

- le **mode rapide ne peut plus être changé** après la création ;
- passer d'un événement communautaire à officiel, ou inversement, est refusé si des participants réels sont déjà inscrits ;
- une simulation ne peut pas être désactivée une fois qu'une activité simulée a été enregistrée ;
- pour une simulation de dons, l'objectif ne peut pas devenir inférieur aux dons fictifs déjà comptabilisés.

Ces interdictions empêchent une modification tardive de rendre incohérentes les données déjà produites.

*Code :* `Services/CommunityEventService.cs` (`ValidateRequest()`) et `Controllers/CommunityEventsController.cs` (`Update()`, `ValidateEventUpdate()`, `IsEventLocked()`).

### 3.3 La participation n'est pas identique pour tous les événements

Le mécanisme de participation est volontairement séparé du mécanisme de gestion. `CommunityEventParticipationService` accepte les inscriptions réelles **uniquement pour les événements non officiels**. Une tentative de participation réelle à un événement officiel est refusée.

Pour un **événement communautaire classique**, l'inscription et la désinscription ferment **cinq minutes avant son début**. Pour un **événement communautaire rapide**, le service applique une règle différente : la participation reste autorisée **jusqu'à sa date de fin**, sauf si l'événement est déjà marqué terminé.

Le service verrouille la ligne de l'événement dans une transaction, détecte les inscriptions en double et enregistre aussi une **activité de participation** (arrivée ou départ). Ainsi, les changements de participation et leur trace d'activité sont enregistrés de manière cohérente.

*Code :* `Services/CommunityEventParticipationService.cs` (`RegisterAsync()`, `UnregisterAsync()`, `GetParticipationError()`, `IsRegistrationClosed()`).

## 4. Matchs amicaux : la responsabilité du créateur et les places disponibles

Un match amical est créé par un `Player`. Le serveur vérifie le nom (**3 à 100 caractères**), la description (**10 à 1 000 caractères**), le nom du jeu obligatoire, la capacité (**2 à 128**) et un début situé **à plus de cinq minutes**.

La création possède une particularité : `FriendlyMatchRegistrationService.RegisterCreator()` ajoute **automatiquement le créateur parmi les participants** dans le cadre de la transaction de création. Sa place compte donc immédiatement dans la capacité totale.

Quand un autre joueur rejoint le match, `JoinAsync()` verrouille la ligne du match, vérifie que le délai de cinq minutes n'est pas atteint, recherche une éventuelle inscription du même joueur et contrôle la capacité. Ce qui est refusé, c'est **la double inscription d'un même joueur au même match**, et non la création de deux matchs portant le même nom.

Pour quitter le match, `LeaveAsync()` contrôle d'abord la fenêtre temporelle, puis refuse le départ du créateur (`CreatorCannotLeave`). Le créateur reste responsable du match : s'il souhaite l'annuler, il doit passer par la suppression tant que celle-ci est autorisée.

**Exemple :** un match de quatre places comprend déjà son créateur et deux autres joueurs. Une nouvelle inscription peut être acceptée ; la suivante doit être refusée pour capacité atteinte, même si les deux requêtes arrivent presque simultanément.

*Code :* `Controllers/FriendlyMatchesController.cs` et `Services/FriendlyMatchRegistrationService.cs` (`RegisterCreator()`, `JoinAsync()`, `LeaveAsync()`).

## 5. Administration : appliquer les décisions sans perdre la cohérence des comptes

Les opérations de `AdminController` sont protégées par le rôle `Admin`. Une suspension ne vise qu'un compte `Player` : elle positionne son verrouillage Identity à **sept jours** et met à jour son marqueur de sécurité. La modification du marqueur permet d'invalider les sessions selon le contrôle de sécurité Identity, plutôt que de se contenter d'afficher un statut « suspendu ».

La réactivation annule la date de fin du verrouillage et remet à zéro le nombre d'échecs d'authentification. Suspension et réactivation utilisent des **transactions** et des verrous de ligne pour éviter les changements concurrents incohérents.

La suppression d'un utilisateur est encadrée par deux protections différentes : un administrateur ne peut **pas supprimer son propre compte**, et le système évite la suppression du **dernier compte Admin**. Une transaction et un verrou PostgreSQL de coordination sont utilisés afin que deux suppressions administratives simultanées ne contournent pas ces contrôles.

Les notes internes répondent à une logique distincte : accessibles seulement aux administrateurs, elles sont stockées dans **LiteDB**, et non dans la base PostgreSQL principale. Leur création exige un titre et un contenu non vides, limités respectivement à **100** et **5 000 caractères**.

*Code :* `Controllers/AdminController.cs`, `Services/AdminAccountDeletionPolicy.cs`, `Controllers/ProjectNotesController.cs`, `Services/ProjectNotesServices.cs`.

## 6. Pourquoi certaines opérations utilisent des transactions et des quotas

### Les transactions protègent les opérations composées

Une inscription n'est pas une simple écriture isolée : il faut lire l'état, vérifier le nombre de participants et enregistrer une nouvelle ligne. Dans plusieurs services, cette suite se déroule **dans une transaction** avec verrouillage de la ressource concernée. Si une condition échoue, l'ensemble n'est pas validé.

C'est aussi le principe retenu lors de certaines suppressions et modifications administratives. Il répond à un risque concret : entre deux opérations, l'état de la base peut évoluer sous l'effet d'une autre requête.

### Le quota de suppression évite les séries d'effacements

`DeletionQuotaService` limite un `Player` à **trois suppressions réussies par minute** pour les opérations de suppression de tournois et d'événements qui utilisent ce service. Le compteur est partagé entre ces deux catégories de contenus, pour un même joueur. L'Admin en est exempté.

Le serveur ne compte une suppression **qu'après validation effective de la transaction**. Si elle échoue, elle ne consomme pas l'une des trois suppressions autorisées. Le service sérialise également les tentatives concurrentes d'un joueur afin qu'elles ne dépassent pas artificiellement le quota.

La limite est cependant stockée **en mémoire de l'instance applicative**. Elle convient à une exécution locale, mais ne constitue pas un quota distribué persistant entre plusieurs serveurs. Une telle architecture exigerait un stockage partagé.

*Code :* `Services/DeletionQuotaService.cs`, `Controllers/TournamentsController.cs` (`DeleteCoreAsync()`), `Controllers/CommunityEventsController.cs` (`DeleteCoreAsync()`).

## 7. Ce que démontrent ces mécanismes

Le back-end ne décide pas seulement **qui** peut agir. Il vérifie aussi **quand**, **sur quelle ressource**, **dans quel état** et **avec quelles conséquences sur les données existantes**. C'est la combinaison de ces contrôles qui donne leur sens aux règles métier d'Esportify+.

Le schéma `Schema_Regles_Metier_Backend.png` sert de **vue synthétique** ; ce document explique les traitements, les exceptions et leurs raisons. **Le code source reste la référence technique** en cas d'évolution ou de divergence documentaire.

> **Portée de la vérification :** cette explication est fondée sur la lecture du code de l'archive fournie. Elle ne remplace ni l'exécution réelle de l'application ni les tests de non-régression.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
