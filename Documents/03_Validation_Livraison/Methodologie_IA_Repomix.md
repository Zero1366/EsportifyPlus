# Méthodologie de développement assisté par IA

[Accueil du projet](../../README.md) | [Sommaire documentaire](../README.md) | [Index de validation](README.md)

## Rôle de Repomix

Repomix regroupe les fichiers sélectionnés du dépôt dans un export structuré (notamment XML). Cela facilite l’analyse des interactions entre contrôleurs, services, modèles et tests. L’export `EsportifyPlus.xml` du 24 novembre 2026 a servi de base à une revue statique des tests ; cette revue ne constitue pas une exécution xUnit.

## Cycle de travail

Code source → export Repomix → analyse assistée → arbitrage du développeur → compilation et tests → traçabilité Git.

L’IA assiste l’analyse, le débogage, la documentation et l’identification de pistes de correction. Le développeur définit les besoins, sélectionne les propositions et contrôle leur conformité. Git ne permet pas à lui seul d’attribuer chaque ligne à un auteur humain ou à une IA.

## Exemples vérifiables

- Analyse statique des tests et distinction entre couverture historique et exécution réelle.
- Confrontation des descriptions techniques aux sources C#.
- Vérification des corrections par compilation, tests xUnit, contrôles PostgreSQL et audits externes.

## Exemples de contrôle du développeur

- Les règles temporelles doivent être confrontées à [TournamentLifecyclePolicy.cs](../../backend/Services/TournamentLifecyclePolicy.cs), plutôt qu’à une réponse générée.
- La fiabilisation de la création des rôles et du scénario P04 est traçable dans les commits `a32e13a` et `f291c08`, puis dans les preuves CI.
- Les statistiques de tests sont lues dans les rapports TRX et Cobertura. Elles ne sont pas déduites du nombre de méthodes C# ou d’un résumé IA.

## Confidentialité et limites

Exclure les secrets, configurations privées, bases locales, journaux sensibles et exports complets de la publication. Vérifier également le contenu avant tout transfert vers un service d’IA. Une proposition de l’IA n’est ni une preuve de fonctionnement ni une certification de sécurité.

[Guide technique Git, GitHub et Repomix](../02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md)

[Historique des tests](../02_Backend/Tests/Resultats_Tests.md)
