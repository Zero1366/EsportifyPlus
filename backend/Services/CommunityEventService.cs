using Esportify.Api.Data;
using Esportify.Api.Dtos;
using Esportify.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Services;

/// <summary>Centralise les opérations métier des événements communautaires.</summary>
public class CommunityEventService
{
    /// <summary>Champ LockWindow de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan LockWindow =
        TimeSpan.FromMinutes(5);

    // Préparation du mode rapide avant le début de l'événement.
    /// <summary>Champ QuickPreparationDuration de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan QuickPreparationDuration =
        TimeSpan.FromMinutes(5);

    // Durée de l'événement rapide après sa préparation.
    /// <summary>Champ QuickEventDuration de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan QuickEventDuration =
        TimeSpan.FromMinutes(15);

    /// <summary>Champ _db de type AppDbContext.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly AppDbContext _db;

    /// <summary>Initialise une instance de CommunityEventService avec les dépendances indiquées par la signature.</summary>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public CommunityEventService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Consultation : GetVisibleEventsAsync (CommunityEventService).</summary>
    /// <param name="filter">Paramètre filter de type string?.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;List&lt;CommunityEvent&gt;&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : AsNoTracking, ToLowerInvariant, Where, ToListAsync, ThenBy, OrderBy.</remarks>
    public async Task<List<CommunityEvent>> GetVisibleEventsAsync(
        string? filter = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.CommunityEvents.AsNoTracking();

        query = filter?.Trim().ToLowerInvariant() switch
        {
            "official" => query.Where(item => item.IsOfficial),
            "community" => query.Where(item => !item.IsOfficial),
            _ => query
        };

        return await query
            .OrderBy(item => item.StartDate)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    /// <summary>Consultation : GetByIdAsync (CommunityEventService).</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;CommunityEvent?&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : FirstOrDefaultAsync, AsNoTracking.</remarks>
    public async Task<CommunityEvent?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _db.CommunityEvents
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item => item.Id == id,
                cancellationToken);
    }

    /// <summary>Création : CreateAsync (CommunityEventService).</summary>
    /// <param name="creatorId">Paramètre creatorId de type string.</param>
    /// <param name="request">Données de la requête (CreateCommunityEventRequest).</param>
    /// <param name="isAdmin">Paramètre isAdmin de type bool.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;CommunityEvent&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfNull, IsNullOrWhiteSpace, nameof, ValidateRequest, Parse, Add, Trim, SaveChangesAsync.</remarks>
    public async Task<CommunityEvent> CreateAsync(
        string creatorId,
        CreateCommunityEventRequest request,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(creatorId))
        {
            throw new ArgumentException(
                "L'identifiant du créateur est obligatoire.",
                nameof(creatorId));
        }

        // La création rapide utilise des dates calculées sur le serveur.
        // Les autres validations (texte, rôle, catégorie, simulation)
        // restent identiques à celles du mode normal.
        var validationError = ValidateRequest(
            request,
            isAdmin,
            allowQuickDates: request.IsQuick == true);

        if (validationError is not null)
        {
            throw new InvalidOperationException(validationError);
        }

        var category = Enum.Parse<CommunityEventCategory>(
            request.Category,
            ignoreCase: true);

        var isOfficial = isAdmin && request.IsOfficial;
        var isSimulated = isOfficial && request.IsSimulated;

        // En mode normal, ValidateDates a garanti la presence des dates.
        // En mode rapide, les valeurs envoyees par le client sont ignorees.
        var isQuick = request.IsQuick == true;
        var startDate = isQuick
            ? DateTime.UtcNow.Add(QuickPreparationDuration)
            : request.StartDate!.Value;
        var endDate = isQuick
            ? startDate.Add(QuickEventDuration)
            : request.EndDate!.Value;

        var entity = new CommunityEvent
        {
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            Category = category,

            StartDate = startDate,
            EndDate = endDate,
            IsQuick = isQuick,

            IsOfficial = isOfficial,
            IsSimulated = isSimulated,
            CreatorId = creatorId,

            CharityCause = string.IsNullOrWhiteSpace(
                request.CharityCause)
                ? null
                : request.CharityCause.Trim(),

            DonationGoal = isSimulated
                ? request.DonationGoal
                : 0,

            SimulatedDonations = isSimulated
                ? request.SimulatedDonations
                : 0,

            SimulatedPlayersCount = isSimulated
                ? request.SimulatedPlayersCount
                : 0,

            SimulatedGamesCount = isSimulated
                ? request.SimulatedGamesCount
                : 0,

            IsCompleted = false,
            CompletedAt = null
        };

        _db.CommunityEvents.Add(entity);

        await _db.SaveChangesAsync(cancellationToken);

        return entity;
    }

    /// <summary>Validation : ValidateRequest (CommunityEventService).</summary>
    /// <param name="request">Données de la requête (CreateCommunityEventRequest).</param>
    /// <param name="isAdmin">Paramètre isAdmin de type bool.</param>
    /// <param name="allowQuickDates">Paramètre allowQuickDates de type bool.</param>
    /// <param name="isUpdate">Paramètre isUpdate de type bool.</param>
    /// <returns>Résultat de type string?.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfNull, ValidateText, TryParse, IsDefined, ValidateCategory, FromMinutes, ValidateDates, ValidatePermissions, ValidateSimulation.</remarks>
    public static string? ValidateRequest(
        CreateCommunityEventRequest request,
        bool isAdmin,
        bool allowQuickDates = false,
        bool isUpdate = false)
    {
        ArgumentNullException.ThrowIfNull(request);

        var textError = ValidateText(request);

        if (textError is not null)
        {
            return textError;
        }

        if (!Enum.TryParse<CommunityEventCategory>(
                request.Category,
                ignoreCase: true,
                out var category) ||
            !Enum.IsDefined(category))
        {
            return "La catégorie de l'événement est invalide.";
        }

        var categoryError = ValidateCategory(
            request,
            category);

        if (categoryError is not null)
        {
            return categoryError;
        }

        // La création classique exige 5 minutes d'avance.
        // Une modification classique exige 3 minutes d'avance.
        // Les horaires rapides sont gérés par le serveur et inchangés au PUT.
        if (!allowQuickDates)
        {
            var minimumDelay = isUpdate
                ? TimeSpan.FromMinutes(3)
                : LockWindow;

            var dateError = ValidateDates(request, minimumDelay);

            if (dateError is not null)
            {
                return dateError;
            }
        }

        var permissionError = ValidatePermissions(
            request,
            isAdmin);

        if (permissionError is not null)
        {
            return permissionError;
        }

        return ValidateSimulation(request, category);
    }

    /// <summary>Validation : ValidateText (CommunityEventService).</summary>
    /// <param name="request">Données de la requête (CreateCommunityEventRequest).</param>
    /// <returns>Résultat de type string?.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : IsNullOrWhiteSpace, Trim.</remarks>
    private static string? ValidateText(
        CreateCommunityEventRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) ||
            request.Name.Trim().Length is < 3 or > 120)
        {
            return "Le nom de l'événement doit contenir entre 3 et 120 caractères.";
        }

        if (string.IsNullOrWhiteSpace(request.Description) ||
            request.Description.Trim().Length is < 10 or > 1000)
        {
            return "La description doit contenir entre 10 et 1000 caractères.";
        }

        return null;
    }

    /// <summary>Validation : ValidateCategory (CommunityEventService).</summary>
    /// <param name="request">Données de la requête (CreateCommunityEventRequest).</param>
    /// <param name="category">Paramètre category de type CommunityEventCategory.</param>
    /// <returns>Résultat de type string?.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : IsNullOrWhiteSpace, Trim.</remarks>
    private static string? ValidateCategory(
        CreateCommunityEventRequest request,
        CommunityEventCategory category)
    {
        if (category == CommunityEventCategory.Charity)
        {
            if (!request.IsOfficial)
            {
                return "Les événements caritatifs sont réservés aux événements officiels.";
            }

            if (string.IsNullOrWhiteSpace(request.CharityCause))
            {
                return "La cause est obligatoire pour un événement caritatif.";
            }

            if (request.CharityCause.Trim().Length > 200)
            {
                return "La cause caritative ne peut pas dépasser 200 caractères.";
            }

            return null;
        }

        if (!string.IsNullOrWhiteSpace(request.CharityCause))
        {
            return "Une cause caritative ne peut être indiquée que pour un événement caritatif.";
        }

        if (request.DonationGoal != 0)
        {
            return "Un objectif fictif ne peut être défini que pour un événement caritatif.";
        }

        return null;
    }

    /// <summary>Validation : ValidateDates (CommunityEventService).</summary>
    /// <param name="request">Données de la requête (CreateCommunityEventRequest).</param>
    /// <param name="minimumDelay">Paramètre minimumDelay de type TimeSpan.</param>
    /// <returns>Résultat de type string?.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Add.</remarks>
    private static string? ValidateDates(
        CreateCommunityEventRequest request,
        TimeSpan minimumDelay)
    {
        if (!request.StartDate.HasValue || !request.EndDate.HasValue)
        {
            return "Les dates de début et de fin sont obligatoires.";
        }

        var startDate = request.StartDate.Value;
        var endDate = request.EndDate.Value;

        if (startDate.Kind != DateTimeKind.Utc ||
            endDate.Kind != DateTimeKind.Utc)
        {
            return "Les dates doivent être fournies en UTC.";
        }

        if (endDate <= startDate)
        {
            return "La date de fin doit être postérieure à la date de début.";
        }

        var now = DateTime.UtcNow;

        if (startDate <= now)
        {
            return "La date de début de l'événement doit être dans le futur.";
        }

        if (startDate <= now.Add(minimumDelay))
        {
            return $"L'événement doit commencer dans plus de {minimumDelay.TotalMinutes:0} minutes.";
        }

        return null;
    }

    /// <summary>Validation : ValidatePermissions (CommunityEventService).</summary>
    /// <param name="request">Données de la requête (CreateCommunityEventRequest).</param>
    /// <param name="isAdmin">Paramètre isAdmin de type bool.</param>
    /// <returns>Résultat de type string?.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static string? ValidatePermissions(
        CreateCommunityEventRequest request,
        bool isAdmin)
    {
        if (request.IsOfficial && !isAdmin)
        {
            return "Seuls les administrateurs peuvent créer des événements officiels.";
        }

        if (request.IsSimulated && !request.IsOfficial)
        {
            return "La simulation automatique est réservée aux événements officiels.";
        }

        if (!isAdmin &&
            (request.IsSimulated ||
             request.DonationGoal != 0 ||
             request.SimulatedDonations != 0 ||
             request.SimulatedPlayersCount != 0 ||
             request.SimulatedGamesCount != 0))
        {
            return "Les événements communautaires ne peuvent pas contenir de données simulées.";
        }

        return null;
    }

    /// <summary>Validation : ValidateSimulation (CommunityEventService).</summary>
    /// <param name="request">Données de la requête (CreateCommunityEventRequest).</param>
    /// <param name="category">Paramètre category de type CommunityEventCategory.</param>
    /// <returns>Résultat de type string?.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static string? ValidateSimulation(
        CreateCommunityEventRequest request,
        CommunityEventCategory category)
    {
        if (request.DonationGoal is < 0 or > 100000000 ||
            request.SimulatedDonations is < 0 or > 100000000)
        {
            return "Les montants fictifs sont hors des limites autorisées.";
        }

        if (request.SimulatedDonations > request.DonationGoal)
        {
            return "Les contributions fictives ne peuvent pas dépasser l'objectif.";
        }

        if (request.SimulatedPlayersCount < 0 ||
            request.SimulatedGamesCount < 0)
        {
            return "Les compteurs simulés ne peuvent pas être négatifs.";
        }

        if (request.IsSimulated &&
            category == CommunityEventCategory.Charity &&
            request.DonationGoal <= 0)
        {
            return "Un objectif fictif positif est requis pour simuler un événement caritatif.";
        }

        if (!request.IsSimulated &&
            request.DonationGoal > 0)
        {
            return "Un objectif fictif nécessite une simulation active.";
        }

        if (!request.IsSimulated &&
            (request.SimulatedDonations != 0 ||
             request.SimulatedPlayersCount != 0 ||
             request.SimulatedGamesCount != 0))
        {
            return "Les compteurs et montants simulés nécessitent une simulation active.";
        }

        return null;
    }
}