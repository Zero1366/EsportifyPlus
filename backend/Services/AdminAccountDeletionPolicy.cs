namespace Esportify.Api.Services;

/// <summary>Centralise la règle de protection du dernier administrateur.</summary>
public static class AdminAccountDeletionPolicy
{
    /// <summary>Évalue la possibilité de supprimer un administrateur à partir du nombre d’administrateurs.</summary>
    /// <param name="currentAdminCount">Paramètre currentAdminCount de type int.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    public static bool CanDeleteAdmin(int currentAdminCount)
    {
        return currentAdminCount > 1;
    }
}