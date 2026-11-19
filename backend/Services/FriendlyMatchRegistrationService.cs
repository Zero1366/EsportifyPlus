using System.Data;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Services;

public enum FriendlyRegistrationStatus
{
    Success,
    MatchNotFound,
    MatchStarted,
    AlreadyRegistered,
    MatchFull,
    RegistrationNotFound,
    CreatorCannotLeave
}

public class FriendlyMatchRegistrationService
{
    private static readonly TimeSpan RegistrationLockWindow =
        TimeSpan.FromMinutes(5);

    private readonly AppDbContext _db;

    public FriendlyMatchRegistrationService(AppDbContext db)
    {
        _db = db;
    }

    public void RegisterCreator(FriendlyMatch match, string creatorId)
    {
        ArgumentNullException.ThrowIfNull(match);

        if (string.IsNullOrWhiteSpace(creatorId) ||
            !string.Equals(match.CreatorId, creatorId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Le créateur du match est invalide.");
        }

        var now = DateTime.UtcNow;

        if (IsRegistrationClosed(match, now))
        {
            throw new InvalidOperationException(
                "Le match doit commencer dans plus de 5 minutes.");
        }

        if (match.MaxPlayers is < 2 or > 128)
        {
            throw new InvalidOperationException(
                "La capacité du match est invalide.");
        }

        // Le contrôleur enregistre le match et son créateur
        // dans une même transaction.
        var creatorAlreadyTracked = _db.FriendlyMatchRegistrations.Local.Any(
            registration =>
                ReferenceEquals(registration.FriendlyMatch, match) &&
                registration.PlayerId == creatorId);

        if (creatorAlreadyTracked)
        {
            throw new InvalidOperationException(
                "Le créateur est déjà inscrit à ce match.");
        }

        _db.FriendlyMatchRegistrations.Add(
            new FriendlyMatchRegistration
            {
                FriendlyMatch = match,
                PlayerId = creatorId,
                JoinedAt = now
            });
    }

    public async Task<FriendlyRegistrationStatus> JoinAsync(
        int matchId,
        string playerId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        var match = await FindLockedMatchAsync(matchId, cancellationToken);

        if (match is null)
        {
            return FriendlyRegistrationStatus.MatchNotFound;
        }

        var now = DateTime.UtcNow;

        if (IsRegistrationClosed(match, now))
        {
            return FriendlyRegistrationStatus.MatchStarted;
        }

        var alreadyRegistered = await _db.FriendlyMatchRegistrations.AnyAsync(
            registration => registration.FriendlyMatchId == matchId &&
                            registration.PlayerId == playerId,
            cancellationToken);

        if (alreadyRegistered)
        {
            return FriendlyRegistrationStatus.AlreadyRegistered;
        }

        // L'inscription du créateur occupe déjà une place.
        var registeredPlayers = await _db.FriendlyMatchRegistrations.CountAsync(
            registration => registration.FriendlyMatchId == matchId,
            cancellationToken);

        if (registeredPlayers >= match.MaxPlayers)
        {
            return FriendlyRegistrationStatus.MatchFull;
        }

        _db.FriendlyMatchRegistrations.Add(
            new FriendlyMatchRegistration
            {
                FriendlyMatchId = matchId,
                PlayerId = playerId,
                JoinedAt = now
            });

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return FriendlyRegistrationStatus.Success;
    }

    public async Task<FriendlyRegistrationStatus> LeaveAsync(
        int matchId,
        string playerId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        var match = await FindLockedMatchAsync(matchId, cancellationToken);

        if (match is null)
        {
            return FriendlyRegistrationStatus.MatchNotFound;
        }

        var now = DateTime.UtcNow;

        if (IsRegistrationClosed(match, now))
        {
            return FriendlyRegistrationStatus.MatchStarted;
        }

        if (string.Equals(match.CreatorId, playerId, StringComparison.Ordinal))
        {
            return FriendlyRegistrationStatus.CreatorCannotLeave;
        }

        var registration = await _db.FriendlyMatchRegistrations.FirstOrDefaultAsync(
            item => item.FriendlyMatchId == matchId &&
                    item.PlayerId == playerId,
            cancellationToken);

        if (registration is null)
        {
            return FriendlyRegistrationStatus.RegistrationNotFound;
        }

        _db.FriendlyMatchRegistrations.Remove(registration);

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return FriendlyRegistrationStatus.Success;
    }

    public async Task<int> GetRegistrationCountAsync(
        int matchId,
        CancellationToken cancellationToken = default)
    {
        return await _db.FriendlyMatchRegistrations.CountAsync(
            registration => registration.FriendlyMatchId == matchId,
            cancellationToken);
    }

    public async Task<bool> IsRegisteredAsync(
        int matchId,
        string playerId,
        CancellationToken cancellationToken = default)
    {
        return await _db.FriendlyMatchRegistrations.AnyAsync(
            registration => registration.FriendlyMatchId == matchId &&
                            registration.PlayerId == playerId,
            cancellationToken);
    }

    public async Task<List<FriendlyMatchRegistration>> GetPlayerRegistrationsAsync(
        string playerId,
        CancellationToken cancellationToken = default)
    {
        return await _db.FriendlyMatchRegistrations
            .AsNoTracking()
            .Include(registration => registration.FriendlyMatch)
            .Where(registration => registration.PlayerId == playerId)
            .OrderBy(registration => registration.FriendlyMatch.StartDate)
            .ThenBy(registration => registration.FriendlyMatchId)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> MatchExistsAsync(
        int matchId,
        CancellationToken cancellationToken = default)
    {
        return await _db.FriendlyMatches.AnyAsync(
            match => match.Id == matchId,
            cancellationToken);
    }

    private async Task<FriendlyMatch?> FindLockedMatchAsync(
        int matchId,
        CancellationToken cancellationToken)
    {
        return await _db.FriendlyMatches
            .FromSqlInterpolated(
                $"SELECT * FROM \"FriendlyMatches\" WHERE \"Id\" = {matchId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static bool IsRegistrationClosed(FriendlyMatch match, DateTime now)
    {
        return match.StartDate <= now.Add(RegistrationLockWindow);
    }
}