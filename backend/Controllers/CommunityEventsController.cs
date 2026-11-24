using System.Data;
using System.Security.Claims;
using Npgsql;
using Esportify.Api.Data;
using Esportify.Api.Dtos;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Controllers;

[ApiController]
[Route("api/community-events")]
public class CommunityEventsController : ControllerBase
{
    private const string AdminRole = "Admin";
    private const string EventNotFoundMessage = "Événement introuvable.";
    private const string FictionalContribution = "fictional_contribution";
    private static readonly TimeSpan ClassicManagementLock = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan QuickManagementLock = TimeSpan.FromMinutes(1);

    private readonly AppDbContext _db;
    private readonly CommunityEventService _eventService;
    private readonly CommunityEventParticipationService _participationService;
    private readonly DeletionQuotaService _deletionQuota;

    public CommunityEventsController(
        AppDbContext db,
        CommunityEventService eventService,
        CommunityEventParticipationService participationService,
        DeletionQuotaService deletionQuota)
    {
        _db = db;
        _eventService = eventService;
        _participationService = participationService;
        _deletionQuota = deletionQuota;
    }

    [HttpGet]
    [Authorize(Roles = "Player,Admin")]
    public async Task<IActionResult> GetAll(
        [FromQuery] string filter = "all",
        [FromQuery] string status = "all")
    {
        var now = DateTime.UtcNow;
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AdminRole);
        var query = _db.CommunityEvents
            .AsNoTracking()
            .Where(eventItem => eventItem.IsVisible || isAdmin || eventItem.CreatorId == userId)
            .Join(
                _db.Users.AsNoTracking(),
                eventItem => eventItem.CreatorId,
                user => user.Id,
                (eventItem, user) => new
                {
                    Event = eventItem,
                    CreatorDisplayName = user.DisplayName
                });

        query = (filter ?? "all").Trim().ToLowerInvariant() switch
        {
            "official" => query.Where(item => item.Event.IsOfficial),
            "community" => query.Where(item => !item.Event.IsOfficial),
            _ => query
        };

        // Filtrage facultatif : compatibilité avec les appels existants
        // (status=all), et séparation entre événements actifs et archives.
        // La date de fin permet l'affichage correct même si le traitement
        // de clôture n'a pas encore actualisé IsCompleted.
        query = (status ?? "all").Trim().ToLowerInvariant() switch
        {
            "active" => query.Where(item =>
                !item.Event.IsCompleted && item.Event.EndDate > now),

            "archive" => query.Where(item =>
                item.Event.IsCompleted || item.Event.EndDate <= now),

            _ => query
        };

        var payload = await query
            .OrderBy(item => item.Event.StartDate)
            .ThenBy(item => item.Event.Id)
            .Select(item => new
            {
                item.Event.Id,
                item.Event.Name,
                item.Event.Description,
                Category = item.Event.Category.ToString(),
                item.Event.StartDate,
                item.Event.EndDate,
                item.Event.IsOfficial,
                item.Event.IsSimulated,
                item.Event.IsQuick,
                item.Event.CharityCause,
                item.Event.DonationGoal,
                item.Event.SimulatedDonations,
                item.Event.SimulatedPlayersCount,
                item.Event.SimulatedGamesCount,
                item.Event.IsCompleted,
                item.Event.IsVisible,
                item.Event.CompletedAt,
                item.CreatorDisplayName,

                ParticipantCount = _db.CommunityEventRegistrations
                    .Count(registration =>
                        registration.CommunityEventId == item.Event.Id),

                SimulatedDonorsCount = _db.CommunityEventActivities
                    .Count(activity =>
                        activity.CommunityEventId == item.Event.Id &&
                        activity.ActivityType == FictionalContribution)
            })
            .ToListAsync();

        return Ok(payload);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Player,Admin")]
    public async Task<IActionResult> GetById(int id)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AdminRole);
        var e = await _db.CommunityEvents
            .AsNoTracking()
            .Where(item => item.Id == id &&
                (item.IsVisible || isAdmin || item.CreatorId == userId))
            .Join(
                _db.Users.AsNoTracking(),
                eventItem => eventItem.CreatorId,
                user => user.Id,
                (eventItem, user) => new
                {
                    Event = eventItem,
                    CreatorDisplayName = user.DisplayName
                })
            .FirstOrDefaultAsync();

        if (e is null)
        {
            return NotFound(new
            {
                Message = "Événement introuvable !"
            });
        }

        var participantCount = await _db.CommunityEventRegistrations
            .AsNoTracking()
            .CountAsync(registration =>
                registration.CommunityEventId == e.Event.Id);

        var donorsCount = await _db.CommunityEventActivities
            .AsNoTracking()
            .CountAsync(activity =>
                activity.CommunityEventId == e.Event.Id &&
                activity.ActivityType == FictionalContribution);

        var recentActivity = await _db.CommunityEventActivities
            .AsNoTracking()
            .Where(activity =>
                activity.CommunityEventId == e.Event.Id)
            .OrderByDescending(activity => activity.OccurredAt)
            .ThenByDescending(activity => activity.SequenceNumber)
            .Take(20)
            .Select(activity => new
            {
                activity.ActivityType,
                activity.Description,
                activity.Amount,
                activity.OccurredAt
            })
            .ToListAsync();

        return Ok(new
        {
            e.Event.Id,
            e.Event.Name,
            e.Event.Description,
            Category = e.Event.Category.ToString(),
            e.Event.StartDate,
            e.Event.EndDate,
            e.Event.IsOfficial,
            e.Event.IsSimulated,
            e.Event.IsQuick,
            e.Event.CharityCause,
            e.Event.DonationGoal,
            e.Event.SimulatedDonations,
            e.Event.SimulatedPlayersCount,
            e.Event.SimulatedGamesCount,
            e.Event.IsCompleted,
            e.Event.IsVisible,
            e.Event.CompletedAt,
            e.CreatorDisplayName,
            ParticipantCount = participantCount,
            SimulatedDonorsCount = donorsCount,
            RecentActivity = recentActivity
        });
    }

    [HttpPost]
    [Authorize(Roles = "Player,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [FromBody] CreateCommunityEventRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        try
        {
            var created = await _eventService.CreateAsync(
                userId,
                request,
                User.IsInRole(AdminRole));

            return CreatedAtAction(
                nameof(GetById),
                new { id = created.Id },
                new
                {
                    created.Id,
                    created.Name,
                    Message = "Événement créé."
                });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                Message = ex.Message
            });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Player,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateCommunityEventRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        await using var transaction = await _db.Database
            .BeginTransactionAsync(
                System.Data.IsolationLevel.ReadCommitted);

        var eventItem = await FindLockedEventAsync(id);

        if (eventItem is null)
        {
            return NotFound(new
            {
                Message = "Événement introuvable !"
            });
        }

        var isAdmin = User.IsInRole(AdminRole);

        var error = ValidateEventUpdate(
            eventItem,
            request,
            userId,
            isAdmin);

        if (error is not null)
        {
            return error;
        }

        // Le mode rapide est fixé à la création et ne peut plus changer.
        if (request.IsQuick.HasValue && request.IsQuick.Value != eventItem.IsQuick)
        {
            return Conflict(new
            {
                Message = "Le mode rapide ne peut pas être modifié après la création de l'événement."
            });
        }

        // Une inscription réelle est liée à un événement communautaire.
        // Ne pas changer son statut si des participants sont déjà inscrits.
        var requestedOfficialStatus = isAdmin && request.IsOfficial;

        if (eventItem.IsOfficial != requestedOfficialStatus)
        {
            var hasRegistrations = await _db.CommunityEventRegistrations
                .AnyAsync(
                    registration => registration.CommunityEventId == id,
                    HttpContext.RequestAborted);

            if (hasRegistrations)
            {
                return Conflict(new
                {
                    Message = "Impossible de changer le statut officiel ou communautaire " +
                              "d'un événement ayant déjà des participants inscrits."
                });
            }
        }

        ApplyEventUpdate(eventItem, request, isAdmin);

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }

    private IActionResult? ValidateEventUpdate(
        CommunityEvent eventItem,
        UpdateCommunityEventRequest request,
        string userId,
        bool isAdmin)
    {
        if (eventItem.CreatorId != userId && !isAdmin)
        {
            return Forbid();
        }

        if (!isAdmin && request.IsOfficial)
        {
            return Forbid();
        }

        // Pour un événement rapide, les dates restent celles calculées
        // par le serveur à la création. Les autres champs sont validés.
        var validationError = CommunityEventService.ValidateRequest(
            request,
            isAdmin,
            allowQuickDates: eventItem.IsQuick,
            isUpdate: true);

        if (validationError is not null)
        {
            return BadRequest(new
            {
                Message = validationError
            });
        }

        if (IsEventLocked(eventItem))
        {
            return Conflict(new
            {
                Message = GetManagementLockMessage(eventItem, "Modification")
            });
        }

        var simulationEnabled =
            isAdmin && request.IsOfficial && request.IsSimulated;

        if (simulationEnabled &&
            request.DonationGoal < eventItem.SimulatedDonations)
        {
            return Conflict(new
            {
                Message = "L'objectif ne peut pas être inférieur au montant fictif déjà collecté."
            });
        }

        if (eventItem.IsSimulated && !simulationEnabled &&
            (eventItem.SimulatedDonations > 0 ||
             eventItem.SimulatedPlayersCount > 0 ||
             eventItem.SimulatedGamesCount > 0))
        {
            return Conflict(new
            {
                Message = "La simulation ne peut pas être désactivée après " +
                          "l'enregistrement de son activité."
            });
        }

        return null;
    }

    private static void ApplyEventUpdate(
        CommunityEvent eventItem,
        UpdateCommunityEventRequest request,
        bool isAdmin)
    {
        var simulationEnabled =
            isAdmin && request.IsOfficial && request.IsSimulated;

        eventItem.Name = request.Name.Trim();
        eventItem.Description = request.Description.Trim();

        Enum.TryParse<CommunityEventCategory>(
            request.Category,
            ignoreCase: true,
            out var category);

        eventItem.Category = category;
        // Les dates d'un événement rapide sont calculées à la création.
        // Modifier son contenu ne doit ni relancer ni prolonger l'événement.
        if (!eventItem.IsQuick)
        {
            eventItem.StartDate = request.StartDate!.Value;
            eventItem.EndDate = request.EndDate!.Value;
        }
        eventItem.IsOfficial = isAdmin && request.IsOfficial;
        eventItem.IsSimulated = simulationEnabled;

        eventItem.CharityCause =
            string.IsNullOrWhiteSpace(request.CharityCause)
                ? null
                : request.CharityCause.Trim();

        eventItem.DonationGoal = simulationEnabled
            ? request.DonationGoal
            : 0;

        if (!simulationEnabled)
        {
            eventItem.SimulatedDonations = 0;
            eventItem.SimulatedPlayersCount = 0;
            eventItem.SimulatedGamesCount = 0;
        }
    }

    // Visibilité indépendante du verrouillage de modification et de l'archivage.
    [HttpPut("{id:int}/visibility")]
    [Authorize(Roles = "Player,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetVisibility(
        int id, [FromBody] EventVisibilityRequest? request)
    {
        if (request?.IsVisible is null)
        {
            return BadRequest(new { Message = "Visibilité invalide." });
        }

        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, HttpContext.RequestAborted);
        var eventItem = await FindLockedEventAsync(id);
        if (eventItem is null)
        {
            return NotFound(new { Message = EventNotFoundMessage });
        }

        if (!CanControlVisibilityOrDelete(eventItem, userId, User.IsInRole(AdminRole)))
        {
            return Forbid();
        }

        eventItem.IsVisible = request.IsVisible.Value;
        await _db.SaveChangesAsync(HttpContext.RequestAborted);
        await transaction.CommitAsync(HttpContext.RequestAborted);
        return Ok(new
        {
            Message = eventItem.IsVisible ? "Événement rendu visible." : "Événement masqué.",
            eventItem.Id,
            eventItem.IsVisible
        });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Player,Admin")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Delete(int id)
        => DeleteCoreAsync(id, archived: false);

    [HttpDelete("{id:int}/archive")]
    [Authorize(Roles = "Player,Admin")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteArchived(int id)
        => DeleteCoreAsync(id, archived: true);

    private async Task<IActionResult> DeleteCoreAsync(int id, bool archived)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var isAdmin = User.IsInRole(AdminRole);
        var cancellationToken = HttpContext.RequestAborted;

        // Une même limite couvre tournois et événements. Le verrou empêche
        // deux suppressions simultanées d'outrepasser le plafond Player.
        await using var quotaLease = await _deletionQuota.AcquireAsync(
            userId, isAdmin, cancellationToken);
        await using var transaction = await _db.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, cancellationToken);
        var eventItem = await FindLockedEventAsync(id);

        if (eventItem is null)
        {
            return NotFound(new { Message = EventNotFoundMessage });
        }

        if (!CanControlVisibilityOrDelete(eventItem, userId, isAdmin))
        {
            return Forbid();
        }

        if (archived)
        {
            if (!eventItem.IsCompleted)
            {
                return Conflict(new { Message = "Cet événement n'est pas encore archivé." });
            }
        }
        else if (IsEventLocked(eventItem))
        {
            return Conflict(new
            {
                Message = GetManagementLockMessage(eventItem, "Suppression")
            });
        }

        // Une archive avec des participants réels ne peut être effacée
        // que par l'Admin. Les enfants EF (activités et inscriptions) sont
        // supprimés en cascade : sauvegarde préalable indispensable.
        var hasRegistrations = await _db.CommunityEventRegistrations
            .AnyAsync(r => r.CommunityEventId == id, cancellationToken);
        if (hasRegistrations && (!archived || !isAdmin))
        {
            return Conflict(new
            {
                Message = "Suppression refusée : cet événement possède des participants réels."
            });
        }

        if (_deletionQuota.TryGetRetryAfter(userId, isAdmin, DateTime.UtcNow,
            out var retryAfterSeconds))
        {
            Response.Headers["Retry-After"] = retryAfterSeconds.ToString();
            return StatusCode(StatusCodes.Status429TooManyRequests, new
            {
                Message = $"Limite de trois suppressions par minute atteinte. Réessayez dans {retryAfterSeconds} seconde(s).",
                RetryAfterSeconds = retryAfterSeconds
            });
        }

        _db.CommunityEvents.Remove(eventItem);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException postgres &&
            postgres.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Conflict(new
            {
                Message = "Cet événement est référencé par d'autres données et ne peut pas être supprimé."
            });
        }

        // Compter seulement après le commit de la suppression.
        _deletionQuota.RecordSuccess(userId, isAdmin, DateTime.UtcNow);
        return NoContent();
    }

    private static bool CanControlVisibilityOrDelete(
        CommunityEvent eventItem, string userId, bool isAdmin)
        => isAdmin || string.Equals(eventItem.CreatorId, userId, StringComparison.Ordinal);

    public sealed class EventVisibilityRequest
    {
        public bool? IsVisible { get; set; }
    }

    [HttpGet("{id:int}/participants")]
    [Authorize(Roles = "Player,Admin")]
    public async Task<IActionResult> GetParticipants(int id)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var isAdmin = User.IsInRole(AdminRole);

        // Vérifier la visibilité et compter dans une seule requête.
        var result = await _db.CommunityEvents
            .AsNoTracking()
            .Where(item => item.Id == id &&
                (item.IsVisible || isAdmin || item.CreatorId == userId))
            .Select(item => new
            {
                EventId = item.Id,
                ParticipantCount = _db.CommunityEventRegistrations
                    .Count(registration =>
                        registration.CommunityEventId == item.Id)
            })
            .FirstOrDefaultAsync(HttpContext.RequestAborted);

        if (result is null)
        {
            return NotFound(new
            {
                Message = EventNotFoundMessage
            });
        }

        return Ok(result);
    }

    [HttpGet("{id:int}/participants/mine")]
    [Authorize(Roles = "Player")]
    public async Task<IActionResult> GetMyParticipation(int id)
    {
        var playerId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(playerId))
        {
            return Unauthorized();
        }

        // Un joueur déjà inscrit peut consulter sa propre participation,
        // même si l'événement a été masqué depuis son inscription.
        var result = await _db.CommunityEvents
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new
            {
                EventId = item.Id,
                CanAccess = item.IsVisible || item.CreatorId == playerId,
                IsRegistered = _db.CommunityEventRegistrations
                    .Any(registration =>
                        registration.CommunityEventId == item.Id &&
                        registration.PlayerId == playerId)
            })
            .Where(item => item.CanAccess || item.IsRegistered)
            .FirstOrDefaultAsync(HttpContext.RequestAborted);

        if (result is null)
        {
            return NotFound(new
            {
                Message = EventNotFoundMessage
            });
        }

        return Ok(new
        {
            result.EventId,
            result.IsRegistered
        });
    }

    [HttpPost("{id:int}/participants")]
    [Authorize(Roles = "Player")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(int id)
    {
        var playerId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(playerId))
        {
            return Unauthorized();
        }

        // Le service vérifie la visibilité sous verrou PostgreSQL.
        var result = await _participationService.RegisterAsync(
            id,
            playerId,
            HttpContext.RequestAborted);

        return result switch
        {
            CommunityEventParticipationStatus.Success =>
                CreatedAtAction(
                    nameof(GetParticipants),
                    new { id },
                    new
                    {
                        Message = "Participation enregistrée."
                    }),

            CommunityEventParticipationStatus.EventNotFound =>
                NotFound(new { Message = EventNotFoundMessage }),

            CommunityEventParticipationStatus.ParticipationUnavailable =>
                Conflict(new
                {
                    Message = "La participation réelle est réservée aux événements communautaires."
                }),

            CommunityEventParticipationStatus.EventStarted =>
                Conflict(new
                {
                    Message = "Les inscriptions à cet événement sont clôturées."
                }),

            CommunityEventParticipationStatus.AlreadyRegistered =>
                Conflict(new
                {
                    Message = "Vous participez déjà à cet événement."
                }),

            _ => Conflict()
        };
    }

    [HttpDelete("{id:int}/participants")]
    [Authorize(Roles = "Player")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unregister(int id)
    {
        var playerId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(playerId))
        {
            return Unauthorized();
        }

        var result = await _participationService.UnregisterAsync(
            id,
            playerId,
            HttpContext.RequestAborted);

        return result switch
        {
            CommunityEventParticipationStatus.Success =>
                NoContent(),

            CommunityEventParticipationStatus.EventNotFound =>
                NotFound(),

            CommunityEventParticipationStatus.RegistrationNotFound =>
                NotFound(new
                {
                    Message = "Aucune participation à retirer."
                }),

            CommunityEventParticipationStatus.ParticipationUnavailable =>
                Conflict(new
                {
                    Message = "La participation réelle est réservée aux événements communautaires."
                }),

            CommunityEventParticipationStatus.EventStarted =>
                Conflict(new
                {
                    Message = "La participation ne peut plus être retirée après le début."
                }),

            _ => Conflict()
        };
    }

    // Le verrou est acquis dans la transaction ouverte par l'appelant.
    private Task<CommunityEvent?> FindLockedEventAsync(int id)
    {
        return _db.CommunityEvents
            .FromSqlInterpolated(
                $"SELECT * FROM \"CommunityEvents\" WHERE \"Id\" = {id} FOR UPDATE")
            .FirstOrDefaultAsync();
    }

    private static bool IsEventLocked(CommunityEvent eventItem)
    {
        var managementLock = eventItem.IsQuick
            ? QuickManagementLock
            : ClassicManagementLock;

        return eventItem.IsCompleted ||
               eventItem.EndDate <= DateTime.UtcNow ||
               eventItem.StartDate <= DateTime.UtcNow.Add(managementLock);
    }

    private static string GetManagementLockMessage(
        CommunityEvent eventItem,
        string operation)
    {
        var minutes = eventItem.IsQuick ? 1 : 3;
        return $"{operation} impossible dans les {minutes} minute(s) " +
               "avant le début, après le démarrage ou après la clôture.";
    }

    private string? GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}