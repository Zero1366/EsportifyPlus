using System.Data;
using System.Security.Claims;
using Esportify.Api.Data;
using Esportify.Api.Dtos;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Controllers;

[ApiController]
[Route("api/friendly-matches")]
public class FriendlyMatchesController : ControllerBase
{
    private static readonly TimeSpan LockWindow =
        TimeSpan.FromMinutes(5);

    private readonly AppDbContext _db;
    private readonly FriendlyMatchRegistrationService
        _registrationService;

    public FriendlyMatchesController(
        AppDbContext db,
        FriendlyMatchRegistrationService registrationService)
    {
        _db = db;
        _registrationService = registrationService;
    }

    [HttpGet]
    [Authorize(Roles = "Player,Admin")]
    public async Task<IActionResult> GetAll(
        CancellationToken cancellationToken)
    {
        var matches = await _db.FriendlyMatches
            .AsNoTracking()
            .OrderBy(match => match.StartDate)
            .ThenBy(match => match.Id)
            .Select(match => new
            {
                match.Id,
                match.Name,
                match.Description,
                match.GameName,
                match.StartDate,
                match.MaxPlayers,
                CreatorName = match.Creator.DisplayName,

                ParticipantCount = _db.FriendlyMatchRegistrations
                    .Count(registration =>
                        registration.FriendlyMatchId == match.Id)
            })
            .ToListAsync(cancellationToken);

        return Ok(matches);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Player,Admin")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var match = await _db.FriendlyMatches
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new
            {
                item.Id,
                item.Name,
                item.Description,
                item.GameName,
                item.StartDate,
                item.MaxPlayers,
                CreatorName = item.Creator.DisplayName,

                ParticipantCount = _db.FriendlyMatchRegistrations
                    .Count(registration =>
                        registration.FriendlyMatchId == item.Id)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (match is null)
        {
            return MatchNotFound();
        }

        return Ok(match);
    }

    [HttpPost]
    [Authorize(Roles = "Player")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [FromBody] CreateFriendlyMatchRequest? request,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateMatchRequest(
            request,
            DateTime.UtcNow);

        if (validationError is not null)
        {
            return BadRequest(new
            {
                Message = validationError
            });
        }

        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        // Validation précédente garantit une requête valide.
        var validRequest = request!;

        var match = new FriendlyMatch
        {
            Name = validRequest.Name.Trim(),
            Description = validRequest.Description.Trim(),
            GameName = validRequest.GameName.Trim(),
            StartDate = validRequest.StartDate,
            MaxPlayers = validRequest.MaxPlayers,
            CreatorId = userId
        };

        _db.FriendlyMatches.Add(match);

        // Le créateur occupe automatiquement
        // la première place disponible.
        _registrationService.RegisterCreator(
            match,
            userId);

        // Match et inscription du créateur sont
        // enregistrés dans la même opération EF Core.
        await _db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = match.Id },
            new
            {
                match.Id,
                match.Name,
                Message =
                    "Match créé. Vous êtes le premier participant."
            });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Player")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] CreateFriendlyMatchRequest? request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var validationError = ValidateMatchRequest(
            request,
            DateTime.UtcNow);

        if (validationError is not null)
        {
            return BadRequest(new
            {
                Message = validationError
            });
        }

        var validRequest = request!;

        await using var transaction = await _db.Database
            .BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        // Le verrou protège la vérification de capacité
        // contre les inscriptions simultanées.
        var match = await FindLockedMatchAsync(
            id,
            cancellationToken);

        if (match is null)
        {
            return MatchNotFound();
        }

        if (match.CreatorId != userId)
        {
            return Forbid();
        }

        // Vérification sur la date déjà enregistrée :
        // impossible de repousser la date d'un match
        // qui se trouve dans les cinq dernières minutes.
        if (IsMatchLocked(match, DateTime.UtcNow))
        {
            return MatchLocked();
        }

        var registeredPlayers =
            await _db.FriendlyMatchRegistrations
                .CountAsync(
                    registration =>
                        registration.FriendlyMatchId == id,
                    cancellationToken);

        if (validRequest.MaxPlayers < registeredPlayers)
        {
            return Conflict(new
            {
                Message =
                    "La capacité ne peut pas être inférieure " +
                    "au nombre de joueurs inscrits."
            });
        }

        // Vérifier à nouveau la date demandée avant
        // d'enregistrer, pour tenir compte du temps écoulé.
        if (validRequest.StartDate <=
            DateTime.UtcNow.Add(LockWindow))
        {
            return Conflict(new
            {
                Message =
                    "Le début du match doit être prévu " +
                    "dans plus de cinq minutes."
            });
        }

        match.Name = validRequest.Name.Trim();
        match.Description = validRequest.Description.Trim();
        match.GameName = validRequest.GameName.Trim();
        match.StartDate = validRequest.StartDate;
        match.MaxPlayers = validRequest.MaxPlayers;

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Player")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        await using var transaction = await _db.Database
            .BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var match = await FindLockedMatchAsync(
            id,
            cancellationToken);

        if (match is null)
        {
            return MatchNotFound();
        }

        if (match.CreatorId != userId)
        {
            return Forbid();
        }

        if (IsMatchLocked(match, DateTime.UtcNow))
        {
            return MatchLocked();
        }

        // La suppression des inscriptions associées
        // repose sur la relation Cascade existante.
        _db.FriendlyMatches.Remove(match);

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return NoContent();
    }

    [HttpPost("{id:int}/join")]
    [Authorize(Roles = "Player")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Join(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var status = await _registrationService.JoinAsync(
            id,
            userId,
            cancellationToken);

        return status switch
        {
            FriendlyRegistrationStatus.Success =>
                StatusCode(201, new
                {
                    Message =
                        "Vous avez rejoint le match amical."
                }),

            FriendlyRegistrationStatus.MatchNotFound =>
                MatchNotFound(),

            FriendlyRegistrationStatus.MatchStarted =>
                MatchLocked(),

            FriendlyRegistrationStatus.AlreadyRegistered =>
                Conflict(new
                {
                    Message =
                        "Vous participez déjà à ce match."
                }),

            FriendlyRegistrationStatus.MatchFull =>
                Conflict(new
                {
                    Message = "Le match est complet."
                }),

            _ => Conflict(new
            {
                Message =
                    "L'inscription à ce match est impossible."
            })
        };
    }

    [HttpDelete("{id:int}/leave")]
    [Authorize(Roles = "Player")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Leave(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var status = await _registrationService.LeaveAsync(
            id,
            userId,
            cancellationToken);

        return status switch
        {
            FriendlyRegistrationStatus.Success =>
                NoContent(),

            FriendlyRegistrationStatus.MatchNotFound =>
                MatchNotFound(),

            FriendlyRegistrationStatus.MatchStarted =>
                MatchLocked(),

            FriendlyRegistrationStatus.RegistrationNotFound =>
                NotFound(new
                {
                    Message =
                        "Vous ne participez pas à ce match."
                }),

            FriendlyRegistrationStatus.CreatorCannotLeave =>
                Conflict(new
                {
                    Message =
                        "Le créateur ne peut pas quitter son match. " +
                        "Il peut le supprimer avant son verrouillage."
                }),

            _ => Conflict(new
            {
                Message =
                    "La désinscription de ce match est impossible."
            })
        };
    }

    [HttpGet("{id:int}/participants/count")]
    [Authorize(Roles = "Player,Admin")]
    public async Task<IActionResult> GetParticipantCount(
        int id,
        CancellationToken cancellationToken)
    {
        var exists = await _registrationService.MatchExistsAsync(
            id,
            cancellationToken);

        if (!exists)
        {
            return MatchNotFound();
        }

        var count = await _registrationService.GetRegistrationCountAsync(
            id,
            cancellationToken);

        return Ok(new
        {
            Count = count
        });
    }

    [HttpGet("{id:int}/participants/mine")]
    [Authorize(Roles = "Player")]
    public async Task<IActionResult> GetMyParticipation(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var exists = await _registrationService.MatchExistsAsync(
            id,
            cancellationToken);

        if (!exists)
        {
            return MatchNotFound();
        }

        var isRegistered = await _registrationService.IsRegisteredAsync(
            id,
            userId,
            cancellationToken);

        return Ok(new
        {
            IsRegistered = isRegistered
        });
    }

    private static string? ValidateMatchRequest(
        CreateFriendlyMatchRequest? request,
        DateTime utcNow)
    {
        if (request is null)
        {
            return "Les informations du match sont obligatoires.";
        }

        if (string.IsNullOrWhiteSpace(request.Name) ||
            request.Name.Trim().Length is < 3 or > 100)
        {
            return "Le nom doit contenir entre 3 et 100 caractères.";
        }

        if (string.IsNullOrWhiteSpace(request.Description) ||
            request.Description.Trim().Length is < 10 or > 1000)
        {
            return "La description doit contenir entre 10 et 1000 caractères.";
        }

        if (string.IsNullOrWhiteSpace(request.GameName) ||
            request.GameName.Trim().Length > 100)
        {
            return "Le nom du jeu est obligatoire et limité à 100 caractères.";
        }

        if (request.MaxPlayers is < 2 or > 128)
        {
            return "Le nombre de joueurs doit être compris entre 2 et 128.";
        }

        if (request.StartDate.Kind != DateTimeKind.Utc)
        {
            return "La date doit être au format UTC.";
        }

        if (request.StartDate <= utcNow.Add(LockWindow))
        {
            return "Le match doit commencer dans plus de cinq minutes.";
        }

        return null;
    }

    private static bool IsMatchLocked(
        FriendlyMatch match,
        DateTime utcNow)
    {
        return match.StartDate <= utcNow.Add(LockWindow);
    }

    private IActionResult MatchLocked()
    {
        return Conflict(new
        {
            Message =
                "Ce match est verrouillé cinq minutes " +
                "avant son début. Aucune modification ou " +
                "inscription n'est encore autorisée."
        });
    }

    private async Task<FriendlyMatch?> FindLockedMatchAsync(
        int id,
        CancellationToken cancellationToken)
    {
        return await _db.FriendlyMatches
            .FromSqlInterpolated(
                $"SELECT * FROM \"FriendlyMatches\" WHERE \"Id\" = {id} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    private IActionResult MatchNotFound()
    {
        return NotFound(new
        {
            Message = "Match amical introuvable."
        });
    }

    private string? GetCurrentUserId()
    {
        return User.FindFirstValue(
            ClaimTypes.NameIdentifier);
    }
}