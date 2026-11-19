using System.Security.Claims;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Esportify.Api.Controllers;

[ApiController]
[Route("api/tournaments/{tournamentId:int}/registrations")]
public class TournamentRegistrationsController : ControllerBase
{
    private const string TournamentNotFoundMessage =
        "Tournoi introuvable.";

    private const string TournamentLockedMessage =
        "Les inscriptions et désinscriptions sont " +
        "verrouillées 5 minutes avant le début du tournoi.";

    private readonly TournamentRegistrationService _service;

    public TournamentRegistrationsController(
        TournamentRegistrationService service)
    {
        _service = service;
    }

    [Authorize(Roles = "Player")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
        int tournamentId,
        CancellationToken cancellationToken)
    {
        var playerId = GetCurrentPlayerId();

        if (string.IsNullOrWhiteSpace(playerId))
        {
            return Unauthorized();
        }

        var status = await _service.RegisterAsync(
            tournamentId,
            playerId,
            cancellationToken);

        return status switch
        {
            RegistrationStatus.Success =>
                StatusCode(StatusCodes.Status201Created, new
                {
                    Message = "Inscription au tournoi réussie."
                }),

            RegistrationStatus.TournamentNotFound =>
                TournamentNotFound(),

            RegistrationStatus.SimulatedTournament =>
                Conflict(new
                {
                    Message =
                        "Ce tournoi utilise des participants simulés. " +
                        "Les inscriptions réelles ne sont pas disponibles."
                }),

            RegistrationStatus.TournamentStarted =>
                TournamentLocked(),

            RegistrationStatus.AlreadyRegistered =>
                Conflict(new
                {
                    Message = "Vous êtes déjà inscrit à ce tournoi."
                }),

            RegistrationStatus.TournamentFull =>
                Conflict(new
                {
                    Message = "Le tournoi est complet."
                }),

            _ => Conflict(new
            {
                Message = "L'inscription au tournoi est impossible."
            })
        };
    }

    [Authorize(Roles = "Player")]
    [HttpDelete]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unregister(
        int tournamentId,
        CancellationToken cancellationToken)
    {
        var playerId = GetCurrentPlayerId();

        if (string.IsNullOrWhiteSpace(playerId))
        {
            return Unauthorized();
        }

        var status = await _service.UnregisterAsync(
            tournamentId,
            playerId,
            cancellationToken);

        return status switch
        {
            RegistrationStatus.Success =>
                NoContent(),

            RegistrationStatus.TournamentNotFound =>
                TournamentNotFound(),

            RegistrationStatus.SimulatedTournament =>
                Conflict(new
                {
                    Message =
                        "La désinscription n'est pas disponible " +
                        "pour un tournoi simulé."
                }),

            RegistrationStatus.TournamentStarted =>
                TournamentLocked(),

            RegistrationStatus.RegistrationNotFound =>
                NotFound(new
                {
                    Message = "Aucune inscription trouvée pour ce joueur."
                }),

            _ => Conflict(new
            {
                Message = "La désinscription du tournoi est impossible."
            })
        };
    }

    [Authorize(Roles = "Player,Admin")]
    [HttpGet("count")]
    public async Task<IActionResult> GetCount(
        int tournamentId,
        CancellationToken cancellationToken)
    {
        var exists = await _service.TournamentExistsAsync(
            tournamentId,
            cancellationToken);

        if (!exists)
        {
            return TournamentNotFound();
        }

        var count = await _service.GetRegistrationCountAsync(
            tournamentId,
            cancellationToken);

        return Ok(new
        {
            Count = count
        });
    }

    [Authorize(Roles = "Player")]
    [HttpGet("mine")]
    public async Task<IActionResult> GetMine(
        int tournamentId,
        CancellationToken cancellationToken)
    {
        var playerId = GetCurrentPlayerId();

        if (string.IsNullOrWhiteSpace(playerId))
        {
            return Unauthorized();
        }

        var exists = await _service.TournamentExistsAsync(
            tournamentId,
            cancellationToken);

        if (!exists)
        {
            return TournamentNotFound();
        }

        var registration =
            await _service.GetPlayerTournamentRegistrationAsync(
                tournamentId,
                playerId,
                cancellationToken);

        if (registration is null)
        {
            // Le front-end attend toujours un tableau JSON.
            return Ok(Array.Empty<object>());
        }

        return Ok(new[]
        {
            new
            {
                registration.TournamentId,
                registration.Tournament.Name,
                registration.RegisteredAt
            }
        });
    }

    private IActionResult TournamentNotFound()
    {
        return NotFound(new
        {
            Message = TournamentNotFoundMessage
        });
    }

    private IActionResult TournamentLocked()
    {
        return Conflict(new
        {
            Message = TournamentLockedMessage
        });
    }

    private string? GetCurrentPlayerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}