using System.Data;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Services;

/// <summary>Énumération FriendlyRegistrationStatus.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public enum FriendlyRegistrationStatus
{
    /// <summary>Valeur Success de l’énumération FriendlyRegistrationStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    Success,
    /// <summary>Valeur MatchNotFound de l’énumération FriendlyRegistrationStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    MatchNotFound,
    /// <summary>Valeur MatchStarted de l’énumération FriendlyRegistrationStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    MatchStarted,
    /// <summary>Valeur AlreadyRegistered de l’énumération FriendlyRegistrationStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    AlreadyRegistered,
    /// <summary>Valeur MatchFull de l’énumération FriendlyRegistrationStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    MatchFull,
    /// <summary>Valeur RegistrationNotFound de l’énumération FriendlyRegistrationStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    RegistrationNotFound,
    /// <summary>Valeur CreatorCannotLeave de l’énumération FriendlyRegistrationStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    CreatorCannotLeave
}

/// <summary>Gère les inscriptions et désinscriptions aux matchs amicaux.</summary>
public class FriendlyMatchRegistrationService
{
    /// <summary>Champ RegistrationLockWindow de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan RegistrationLockWindow =
        TimeSpan.FromMinutes(5);

    /// <summary>Champ _db de type AppDbContext.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly AppDbContext _db;

    /// <summary>Initialise une instance de FriendlyMatchRegistrationService avec les dépendances indiquées par la signature.</summary>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public FriendlyMatchRegistrationService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Opération : RegisterCreator (FriendlyMatchRegistrationService).</summary>
    /// <param name="match">Paramètre match de type FriendlyMatch.</param>
    /// <param name="creatorId">Paramètre creatorId de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfNull, IsNullOrWhiteSpace, Equals, IsRegistrationClosed, Any, ReferenceEquals, Add.</remarks>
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

    /// <summary>Opération : JoinAsync (FriendlyMatchRegistrationService).</summary>
    /// <param name="matchId">Identifiant du match.</param>
    /// <param name="playerId">Identifiant du joueur.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;FriendlyRegistrationStatus&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : BeginTransactionAsync, FindLockedMatchAsync, IsRegistrationClosed, AnyAsync, CountAsync, Add, SaveChangesAsync, CommitAsync. Statuts référencés : FriendlyRegistrationStatus.MatchNotFound, FriendlyRegistrationStatus.MatchStarted, FriendlyRegistrationStatus.AlreadyRegistered, FriendlyRegistrationStatus.MatchFull, FriendlyRegistrationStatus.Success.</remarks>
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

    /// <summary>Opération : LeaveAsync (FriendlyMatchRegistrationService).</summary>
    /// <param name="matchId">Identifiant du match.</param>
    /// <param name="playerId">Identifiant du joueur.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;FriendlyRegistrationStatus&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : BeginTransactionAsync, FindLockedMatchAsync, IsRegistrationClosed, Equals, FirstOrDefaultAsync, Remove, SaveChangesAsync, CommitAsync. Statuts référencés : FriendlyRegistrationStatus.MatchNotFound, FriendlyRegistrationStatus.MatchStarted, FriendlyRegistrationStatus.CreatorCannotLeave, FriendlyRegistrationStatus.RegistrationNotFound, FriendlyRegistrationStatus.Success.</remarks>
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

    /// <summary>Consultation : GetRegistrationCountAsync (FriendlyMatchRegistrationService).</summary>
    /// <param name="matchId">Identifiant du match.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;int&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CountAsync.</remarks>
    public async Task<int> GetRegistrationCountAsync(
        int matchId,
        CancellationToken cancellationToken = default)
    {
        return await _db.FriendlyMatchRegistrations.CountAsync(
            registration => registration.FriendlyMatchId == matchId,
            cancellationToken);
    }

    /// <summary>Contrôle : IsRegisteredAsync (FriendlyMatchRegistrationService).</summary>
    /// <param name="matchId">Identifiant du match.</param>
    /// <param name="playerId">Identifiant du joueur.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : AnyAsync.</remarks>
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

    /// <summary>Consultation : GetPlayerRegistrationsAsync (FriendlyMatchRegistrationService).</summary>
    /// <param name="playerId">Identifiant du joueur.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;List&lt;FriendlyMatchRegistration&gt;&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToListAsync, ThenBy, OrderBy, Where, Include, AsNoTracking.</remarks>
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

    /// <summary>Opération : MatchExistsAsync (FriendlyMatchRegistrationService).</summary>
    /// <param name="matchId">Identifiant du match.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : AnyAsync.</remarks>
    public async Task<bool> MatchExistsAsync(
        int matchId,
        CancellationToken cancellationToken = default)
    {
        return await _db.FriendlyMatches.AnyAsync(
            match => match.Id == matchId,
            cancellationToken);
    }

    /// <summary>Recherche : FindLockedMatchAsync (FriendlyMatchRegistrationService).</summary>
    /// <param name="matchId">Identifiant du match.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;FriendlyMatch?&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : FirstOrDefaultAsync, FromSqlInterpolated.</remarks>
    private async Task<FriendlyMatch?> FindLockedMatchAsync(
        int matchId,
        CancellationToken cancellationToken)
    {
        return await _db.FriendlyMatches
            .FromSqlInterpolated(
                $"SELECT * FROM \"FriendlyMatches\" WHERE \"Id\" = {matchId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Contrôle : IsRegistrationClosed (FriendlyMatchRegistrationService).</summary>
    /// <param name="match">Paramètre match de type FriendlyMatch.</param>
    /// <param name="now">Paramètre now de type DateTime.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Add.</remarks>
    private static bool IsRegistrationClosed(FriendlyMatch match, DateTime now)
    {
        return match.StartDate <= now.Add(RegistrationLockWindow);
    }
}