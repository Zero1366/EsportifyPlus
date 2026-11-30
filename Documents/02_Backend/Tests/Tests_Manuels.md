# Tests manuels — Esportify+

**Auteur :** DENAES Cyril\
**Projet :** Esportify+\
**Périmètre :** parcours utilisateurs, sécurité fonctionnelle et persistance

## 1. Objectif

Les tests manuels permettent de contrôler le fonctionnement de l'application dans des conditions proches de son utilisation réelle. Ils complètent les tests automatisés, notamment pour les interactions avec l'interface et les contrôles dans le navigateur.

## 2. Conditions d'exécution

Utiliser la version finale d'Esportify+, un navigateur web, une base de données de test et des comptes distincts disposant des rôles Player et Admin. Effectuer également les contrôles en tant que visiteur non connecté. Ne pas utiliser de données personnelles réelles dans les preuves.

## 3. Scénarios de validation

Les résultats ci-dessous sont les résultats **attendus**, et non une déclaration de réussite de la campagne finale.

| Référence | Action                                                                                            | Résultat attendu                                                                          |
| --------- | ------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------- |
| M01       | Ouvrir l'accueil sans connexion.                                                                  | Les pages publiques sont accessibles ; les fonctionnalités privées restent protégées.     |
| M02       | Créer un compte avec des informations valides.                                                    | Le processus d'inscription et de confirmation fonctionne conformément à la configuration. |
| M03       | Se connecter avec un compte valide puis se déconnecter.                                           | La session est ouverte puis fermée correctement.                                          |
| M04       | Saisir des identifiants incorrects.                                                               | L'accès est refusé et un message approprié est affiché.                                   |
| M05       | Accéder directement à l'administration avec un compte Player.                                     | L'accès est refusé côté serveur.                                                          |
| M06       | Accéder à l'administration avec un compte Admin.                                                  | Les fonctionnalités autorisées sont accessibles.                                          |
| M07       | Créer puis modifier une compétition éligible.                                                     | Les données valides sont enregistrées et affichées.                                       |
| M08       | Supprimer une compétition non commencée et autorisée.                                             | La suppression respecte les règles métier.                                                |
| M09       | S'inscrire deux fois au même tournoi.                                                             | La seconde inscription est refusée.                                                       |
| M10       | Tenter de rejoindre un tournoi complet ou fermé.                                                  | L'inscription est refusée.                                                                |
| M11       | Se désinscrire lorsque les règles le permettent.                                                  | La participation est retirée et les places sont mises à jour.                             |
| M12       | Contrôler la clôture d'un tournoi ou événement.                                                   | L'état évolue conformément aux règles du cycle de vie.                                    |
| M13       | Rejoindre puis quitter un événement communautaire.                                                | La participation est enregistrée puis retirée selon les règles métier.                    |
| M14       | Demander une réinitialisation du mot de passe.                                                    | Le parcours fonctionne avec un lien valide ; un lien invalide ou expiré est refusé.       |
| M15       | Redémarrer l'application avec le stockage persistant configuré.                                   | Les données attendues sont conservées.                                                    |
| M16       | Utiliser l'application sur ordinateur et mobile, puis au clavier.                                 | Les interfaces restent utilisables et les contrôles d'accessibilité fonctionnent.         |
| M17       | Utiliser les options de lecture et de contraste.                                                  | Les réglages sont appliqués conformément au comportement prévu.                           |
| M18       | Soumettre une action protégée sans jeton antiforgery valide, lorsque cette protection s'applique. | La requête est refusée.                                                                   |

## 4. Validation et preuves

Lors du contrôle final, reporter les résultats observés (réussi, échoué ou non exécuté) dans `Resultats_Tests.md`. En cas d'anomalie, indiquer le scénario, les étapes de reproduction et le résultat constaté, puis effectuer un nouveau contrôle après correction.

Les captures sont réservées aux parcours significatifs et aux anomalies utiles à la démonstration. Elles sont regroupées dans le répertoire `Preuves`, sans reproduire les captures déjà présentes dans la documentation technique.

---

[Index du dossier](README.md) | [Accueil du projet](../../../README.md)
