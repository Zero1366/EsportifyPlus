# Validation de la reproductibilité

- Date : 29/11/2026 01:25:31
- Commit : 964eba0bb243c27f1202707a22785f5fc47d723d
- SDK .NET : 10.0.401

## Contrôles exécutés

| Contrôle | Résultat |
|---|---|
| Clonage Git indépendant | Réussi |
| Restauration NuGet avec cache dédié | Réussie |
| Compilation Release | Réussie |

## Commandes exécutées

```powershell
dotnet restore .\Esportify.Api.slnx --no-cache
dotnet build .\Esportify.Api.slnx -c Release --no-restore
```

## Preuves historiques CI

Execution equivalente non identifiee.


## Limites

Le système et le SDK étaient déjà installés.
Les étapes CI sont des preuves historiques.
Le démarrage sur une nouvelle base PostgreSQL n'a pas été rejoué.
Aucune base existante ni AWS n'ont été modifiés.

[Retour au classeur](../../README.md#documentation)

---

[Index du dossier](README.md) | [Accueil du projet](../../README.md)
