using System.Data;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Services;

/// <summary>Énumération CommunityEventParticipationStatus.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public enum CommunityEventParticipationStatus
{
    /// <summary>Valeur Success de l’énumération CommunityEventParticipationStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    Success,
    /// <summary>Valeur EventNotFound de l’énumération CommunityEventParticipationStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    EventNotFound,
    /// <summary>Valeur ParticipationUnavailable de l’énumération CommunityEventParticipationStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    ParticipationUnavailable,
    /// <summary>Valeur EventStarted de l’énumération CommunityEventParticipationStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    EventStarted,
    /// <summary>Valeur AlreadyRegistered de l’énumération CommunityEventParticipationStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    AlreadyRegistered,
    /// <summary>Valeur RegistrationNotFound de l’énumération CommunityEventParticipationStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    RegistrationNotFound
}

/// <summary>Gère les inscriptions et désinscriptions aux événements communautaires.</summary>
public sealed class CommunityEventParticipationService
{
    /// <summary>Champ RegistrationLockWindow de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan RegistrationLockWindow =
        TimeSpan.FromMinutes(5);

    /// <summary>Champ _db de type AppDbContext.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly AppDbContext _db;

    /// <summary>Initialise une instance de CommunityEventParticipationService avec les dépendances indiquées par la signature.</summary>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public CommunityEventParticipationService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Opération : RegisterAsync (CommunityEventParticipationService).</summary>
    /// <param name="eventId">Identifiant de l’événement.</param>
    /// <param name="playerId">Identifiant du joueur.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;CommunityEventParticipationStatus&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : BeginTransactionAsync, LockEventAsync, CanAccessEvent, GetParticipationError, AnyAsync, Add, SaveChangesAsync, AddParticipationActivity, CommitAsync. Statuts référencés : CommunityEventParticipationStatus.EventNotFound, CommunityEventParticipationStatus.AlreadyRegistered, CommunityEventParticipationStatus.Success.</remarks>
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

    /// <summary>Opération : UnregisterAsync (CommunityEventParticipationService).</summary>
    /// <param name="eventId">Identifiant de l’événement.</param>
    /// <param name="playerId">Identifiant du joueur.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;CommunityEventParticipationStatus&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : BeginTransactionAsync, LockEventAsync, FirstOrDefaultAsync, CanAccessEvent, GetParticipationError, AddParticipationActivity, Remove, SaveChangesAsync, CommitAsync. Statuts référencés : CommunityEventParticipationStatus.EventNotFound, CommunityEventParticipationStatus.RegistrationNotFound, CommunityEventParticipationStatus.Success.</remarks>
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

    /// <summary>Opération : LockEventAsync (CommunityEventParticipationService).</summary>
    /// <param name="eventId">Identifiant de l’événement.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;CommunityEvent?&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : FirstOrDefaultAsync, FromSqlInterpolated.</remarks>
    private async Task<CommunityEvent?> LockEventAsync(
        int eventId,
        CancellationToken cancellationToken)
    {
        return await _db.CommunityEvents
            .FromSqlInterpolated(
                $"SELECT * FROM \"CommunityEvents\" WHERE \"Id\" = {eventId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Contrôle : CanAccessEvent (CommunityEventParticipationService).</summary>
    /// <param name="eventItem">Paramètre eventItem de type CommunityEvent?.</param>
    /// <param name="playerId">Identifiant du joueur.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static bool CanAccessEvent(
        CommunityEvent? eventItem,
        string playerId)
    {
        return eventItem is not null &&
               (eventItem.IsVisible ||
                eventItem.CreatorId == playerId);
    }

    /// <summary>Consultation : GetParticipationError (CommunityEventParticipationService).</summary>
    /// <param name="eventItem">Paramètre eventItem de type CommunityEvent?.</param>
    /// <param name="now">Paramètre now de type DateTime.</param>
    /// <returns>Résultat de type CommunityEventParticipationStatus?.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : IsRegistrationClosed. Statuts référencés : CommunityEventParticipationStatus.EventNotFound, CommunityEventParticipationStatus.ParticipationUnavailable, CommunityEventParticipationStatus.EventStarted.</remarks>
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

    /// <summary>Contrôle : IsRegistrationClosed (CommunityEventParticipationService).</summary>
    /// <param name="eventItem">Paramètre eventItem de type CommunityEvent.</param>
    /// <param name="now">Paramètre now de type DateTime.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Add.</remarks>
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

    /// <summary>Opération : AddParticipationActivity (CommunityEventParticipationService).</summary>
    /// <param name="eventId">Identifiant de l’événement.</param>
    /// <param name="registrationId">Paramètre registrationId de type int.</param>
    /// <param name="isLeaving">Paramètre isLeaving de type bool.</param>
    /// <param name="now">Paramètre now de type DateTime.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Add, GetParticipationSequence.</remarks>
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

    /// <summary>Consultation : GetParticipationSequence (CommunityEventParticipationService).</summary>
    /// <param name="registrationId">Paramètre registrationId de type int.</param>
    /// <param name="isLeaving">Paramètre isLeaving de type bool.</param>
    /// <returns>Résultat de type long.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static long GetParticipationSequence(
        int registrationId,
        bool isLeaving)
    {
        return long.MinValue +
               (2L * registrationId) +
               (isLeaving ? 1L : 0L);
    }
}