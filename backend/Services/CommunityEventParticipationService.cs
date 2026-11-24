using System.Data;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Services;

public enum CommunityEventParticipationStatus
{
    Success,
    EventNotFound,
    ParticipationUnavailable,
    EventStarted,
    AlreadyRegistered,
    RegistrationNotFound
}

public sealed class CommunityEventParticipationService
{
    private static readonly TimeSpan RegistrationLockWindow =
        TimeSpan.FromMinutes(5);

    private readonly AppDbContext _db;

    public CommunityEventParticipationService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<CommunityEventParticipationStatus> RegisterAsync(
        int eventId,
        string playerId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database
            .BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var eventItem = await LockEventAsync(
            eventId,
            cancellationToken);

        // Vérifier la visibilité après le verrouillage PostgreSQL.
        if (!CanAccessEvent(eventItem, playerId))
        {
            return CommunityEventParticipationStatus.EventNotFound;
        }

        var now = DateTime.UtcNow;
        var availability = GetParticipationError(eventItem, now);

        if (availability.HasValue)
        {
            return availability.Value;
        }

        var alreadyRegistered = await _db.CommunityEventRegistrations
            .AnyAsync(
                registration =>
                    registration.CommunityEventId == eventId &&
                    registration.PlayerId == playerId,
                cancellationToken);

        if (alreadyRegistered)
        {
            return CommunityEventParticipationStatus.AlreadyRegistered;
        }

        var registration = new CommunityEventRegistration
        {
            CommunityEventId = eventId,
            PlayerId = playerId,
            RegisteredAt = now
        };

        _db.CommunityEventRegistrations.Add(registration);

        // Le premier enregistrement fournit l'identifiant utilisé
        // pour attribuer un numéro de séquence unique à l'activité.
        await _db.SaveChangesAsync(cancellationToken);

        AddParticipationActivity(eventId, registration.Id, false, now);

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return CommunityEventParticipationStatus.Success;
    }

    public async Task<CommunityEventParticipationStatus> UnregisterAsync(
        int eventId,
        string playerId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database
            .BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var eventItem = await LockEventAsync(
            eventId,
            cancellationToken);

        if (eventItem is null)
        {
            return CommunityEventParticipationStatus.EventNotFound;
        }

        var registration = await _db.CommunityEventRegistrations
            .FirstOrDefaultAsync(
                item =>
                    item.CommunityEventId == eventId &&
                    item.PlayerId == playerId,
                cancellationToken);

        // Un participant déjà inscrit conserve son droit
        // de désinscription selon les règles métier existantes.
        // Un joueur non autorisé ne doit pas connaître
        // l'état d'un événement masqué.
        if (!CanAccessEvent(eventItem, playerId) &&
            registration is null)
        {
            return CommunityEventParticipationStatus.EventNotFound;
        }

        var now = DateTime.UtcNow;
        var availability = GetParticipationError(eventItem, now);

        if (availability.HasValue)
        {
            return availability.Value;
        }

        if (registration is null)
        {
            return CommunityEventParticipationStatus.RegistrationNotFound;
        }

        AddParticipationActivity(eventId, registration.Id, true, now);

        _db.CommunityEventRegistrations.Remove(registration);

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return CommunityEventParticipationStatus.Success;
    }

    private async Task<CommunityEvent?> LockEventAsync(
        int eventId,
        CancellationToken cancellationToken)
    {
        return await _db.CommunityEvents
            .FromSqlInterpolated(
                $"SELECT * FROM \"CommunityEvents\" WHERE \"Id\" = {eventId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static bool CanAccessEvent(
        CommunityEvent? eventItem,
        string playerId)
    {
        return eventItem is not null &&
               (eventItem.IsVisible ||
                eventItem.CreatorId == playerId);
    }

    private static CommunityEventParticipationStatus? GetParticipationError(
        CommunityEvent? eventItem,
        DateTime now)
    {
        if (eventItem is null)
        {
            return CommunityEventParticipationStatus.EventNotFound;
        }

        if (eventItem.IsOfficial)
        {
            return CommunityEventParticipationStatus.ParticipationUnavailable;
        }

        if (IsRegistrationClosed(eventItem, now))
        {
            return CommunityEventParticipationStatus.EventStarted;
        }

        return null;
    }

    private static bool IsRegistrationClosed(
        CommunityEvent eventItem,
        DateTime now)
    {
        if (eventItem.IsCompleted)
        {
            return true;
        }

        if (eventItem.IsQuick)
        {
            // Les événements rapides acceptent les inscriptions
            // jusqu'à leur date de fin.
            return eventItem.EndDate <= now;
        }

        return eventItem.StartDate <= now.Add(RegistrationLockWindow);
    }

    private void AddParticipationActivity(
        int eventId,
        int registrationId,
        bool isLeaving,
        DateTime now)
    {
        _db.CommunityEventActivities.Add(new CommunityEventActivity
        {
            CommunityEventId = eventId,
            SequenceNumber = GetParticipationSequence(
                registrationId,
                isLeaving),
            ActivityType = isLeaving
                ? "participant_left"
                : "participant_joined",
            Description = isLeaving
                ? "Un joueur a quitté l'événement communautaire."
                : "Un joueur a rejoint l'événement communautaire.",
            Amount = 0,
            OccurredAt = now
        });
    }

    private static long GetParticipationSequence(
        int registrationId,
        bool isLeaving)
    {
        return long.MinValue +
               (2L * registrationId) +
               (isLeaving ? 1L : 0L);
    }
}