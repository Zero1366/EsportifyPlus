
using Esportify.Api.Models;

namespace Esportify.Api.Services;

/// <summary>Centralise les règles temporelles et d’autorisation de gestion des tournois.</summary>
public static class TournamentLifecyclePolicy
{
    // Délai historique conservé pour les inscriptions.
    /// <summary>Champ RegistrationLockWindow de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan RegistrationLockWindow =
        TimeSpan.FromMinutes(5);

    // Gestion des tournois classiques.
    /// <summary>Champ NormalManagementLockWindow de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan NormalManagementLockWindow =
        TimeSpan.FromMinutes(3);

    // Gestion des tournois rapides.
    /// <summary>Champ QuickManagementLockWindow de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan QuickManagementLockWindow =
        TimeSpan.FromMinutes(1);

    /// <summary>Contrôle : CanManage (TournamentLifecyclePolicy).</summary>
    /// <param name="tournament">Paramètre tournament de type Tournament.</param>
    /// <param name="userId">Identifiant du compte utilisateur.</param>
    /// <param name="isAdmin">Paramètre isAdmin de type bool.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfNull, IsNullOrWhiteSpace, Equals.</remarks>
    public static bool CanManage(
        Tournament tournament,
        string userId,
        bool isAdmin)
    {
        ArgumentNullException.ThrowIfNull(tournament);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        // L'Admin peut gérer tous les tournois,
        // qu'ils soient officiels ou communautaires.
        if (isAdmin)
        {
            return true;
        }

        // Un Player peut gérer uniquement ses propres
        // tournois communautaires.
        return !tournament.IsOfficial &&
               string.Equals(
                   tournament.AdminId,
                   userId,
                   StringComparison.Ordinal);
    }

    // Verrouillage historique conservé pour les appels existants.
    // Les inscriptions restent indépendantes du délai de gestion.
    /// <summary>Contrôle : IsLocked (TournamentLifecyclePolicy).</summary>
    /// <param name="tournament">Paramètre tournament de type Tournament.</param>
    /// <param name="utcNow">Date et heure UTC utilisées comme référence.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfNull, Add.</remarks>
    public static bool IsLocked(
        Tournament tournament,
        DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(tournament);

        return tournament.IsCompleted ||
               tournament.StartDate <=
                   utcNow.Add(RegistrationLockWindow);
    }

    // Verrouillage réservé aux opérations UPDATE et DELETE.
    /// <summary>Évalue le verrouillage des opérations de gestion selon le mode et les dates du tournoi.</summary>
    /// <param name="tournament">Paramètre tournament de type Tournament.</param>
    /// <param name="utcNow">Date et heure UTC utilisées comme référence.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Appels observés dans la syntaxe : ThrowIfNull, Add.</remarks>
    public static bool IsManagementLocked(
        Tournament tournament,
        DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(tournament);

        if (tournament.IsCompleted)
        {
            return true;
        }

        if (tournament.IsQuickMode)
        {
            // Une simulation rapide doit avoir une véritable
            // date de lancement pour être gérable.
            if (!tournament.IsOfficial ||
                !tournament.IsSimulated ||
                !tournament.QuickStartDate.HasValue)
            {
                return true;
            }

            var quickStart = tournament.QuickStartDate.Value;

            // Aucun changement pendant la simulation.
            // La gestion ferme une minute avant son lancement.
            return quickStart <=
                       utcNow.Add(QuickManagementLockWindow) ||
                   tournament.StartDate <= utcNow;
        }

        // Les tournois classiques se verrouillent
        // trois minutes avant leur début.
        return tournament.StartDate <=
            utcNow.Add(NormalManagementLockWindow);
    }

    /// <summary>Retourne un motif de conflit lorsque la mise à jour est interdite.</summary>
    /// <param name="tournament">Paramètre tournament de type Tournament.</param>
    /// <param name="utcNow">Date et heure UTC utilisées comme référence.</param>
    /// <returns>Résultat de type string?.</returns>
    /// <remarks>Appels observés dans la syntaxe : ThrowIfNull, IsManagementLocked.</remarks>
    public static string? GetUpdateConflict(
        Tournament tournament,
        DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(tournament);

        if (tournament.IsCompleted)
        {
            return "Un tournoi archivé ne peut plus être modifié.";
        }

        if (!IsManagementLocked(tournament, utcNow))
        {
            return null;
        }

        return tournament.IsQuickMode
            ? "La modification du tournoi rapide est indisponible. " +
              "Les actions sont verrouillées une minute avant son lancement."
            : "Les modifications sont verrouillées " +
              "3 minutes avant le début du tournoi.";
    }

    /// <summary>Retourne un motif de conflit lorsque la suppression est interdite.</summary>
    /// <param name="tournament">Paramètre tournament de type Tournament.</param>
    /// <param name="utcNow">Date et heure UTC utilisées comme référence.</param>
    /// <returns>Résultat de type string?.</returns>
    /// <remarks>Appels observés dans la syntaxe : ThrowIfNull, IsManagementLocked.</remarks>
    public static string? GetDeleteConflict(
        Tournament tournament,
        DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(tournament);

        if (tournament.IsCompleted)
        {
            return "Un tournoi archivé ne peut pas être supprimé.";
        }

        if (!IsManagementLocked(tournament, utcNow))
        {
            return null;
        }

        return tournament.IsQuickMode
            ? "La suppression du tournoi rapide est indisponible. " +
              "Les actions sont verrouillées une minute avant son lancement."
            : "La suppression est verrouillée " +
              "3 minutes avant le début du tournoi.";
    }

    /// <summary>Vérifie les conditions temporelles et métier requises pour clôturer un tournoi.</summary>
    /// <param name="tournament">Paramètre tournament de type Tournament.</param>
    /// <param name="utcNow">Date et heure UTC utilisées comme référence.</param>
    /// <returns>Résultat de type string?.</returns>
    /// <remarks>Appels observés dans la syntaxe : ThrowIfNull.</remarks>
    public static string? GetCompletionError(
        Tournament tournament,
        DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(tournament);

        if (tournament.IsSimulated)
        {
            return "Le résultat de ce tournoi est généré " +
                   "automatiquement par Esportify+.";
        }

        if (tournament.IsCompleted)
        {
            return "Le résultat de ce tournoi a déjà été validé.";
        }

        if (tournament.StartDate > utcNow)
        {
            return "Impossible de valider le résultat " +
                   "avant le début du tournoi.";
        }

        return null;
    }
}
