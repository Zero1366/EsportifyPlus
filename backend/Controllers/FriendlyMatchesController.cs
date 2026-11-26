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

/// <summary>Expose les opérations sur les matchs amicaux et leurs participants.</summary>
/// <remarks>Attributs déclarés : ApiController ; Route("api/friendly-matches"). Types de base ou interfaces : ControllerBase.</remarks>
[ApiController]
[Route("api/friendly-matches")]
public class FriendlyMatchesController : ControllerBase
{
    /// <summary>Champ LockWindow de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan LockWindow =
        TimeSpan.FromMinutes(5);

    /// <summary>Champ _db de type AppDbContext.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly AppDbContext _db;
    /// <summary>Champ _registrationService de type FriendlyMatchRegistrationService.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly FriendlyMatchRegistrationService
        _registrationService;

    /// <summary>Initialise une instance de FriendlyMatchesController avec les dépendances indiquées par la signature.</summary>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <param name="registrationService">Paramètre registrationService de type FriendlyMatchRegistrationService.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public FriendlyMatchesController(
        AppDbContext db,
        FriendlyMatchRegistrationService registrationService)
    {
        _db = db;
        _registrationService = registrationService;
    }

    /// <summary>Liste les matchs par date puis identifiant avec le nom du créateur et le nombre de participants.</summary>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : HttpGet ; Authorize(Roles = "Player,Admin"). Appels observés dans la syntaxe : ToListAsync, Select, ThenBy, OrderBy, AsNoTracking, Count, Ok.</remarks>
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

    /// <summary>Charge les informations du match et son nombre de participants, ou retourne une réponse 404.</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : HttpGet("{id:int}") ; Authorize(Roles = "Player,Admin"). Appels observés dans la syntaxe : FirstOrDefaultAsync, Select, Where, AsNoTracking, Count, MatchNotFound, Ok.</remarks>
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

    /// <summary>Crée un match et inscrit son créateur dans la même sauvegarde EF Core.</summary>
    /// <param name="request">Données de la requête (CreateFriendlyMatchRequest?).</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpPost ; Authorize(Roles = "Player") ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : ValidateMatchRequest, BadRequest, GetCurrentUserId, IsNullOrWhiteSpace, Unauthorized, Trim, Add, RegisterCreator, SaveChangesAsync, CreatedAtAction, nameof.</remarks>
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

    /// <summary>Modifie le match du créateur sous verrou après contrôle temporel et de capacité.</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <param name="request">Données de la requête (CreateFriendlyMatchRequest?).</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpPut("{id:int}") ; Authorize(Roles = "Player") ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : GetCurrentUserId, IsNullOrWhiteSpace, Unauthorized, ValidateMatchRequest, BadRequest, BeginTransactionAsync, FindLockedMatchAsync, MatchNotFound, Forbid, IsMatchLocked, MatchLocked, CountAsync, Conflict, Add.</remarks>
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

    /// <summary>Supprime le match du créateur avant verrouillage et laisse la cascade SQL supprimer ses inscriptions.</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpDelete("{id:int}") ; Authorize(Roles = "Player") ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : GetCurrentUserId, IsNullOrWhiteSpace, Unauthorized, BeginTransactionAsync, FindLockedMatchAsync, MatchNotFound, Forbid, IsMatchLocked, MatchLocked, Remove, SaveChangesAsync, CommitAsync, NoContent.</remarks>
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

    /// <summary>Identifie le joueur, délègue son inscription au service et traduit le statut métier en réponse HTTP.</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : HttpPost("{id:int}/join") ; Authorize(Roles = "Player") ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : GetCurrentUserId, IsNullOrWhiteSpace, Unauthorized, JoinAsync, StatusCode, MatchNotFound, MatchLocked, Conflict. Statuts référencés : FriendlyRegistrationStatus.Success, FriendlyRegistrationStatus.MatchNotFound, FriendlyRegistrationStatus.MatchStarted, FriendlyRegistrationStatus.AlreadyRegistered, FriendlyRegistrationStatus.MatchFull.</remarks>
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

    /// <summary>Identifie le joueur, délègue sa désinscription au service et traduit le statut métier en réponse HTTP.</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : HttpDelete("{id:int}/leave") ; Authorize(Roles = "Player") ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : GetCurrentUserId, IsNullOrWhiteSpace, Unauthorized, LeaveAsync, NoContent, MatchNotFound, MatchLocked, NotFound, Conflict. Statuts référencés : FriendlyRegistrationStatus.Success, FriendlyRegistrationStatus.MatchNotFound, FriendlyRegistrationStatus.MatchStarted, FriendlyRegistrationStatus.RegistrationNotFound, FriendlyRegistrationStatus.CreatorCannotLeave.</remarks>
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

    /// <summary>Vérifie l’existence du match avant de retourner le nombre d’inscriptions.</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : HttpGet("{id:int}/participants/count") ; Authorize(Roles = "Player,Admin"). Appels observés dans la syntaxe : MatchExistsAsync, MatchNotFound, GetRegistrationCountAsync, Ok.</remarks>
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

    /// <summary>Vérifie l’identité du joueur et l’existence du match avant de retourner son état d’inscription.</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : HttpGet("{id:int}/participants/mine") ; Authorize(Roles = "Player"). Appels observés dans la syntaxe : GetCurrentUserId, IsNullOrWhiteSpace, Unauthorized, MatchExistsAsync, MatchNotFound, IsRegisteredAsync, Ok.</remarks>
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

    /// <summary>Valide le nom, la description, le jeu, la capacité et la date UTC du match amical.</summary>
    /// <param name="request">Données de la requête (CreateFriendlyMatchRequest?).</param>
    /// <param name="utcNow">Date et heure UTC utilisées comme référence.</param>
    /// <returns>Résultat de type string?.</returns>
    /// <remarks>Appels observés dans la syntaxe : IsNullOrWhiteSpace, Trim, Add.</remarks>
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

    /// <summary>Vérifie si le début du match est atteint ou se situe dans les cinq prochaines minutes.</summary>
    /// <param name="match">Paramètre match de type FriendlyMatch.</param>
    /// <param name="utcNow">Date et heure UTC utilisées comme référence.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Appels observés dans la syntaxe : Add.</remarks>
    private static bool IsMatchLocked(
        FriendlyMatch match,
        DateTime utcNow)
    {
        return match.StartDate <= utcNow.Add(LockWindow);
    }

    /// <summary>Retourne un conflit HTTP signalant le verrouillage temporel du match.</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Conflict.</remarks>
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

    /// <summary>Charge et verrouille la ligne du match amical par SELECT FOR UPDATE.</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;FriendlyMatch?&gt;.</returns>
    /// <remarks>Appels observés dans la syntaxe : FirstOrDefaultAsync, FromSqlInterpolated.</remarks>
    private async Task<FriendlyMatch?> FindLockedMatchAsync(
        int id,
        CancellationToken cancellationToken)
    {
        return await _db.FriendlyMatches
            .FromSqlInterpolated(
                $"SELECT * FROM \"FriendlyMatches\" WHERE \"Id\" = {id} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Retourne une réponse HTTP 404 pour un match amical introuvable.</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : NotFound.</remarks>
    private IActionResult MatchNotFound()
    {
        return NotFound(new
        {
            Message = "Match amical introuvable."
        });
    }

    /// <summary>Lit l’identifiant du compte courant à partir des claims du principal HTTP.</summary>
    /// <returns>Résultat de type string?.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : FindFirstValue.</remarks>
    private string? GetCurrentUserId()
    {
        return User.FindFirstValue(
            ClaimTypes.NameIdentifier);
    }
}