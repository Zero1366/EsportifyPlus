using System.Data;
using System.Security.Claims;
using Esportify.Api.Data;
using Esportify.Api.Dtos;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Esportify.Api.Controllers;

[ApiController]
[Route("api/tournaments")]
public class TournamentsController : ControllerBase
{
    private const string AdminRole = "Admin";
    private const string TournamentRoles = AdminRole + ",Player";

    private const int DefaultPageSize = 50;
    private const int MaximumPageSize = 100;

    // Création classique : maintien du délai historique de cinq minutes.
    private static readonly TimeSpan CreationLockWindow =
        TimeSpan.FromMinutes(5);

    // Modification d'un tournoi classique : délai distinct des inscriptions.
    private static readonly TimeSpan NormalUpdateLockWindow =
        TimeSpan.FromMinutes(3);

    // La démonstration rapide dispose d'une préparation avant simulation.
    private static readonly TimeSpan QuickPreparationDuration =
        TimeSpan.FromMinutes(5);

    private static readonly TimeSpan QuickUpdateLockWindow =
        TimeSpan.FromMinutes(1);

    private readonly AppDbContext _db;

    public TournamentsController(AppDbContext db)
    {
        _db = db;
    }

    [Authorize(Roles = TournamentRoles)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [FromBody] CreateTournamentRequest? request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return InvalidTournamentRequest();
        }

        var name = request.Name?.Trim();
        var description = request.Description?.Trim();

        var validationError = ValidateTournamentFields(
            name,
            description,
            request.MaxPlayers,
            request.StartDate);

        if (validationError is not null)
        {
            return validationError;
        }

        var startDate = request.StartDate.GetValueOrDefault();

        if (startDate <= DateTime.UtcNow.Add(CreationLockWindow))
        {
            return BadRequest(new
            {
                Message =
                    "La date du tournoi doit être prévue " +
                    "dans plus de cinq minutes."
            });
        }

        var creatorId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(creatorId))
        {
            return Unauthorized();
        }

        var isAdmin = User.IsInRole(AdminRole);

        if (request.IsSimulated && !isAdmin)
        {
            return Forbid();
        }

        var tournament = new Tournament
        {
            Name = name!,
            Description = description!,
            StartDate = startDate,
            MaxPlayers = request.MaxPlayers,
            AdminId = creatorId,
            IsOfficial = isAdmin,
            IsSimulated = isAdmin && request.IsSimulated,
            IsQuickMode = false,
            QuickStartDate = null,
            SimulatedPlayersCount = 0,
            IsCompleted = false
        };

        _db.Tournaments.Add(tournament);

        await _db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = tournament.Id },
            new
            {
                Message = isAdmin
                    ? "Tournoi officiel créé avec succès."
                    : "Compétition communautaire créée avec succès.",
                tournament.IsOfficial,
                tournament.Id,
                tournament.IsSimulated,
                tournament.StartDate
            });
    }

    [Authorize(Roles = AdminRole)]
    [HttpPost("demo-immediate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateImmediateDemo(
        [FromServices] TournamentSimulationService simulation,
        CancellationToken cancellationToken)
    {
        var adminId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(adminId))
        {
            return Unauthorized();
        }

        // Route distincte : la règle des cinq minutes de création
        // des tournois ordinaires n'est jamais modifiée.
        // Aucune inscription réelle n'est possible sur une simulation.
        var tournament = new Tournament
        {
            Name = "Tournoi immédiat (démonstration)",
            Description =
                "Tournoi officiel fictif créé pour présenter " +
                "la génération automatique des résultats au jury.",
            StartDate = DateTime.UtcNow,
            MaxPlayers = 16,
            AdminId = adminId,
            IsOfficial = true,
            IsSimulated = true,
            SimulatedPlayersCount = 0,
            IsCompleted = false
        };

        _db.Tournaments.Add(tournament);
        await _db.SaveChangesAsync(cancellationToken);

        // Le service existant verrouille la ligne PostgreSQL,
        // remplit les places fictives, génère les scores et archive.
        var completed = await simulation.CompleteTournamentAsync(
            tournament.Id,
            cancellationToken);

        if (!completed)
        {
            // Le tournoi demeure une simulation non terminée :
            // le service d'arrière-plan peut réessayer sa clôture.
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                Message =
                    "Le tournoi de démonstration a été créé, " +
                    "mais sa clôture immédiate n'a pas abouti. " +
                    "Consultez les tournois et leurs archives avant de réessayer.",
                tournament.Id
            });
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = tournament.Id },
            new
            {
                Message =
                    "Tournoi de démonstration simulé et archivé avec succès.",
                tournament.Id,
                tournament.IsOfficial,
                tournament.IsSimulated,
                IsCompleted = true
            });
    }

    // Pour une démonstration rapide, StartDate reste l'heure de fin.
    // QuickStartDate définit le véritable lancement de la simulation.
    [Authorize(Roles = AdminRole)]
    [HttpPost("demo-quick")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateQuickDemo(
        CancellationToken cancellationToken)
    {
        var adminId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(adminId))
        {
            return Unauthorized();
        }

        var quickStartDate = DateTime.UtcNow.Add(QuickPreparationDuration);
        var completionDate = quickStartDate.Add(
            TournamentSimulationService.QuickDemoDuration);

        var tournament = new Tournament
        {
            Name = "Tournoi rapide (démonstration)",
            Description =
                "Simulation fictive de quinze minutes après préparation. " +
                "Les participants arrivent progressivement ; " +
                "les résultats sont générés à l'échéance.",
            StartDate = completionDate,
            QuickStartDate = quickStartDate,
            IsQuickMode = true,
            MaxPlayers = 16,
            AdminId = adminId,
            IsOfficial = true,
            IsSimulated = true,
            SimulatedPlayersCount = 0,
            IsCompleted = false
        };

        _db.Tournaments.Add(tournament);
        await _db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = tournament.Id },
            new
            {
                Message =
                    "Démonstration rapide créée : préparation de cinq minutes, " +
                    "puis simulation de quinze minutes.",
                tournament.Id,
                tournament.IsOfficial,
                tournament.IsSimulated,
                tournament.IsQuickMode,
                tournament.QuickStartDate,
                tournament.StartDate,
                IsCompleted = false
            });
    }

    [Authorize(Roles = TournamentRoles)]
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? page = null,
        [FromQuery] int? pageSize = null,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AdminRole);

        IQueryable<Tournament> tournamentsQuery = _db.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.IsVisible ||
                isAdmin || tournament.AdminId == currentUserId)
            .OrderBy(tournament => tournament.StartDate)
            .ThenBy(tournament => tournament.Id);

        // Sans paramètres, conserver le tableau complet
        // utilisé par l'interface actuelle.
        if (page.HasValue || pageSize.HasValue)
        {
            var currentPage = page ?? 1;
            var currentPageSize = pageSize ?? DefaultPageSize;

            if (currentPage < 1 ||
                currentPageSize is < 1 or > MaximumPageSize)
            {
                return BadRequest(new
                {
                    Message =
                        "Les paramètres de pagination sont invalides."
                });
            }

            var offset =
                ((long)currentPage - 1) * currentPageSize;

            if (offset > int.MaxValue)
            {
                return BadRequest(new
                {
                    Message =
                        "Le numéro de page demandé est trop élevé."
                });
            }

            tournamentsQuery = tournamentsQuery
                .Skip((int)offset)
                .Take(currentPageSize);
        }

        var tournaments = await tournamentsQuery
            .Select(tournament => new
            {
                tournament.Id,
                tournament.Name,
                tournament.Description,
                tournament.StartDate,
                tournament.MaxPlayers,
                tournament.IsOfficial,
                tournament.IsSimulated,
                tournament.IsQuickMode,
                tournament.QuickStartDate,
                tournament.SimulatedPlayersCount,
                tournament.IsCompleted,
                tournament.IsVisible,
                tournament.TeamOneName,
                tournament.TeamTwoName,
                tournament.TeamOneScore,
                tournament.TeamTwoScore,
                tournament.CompletedAt,
                tournament.MatchDurationMinutes,
                tournament.MvpPlayerName,
                tournament.RoundsPlayed
            })
            .ToListAsync(cancellationToken);

        return Ok(tournaments);
    }

    [Authorize(Roles = TournamentRoles)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AdminRole);

        var tournament = await _db.Tournaments
            .AsNoTracking()
            .Where(item => item.Id == id &&
                (item.IsVisible || isAdmin || item.AdminId == currentUserId))
            .Select(item => new
            {
                item.Id,
                item.Name,
                item.Description,
                item.StartDate,
                item.MaxPlayers,
                item.IsOfficial,
                item.IsSimulated,
                item.IsQuickMode,
                item.QuickStartDate,
                item.SimulatedPlayersCount,
                item.IsCompleted,
                item.IsVisible,
                item.TeamOneName,
                item.TeamTwoName,
                item.TeamOneScore,
                item.TeamTwoScore,
                item.CompletedAt,
                item.MatchDurationMinutes,
                item.MvpPlayerName,
                item.RoundsPlayed
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (tournament is null)
        {
            return TournamentNotFound();
        }

        return Ok(tournament);
    }

    [Authorize(Roles = TournamentRoles)]
    [HttpPut("{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateTournamentRequest? request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        if (request is null)
        {
            return InvalidTournamentRequest();
        }

        var name = request.Name?.Trim();
        var description = request.Description?.Trim();

        var validationError = ValidateTournamentFields(
            name,
            description,
            request.MaxPlayers,
            request.StartDate);

        if (validationError is not null)
        {
            return validationError;
        }

        var startDate = request.StartDate.GetValueOrDefault();

        await using var transaction = await _db.Database
            .BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var tournament = await FindLockedTournamentAsync(
            id,
            cancellationToken);

        if (tournament is null)
        {
            return TournamentNotFound();
        }

        if (!TournamentLifecyclePolicy.CanManage(
            tournament,
            userId,
            User.IsInRole(AdminRole)))
        {
            return Forbid();
        }

        // Réutiliser la règle métier corrigée dans Services.
        // Le contrôle porte sur la date déjà enregistrée.
        var updateConflict =
            TournamentLifecyclePolicy.GetUpdateConflict(
                tournament,
                DateTime.UtcNow);

        if (updateConflict is not null)
        {
            return Conflict(new
            {
                Message = updateConflict
            });
        }

        // La date déjà stockée est vérifiée ci-dessus : déplacer la date
        // ne peut donc pas rouvrir un tournoi déjà verrouillé.
        // Dans le formulaire de gestion, StartDate représente le vrai
        // lancement en mode rapide (la fin reste calculée par le serveur).
        DateTime completionDate = startDate;
        if (tournament.IsQuickMode)
        {
            if (!tournament.QuickStartDate.HasValue ||
                !tournament.IsOfficial || !tournament.IsSimulated)
            {
                return Conflict(new
                {
                    Message = "Configuration du tournoi rapide invalide."
                });
            }

            if (startDate <= DateTime.UtcNow.Add(QuickUpdateLockWindow))
            {
                return BadRequest(new
                {
                    Message =
                        "Le lancement du tournoi rapide doit être prévu " +
                        "dans plus d'une minute."
                });
            }

            completionDate = startDate.Add(
                TournamentSimulationService.QuickDemoDuration);
        }
        else if (startDate <= DateTime.UtcNow.Add(NormalUpdateLockWindow))
        {
            return BadRequest(new
            {
                Message =
                    "La nouvelle date de début doit être prévue " +
                    "dans plus de trois minutes."
            });
        }

        var registeredPlayers =
            await _db.TournamentRegistrations
                .CountAsync(
                    registration =>
                        registration.TournamentId == id,
                    cancellationToken);

        var occupiedPlaces =
            (long)registeredPlayers +
            tournament.SimulatedPlayersCount;

        if (request.MaxPlayers < occupiedPlaces)
        {
            return Conflict(new
            {
                Message =
                    "La capacité ne peut pas être inférieure " +
                    "au nombre total de participants."
            });
        }

        tournament.Name = name!;
        tournament.Description = description!;
        tournament.StartDate = completionDate;
        if (tournament.IsQuickMode)
        {
            tournament.QuickStartDate = startDate;
        }
        tournament.MaxPlayers = request.MaxPlayers;

        // Les informations de simulation et les rôles
        // ne sont pas modifiables par cette route.
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Ok(new
        {
            Message = "Tournoi modifié avec succès."
        });
    }

    // Changement de visibilité indépendant des dates de modification.
    // Le tournoi reste en base, y compris lorsqu'il est archivé.
    [Authorize(Roles = TournamentRoles)]
    [HttpPut("{id:int}/visibility")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetVisibility(
        int id,
        [FromBody] TournamentVisibilityRequest? request,
        CancellationToken cancellationToken)
    {
        if (request is null || !request.IsVisible.HasValue)
        {
            return BadRequest(new { Message = "Visibilité invalide." });
        }

        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        await using var transaction = await _db.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        var tournament = await FindLockedTournamentAsync(id, cancellationToken);
        if (tournament is null)
        {
            return TournamentNotFound();
        }

        if (!CanControlVisibilityOrDelete(tournament, userId, User.IsInRole(AdminRole)))
        {
            return Forbid();
        }

        tournament.IsVisible = request.IsVisible.Value;
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Ok(new
        {
            Message = tournament.IsVisible ? "Tournoi rendu visible." : "Tournoi masqué.",
            tournament.Id,
            tournament.IsVisible
        });
    }

    // Suppression des tournois non archivés : règles de délai conservées.
    [Authorize(Roles = TournamentRoles)]
    [HttpDelete("{id:int}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Delete(
        int id,
        [FromServices] DeletionQuotaService deletionQuota,
        CancellationToken cancellationToken)
    {
        return DeleteCoreAsync(id, archived: false, deletionQuota, cancellationToken);
    }

    // Suppression explicite des archives : sans délai pour l'Admin,
    // trois suppressions réussies par minute pour le Player propriétaire.
    [Authorize(Roles = TournamentRoles)]
    [HttpDelete("{id:int}/archive")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteArchived(
        int id,
        [FromServices] DeletionQuotaService deletionQuota,
        CancellationToken cancellationToken)
    {
        return DeleteCoreAsync(id, archived: true, deletionQuota, cancellationToken);
    }

    private async Task<IActionResult> DeleteCoreAsync(
        int id,
        bool archived,
        DeletionQuotaService deletionQuota,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var isAdmin = User.IsInRole(AdminRole);

        // Le verrou utilisateur doit englober le contrôle ET l'enregistrement
        // de la suppression afin de ne pas dépasser le quota en parallèle.
        await using var quotaLease = await deletionQuota.AcquireAsync(
            userId, isAdmin, cancellationToken);

        await using var transaction = await _db.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        var tournament = await FindLockedTournamentAsync(id, cancellationToken);
        if (tournament is null)
        {
            return TournamentNotFound();
        }

        if (!CanControlVisibilityOrDelete(tournament, userId, isAdmin))
        {
            return Forbid();
        }

        if (archived)
        {
            if (!tournament.IsCompleted)
            {
                return Conflict(new
                {
                    Message = "Ce tournoi n'est pas encore archivé."
                });
            }
        }
        else
        {
            var deleteConflict = TournamentLifecyclePolicy.GetDeleteConflict(
                tournament, DateTime.UtcNow);
            if (deleteConflict is not null)
            {
                return Conflict(new { Message = deleteConflict });
            }
        }

        // Ne pas effacer silencieusement les inscriptions réelles.
        var hasRegistrations = await _db.TournamentRegistrations.AnyAsync(
            registration => registration.TournamentId == id,
            cancellationToken);
        // L'Admin peut nettoyer une archive complète, inscriptions incluses.
        // Les tournois actifs et les suppressions Player restent protégés.
        if (hasRegistrations && (!archived || !isAdmin))
        {
            return Conflict(new
            {
                Message = "Suppression refusée : ce tournoi possède des inscriptions réelles."
            });
        }

        if (deletionQuota.TryGetRetryAfter(userId, isAdmin, DateTime.UtcNow,
            out var retryAfterSeconds))
        {
            Response.Headers["Retry-After"] = retryAfterSeconds.ToString();
            return StatusCode(StatusCodes.Status429TooManyRequests, new
            {
                Message = $"Limite de trois suppressions par minute atteinte. Réessayez dans {retryAfterSeconds} seconde(s).",
                RetryAfterSeconds = retryAfterSeconds
            });
        }

        _db.Tournaments.Remove(tournament);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsForeignKeyViolation(exception))
        {
            await transaction.RollbackAsync(cancellationToken);
            return Conflict(new
            {
                Message = "Ce tournoi ne peut pas être supprimé car des données associées le référencent."
            });
        }

        // Seules les suppressions réellement validées sont comptabilisées.
        deletionQuota.RecordSuccess(userId, isAdmin, DateTime.UtcNow);
        return NoContent();
    }

    private static bool CanControlVisibilityOrDelete(
        Tournament tournament, string userId, bool isAdmin)
    {
        return isAdmin || string.Equals(
            tournament.AdminId, userId, StringComparison.Ordinal);
    }

    public sealed class TournamentVisibilityRequest
    {
        public bool? IsVisible { get; set; }
    }

    // Les tournois simulés utilisent le service automatique.
    // Les compétitions classiques conservent cette route.

    [Authorize(Roles = TournamentRoles)]
    [HttpPost("{id:int}/complete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(
        int id,
        [FromBody] CompleteTournamentRequest? request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        if (request is null)
        {
            return BadRequest(new
            {
                Message = "Les résultats du tournoi sont obligatoires."
            });
        }

        var teamOneName = request.TeamOneName?.Trim();
        var teamTwoName = request.TeamTwoName?.Trim();
        var mvpPlayerName = request.MvpPlayerName?.Trim();

        var validationError = ValidateCompletionData(
            request,
            teamOneName,
            teamTwoName,
            mvpPlayerName);

        if (validationError is not null)
        {
            return BadRequest(new
            {
                Message = validationError
            });
        }

        await using var transaction = await _db.Database
            .BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var tournament = await FindLockedTournamentAsync(
            id,
            cancellationToken);

        if (tournament is null)
        {
            return TournamentNotFound();
        }

        if (!TournamentLifecyclePolicy.CanManage(
            tournament,
            userId,
            User.IsInRole(AdminRole)))
        {
            return Forbid();
        }

        var now = DateTime.UtcNow;

        var lifecycleError =
            TournamentLifecyclePolicy.GetCompletionError(
                tournament,
                now);

        if (lifecycleError is not null)
        {
            return Conflict(new
            {
                Message = lifecycleError
            });
        }

        tournament.TeamOneName = teamOneName;
        tournament.TeamTwoName = teamTwoName;

        tournament.TeamOneScore =
            request.TeamOneScore!.Value;

        tournament.TeamTwoScore =
            request.TeamTwoScore!.Value;

        tournament.MatchDurationMinutes =
            request.MatchDurationMinutes;

        tournament.MvpPlayerName =
            mvpPlayerName;

        tournament.RoundsPlayed =
            request.RoundsPlayed;

        tournament.CompletedAt = now;
        tournament.IsCompleted = true;

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Ok(new
        {
            Message =
                "Résultat validé. Le tournoi est désormais archivé.",
            tournament.Id,
            tournament.IsCompleted,
            tournament.CompletedAt
        });
    }

    private static string? ValidateCompletionData(
        CompleteTournamentRequest request,
        string? teamOneName,
        string? teamTwoName,
        string? mvpPlayerName)
    {
        return ValidateTeamNames(teamOneName, teamTwoName)
            ?? ValidateTeamScores(request)
            ?? ValidateMatchStatistics(request, mvpPlayerName);
    }

    private static string? ValidateTeamNames(
        string? teamOneName,
        string? teamTwoName)
    {
        if (string.IsNullOrWhiteSpace(teamOneName) ||
            teamOneName.Length > 100 ||
            string.IsNullOrWhiteSpace(teamTwoName) ||
            teamTwoName.Length > 100)
        {
            return
                "Les noms des deux équipes sont obligatoires " +
                "et limités à 100 caractères.";
        }

        if (string.Equals(
            teamOneName,
            teamTwoName,
            StringComparison.OrdinalIgnoreCase))
        {
            return "Les deux équipes doivent être différentes.";
        }

        return null;
    }

    private static string? ValidateTeamScores(
        CompleteTournamentRequest request)
    {
        if (!request.TeamOneScore.HasValue ||
            !request.TeamTwoScore.HasValue ||
            request.TeamOneScore.Value < 0 ||
            request.TeamTwoScore.Value < 0)
        {
            return
                "Les deux scores doivent être des nombres " +
                "positifs ou nuls.";
        }

        return null;
    }

    private static string? ValidateMatchStatistics(
        CompleteTournamentRequest request,
        string? mvpPlayerName)
    {
        if (request.MatchDurationMinutes.HasValue &&
            (request.MatchDurationMinutes.Value < 1 ||
             request.MatchDurationMinutes.Value > 1440))
        {
            return
                "La durée doit être comprise entre " +
                "1 et 1440 minutes.";
        }

        if (mvpPlayerName is not null &&
            (mvpPlayerName.Length == 0 ||
             mvpPlayerName.Length > 100))
        {
            return
                "Le nom du MVP doit contenir " +
                "entre 1 et 100 caractères.";
        }

        if (request.RoundsPlayed.HasValue &&
            (request.RoundsPlayed.Value < 1 ||
             request.RoundsPlayed.Value > 1000))
        {
            return
                "Le nombre de manches doit être " +
                "compris entre 1 et 1000.";
        }

        return null;
    }

    private IActionResult? ValidateTournamentFields(
        string? name,
        string? description,
        int maxPlayers,
        DateTime? startDate)
    {
        if (!IsValidTournamentText(name, description))
        {
            return InvalidTournamentRequest();
        }

        if (!IsValidCapacity(maxPlayers))
        {
            return InvalidCapacity();
        }

        if (!startDate.HasValue ||
            startDate.Value.Kind != DateTimeKind.Utc)
        {
            return InvalidDate();
        }

        return null;
    }

    private static bool IsValidTournamentText(
        string? name,
        string? description)
    {
        return !string.IsNullOrWhiteSpace(name) &&
               name.Length is >= 3 and <= 100 &&
               !string.IsNullOrWhiteSpace(description) &&
               description.Length is >= 10 and <= 1000;
    }

    private static bool IsValidCapacity(int capacity)
    {
        return capacity is >= 2 and <= 128;
    }

    private static bool IsForeignKeyViolation(
        DbUpdateException exception)
    {
        return exception.InnerException is PostgresException postgres &&
               postgres.SqlState ==
                   PostgresErrorCodes.ForeignKeyViolation;
    }

    private async Task<Tournament?> FindLockedTournamentAsync(
        int id,
        CancellationToken cancellationToken)
    {
        return await _db.Tournaments
            .FromSqlInterpolated(
                $"SELECT * FROM \"Tournaments\" WHERE \"Id\" = {id} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    private IActionResult TournamentNotFound()
    {
        return NotFound(new
        {
            Message = "Tournoi introuvable."
        });
    }

    private IActionResult InvalidTournamentRequest()
    {
        return BadRequest(new
        {
            Message = "Le nom ou la description est invalide."
        });
    }

    private IActionResult InvalidCapacity()
    {
        return BadRequest(new
        {
            Message =
                "Le nombre de joueurs doit être compris " +
                "entre 2 et 128."
        });
    }

    private IActionResult InvalidDate()
    {
        return BadRequest(new
        {
            Message = "Une date UTC valide est obligatoire."
        });
    }

    private string? GetCurrentUserId()
    {
        return User.FindFirstValue(
            ClaimTypes.NameIdentifier);
    }
}