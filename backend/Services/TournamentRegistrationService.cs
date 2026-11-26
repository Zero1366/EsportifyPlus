using System.Data;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Services;

/// <summary>Résultats possibles d’une inscription ou désinscription de tournoi.</summary>
public enum RegistrationStatus
{
    /// <summary>Opération réussie.</summary>
    Success,
    /// <summary>Tournoi absent ou inaccessible.</summary>
    TournamentNotFound,
    /// <summary>Inscription fermée selon la fenêtre temporelle ou la clôture.</summary>
    TournamentStarted,
    /// <summary>Le joueur possède déjà une inscription.</summary>
    AlreadyRegistered,
    /// <summary>La capacité est atteinte.</summary>
    TournamentFull,
    /// <summary>Aucune inscription correspondante.</summary>
    RegistrationNotFound,
    /// <summary>Tournoi simulé non ouvert aux inscriptions réelles.</summary>
    SimulatedTournament
}

/// <summary>Gère les inscriptions et désinscriptions réelles aux tournois avec des transactions PostgreSQL.</summary>
public class TournamentRegistrationService
{
    /// <summary>Champ RegistrationLockWindow de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan RegistrationLockWindow =
        TimeSpan.FromMinutes(5);

    /// <summary>Champ _db de type AppDbContext.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly AppDbContext _db;

    /// <summary>Initialise une instance de TournamentRegistrationService avec les dépendances indiquées par la signature.</summary>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public TournamentRegistrationService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Inscrit un joueur après verrouillage du tournoi, contrôle de visibilité, de la fenêtre temporelle, des doublons et de la capacité (joueurs réels et simulés).</summary>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <param name="playerId">Identifiant du joueur.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;RegistrationStatus&gt;.</returns>
    /// <remarks>Appels observés dans la syntaxe : BeginTransactionAsync, FindLockedTournamentAsync, CanAccessTournament, GetRegistrationError, AnyAsync, CountAsync, Add, SaveChangesAsync, CommitAsync. Statuts référencés : RegistrationStatus.TournamentNotFound, RegistrationStatus.AlreadyRegistered, RegistrationStatus.TournamentFull, RegistrationStatus.Success.</remarks>
    public async Task<RegistrationStatus> RegisterAsync(
        int tournamentId,
        string playerId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database
            .BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var tournament = await FindLockedTournamentAsync(
            tournamentId,
            cancellationToken);

        // Contrôler la visibilité après le verrouillage PostgreSQL.
        if (!CanAccessTournament(tournament, playerId))
        {
            return RegistrationStatus.TournamentNotFound;
        }

        var now = DateTime.UtcNow;
        var registrationError = GetRegistrationError(tournament, now);

        if (registrationError is not null)
        {
            return registrationError.Value;
        }

        var alreadyRegistered = await _db.TournamentRegistrations
            .AnyAsync(
                registration =>
                    registration.TournamentId == tournamentId &&
                    registration.PlayerId == playerId,
                cancellationToken);

        if (alreadyRegistered)
        {
            return RegistrationStatus.AlreadyRegistered;
        }

        var registeredPlayers = await _db.TournamentRegistrations
            .CountAsync(
                registration =>
                    registration.TournamentId == tournamentId,
                cancellationToken);

        // Calculer en long pour éviter un dépassement de int.
        var occupiedPlaces =
            (long)registeredPlayers + tournament!.SimulatedPlayersCount;

        if (occupiedPlaces >= tournament.MaxPlayers)
        {
            return RegistrationStatus.TournamentFull;
        }

        _db.TournamentRegistrations.Add(
            new TournamentRegistration
            {
                TournamentId = tournamentId,
                PlayerId = playerId,
                RegisteredAt = now
            });

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return RegistrationStatus.Success;
    }

    /// <summary>Retire une inscription existante ; un joueur déjà inscrit peut quitter un tournoi masqué dans les limites temporelles autorisées.</summary>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <param name="playerId">Identifiant du joueur.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;RegistrationStatus&gt;.</returns>
    /// <remarks>Appels observés dans la syntaxe : BeginTransactionAsync, FindLockedTournamentAsync, FirstOrDefaultAsync, CanAccessTournament, GetRegistrationError, Remove, SaveChangesAsync, CommitAsync. Statuts référencés : RegistrationStatus.TournamentNotFound, RegistrationStatus.RegistrationNotFound, RegistrationStatus.Success.</remarks>
    public async Task<RegistrationStatus> UnregisterAsync(
        int tournamentId,
        string playerId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database
            .BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var tournament = await FindLockedTournamentAsync(
            tournamentId,
            cancellationToken);

        if (tournament is null)
        {
            return RegistrationStatus.TournamentNotFound;
        }

        var registration = await _db.TournamentRegistrations
            .FirstOrDefaultAsync(
                item =>
                    item.TournamentId == tournamentId &&
                    item.PlayerId == playerId,
                cancellationToken);

        // Ne pas divulguer l'état d'un tournoi masqué.
        // Un participant déjà inscrit conserve son droit
        // de désinscription selon les règles temporelles.
        if (!CanAccessTournament(tournament, playerId) &&
            registration is null)
        {
            return RegistrationStatus.TournamentNotFound;
        }

        var now = DateTime.UtcNow;
        var registrationError = GetRegistrationError(tournament, now);

        if (registrationError is not null)
        {
            return registrationError.Value;
        }

        if (registration is null)
        {
            return RegistrationStatus.RegistrationNotFound;
        }

        _db.TournamentRegistrations.Remove(registration);

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return RegistrationStatus.Success;
    }

    /// <summary>Compte les inscriptions réelles au tournoi sans suivi EF Core.</summary>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;int&gt;.</returns>
    /// <remarks>Appels observés dans la syntaxe : CountAsync, AsNoTracking.</remarks>
    public async Task<int> GetRegistrationCountAsync(
        int tournamentId,
        CancellationToken cancellationToken = default)
    {
        return await _db.TournamentRegistrations
            .AsNoTracking()
            .CountAsync(
                registration =>
                    registration.TournamentId == tournamentId,
                cancellationToken);
    }

    /// <summary>Liste les inscriptions du joueur avec leur tournoi, triées par date de début puis identifiant.</summary>
    /// <param name="playerId">Identifiant du joueur.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;List&lt;TournamentRegistration&gt;&gt;.</returns>
    /// <remarks>Appels observés dans la syntaxe : ToListAsync, ThenBy, OrderBy, Where, Include, AsNoTracking.</remarks>
    public async Task<List<TournamentRegistration>>
        GetPlayerRegistrationsAsync(
            string playerId,
            CancellationToken cancellationToken = default)
    {
        return await _db.TournamentRegistrations
            .AsNoTracking()
            .Include(registration => registration.Tournament)
            .Where(registration =>
                registration.PlayerId == playerId)
            .OrderBy(registration =>
                registration.Tournament.StartDate)
            .ThenBy(registration => registration.TournamentId)
            .ToListAsync(cancellationToken);
    }

    /// <summary>Recherche une inscription du joueur au tournoi donné, avec le tournoi associé.</summary>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <param name="playerId">Identifiant du joueur.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;TournamentRegistration?&gt;.</returns>
    /// <remarks>Appels observés dans la syntaxe : FirstOrDefaultAsync, Include, AsNoTracking.</remarks>
    public async Task<TournamentRegistration?>
        GetPlayerTournamentRegistrationAsync(
            int tournamentId,
            string playerId,
            CancellationToken cancellationToken = default)
    {
        return await _db.TournamentRegistrations
            .AsNoTracking()
            .Include(registration => registration.Tournament)
            .FirstOrDefaultAsync(
                registration =>
                    registration.TournamentId == tournamentId &&
                    registration.PlayerId == playerId,
                cancellationToken);
    }

    /// <summary>Vérifie l’existence du tournoi par son identifiant.</summary>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Appels observés dans la syntaxe : AnyAsync, AsNoTracking.</remarks>
    public async Task<bool> TournamentExistsAsync(
        int tournamentId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Tournaments
            .AsNoTracking()
            .AnyAsync(
                tournament => tournament.Id == tournamentId,
                cancellationToken);
    }

    /// <summary>Charge et verrouille la ligne du tournoi par SELECT FOR UPDATE dans la transaction en cours.</summary>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;Tournament?&gt;.</returns>
    /// <remarks>Appels observés dans la syntaxe : FirstOrDefaultAsync, FromSqlInterpolated.</remarks>
    private async Task<Tournament?> FindLockedTournamentAsync(
        int tournamentId,
        CancellationToken cancellationToken)
    {
        return await _db.Tournaments
            .FromSqlInterpolated(
                $"SELECT * FROM \"Tournaments\" WHERE \"Id\" = {tournamentId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Vérifie que le tournoi existe et est visible ou appartient au joueur.</summary>
    /// <param name="tournament">Paramètre tournament de type Tournament?.</param>
    /// <param name="playerId">Identifiant du joueur.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    private static bool CanAccessTournament(
        Tournament? tournament,
        string playerId)
    {
        return tournament is not null &&
               (tournament.IsVisible ||
                tournament.AdminId == playerId);
    }

    /// <summary>Retourne le motif de refus pour un tournoi absent, simulé ou fermé aux inscriptions.</summary>
    /// <param name="tournament">Paramètre tournament de type Tournament?.</param>
    /// <param name="now">Paramètre now de type DateTime.</param>
    /// <returns>Résultat de type RegistrationStatus?.</returns>
    /// <remarks>Appels observés dans la syntaxe : IsRegistrationClosed. Statuts référencés : RegistrationStatus.TournamentNotFound, RegistrationStatus.SimulatedTournament, RegistrationStatus.TournamentStarted.</remarks>
    private static RegistrationStatus? GetRegistrationError(
        Tournament? tournament,
        DateTime now)
    {
        if (tournament is null)
        {
            return RegistrationStatus.TournamentNotFound;
        }

        if (tournament.IsSimulated)
        {
            return RegistrationStatus.SimulatedTournament;
        }

        return IsRegistrationClosed(tournament, now)
            ? RegistrationStatus.TournamentStarted
            : null;
    }

    /// <summary>Ferme les inscriptions lorsque le tournoi est terminé ou débute dans cinq minutes au plus.</summary>
    /// <param name="tournament">Paramètre tournament de type Tournament.</param>
    /// <param name="now">Paramètre now de type DateTime.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Appels observés dans la syntaxe : Add.</remarks>
    private static bool IsRegistrationClosed(
        Tournament tournament,
        DateTime now)
    {
        return tournament.IsCompleted ||
               tournament.StartDate <= now.Add(RegistrationLockWindow);
    }
}