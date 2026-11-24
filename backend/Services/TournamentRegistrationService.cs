using System.Data;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Services;

public enum RegistrationStatus
{
    Success,
    TournamentNotFound,
    TournamentStarted,
    AlreadyRegistered,
    TournamentFull,
    RegistrationNotFound,
    SimulatedTournament
}

public class TournamentRegistrationService
{
    private static readonly TimeSpan RegistrationLockWindow =
        TimeSpan.FromMinutes(5);

    private readonly AppDbContext _db;

    public TournamentRegistrationService(AppDbContext db)
    {
        _db = db;
    }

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

    private async Task<Tournament?> FindLockedTournamentAsync(
        int tournamentId,
        CancellationToken cancellationToken)
    {
        return await _db.Tournaments
            .FromSqlInterpolated(
                $"SELECT * FROM \"Tournaments\" WHERE \"Id\" = {tournamentId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static bool CanAccessTournament(
        Tournament? tournament,
        string playerId)
    {
        return tournament is not null &&
               (tournament.IsVisible ||
                tournament.AdminId == playerId);
    }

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

    private static bool IsRegistrationClosed(
        Tournament tournament,
        DateTime now)
    {
        return tournament.IsCompleted ||
               tournament.StartDate <= now.Add(RegistrationLockWindow);
    }
}