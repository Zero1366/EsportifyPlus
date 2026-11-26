using System.Security.Claims;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Esportify.Api.Controllers;

/// <summary>Traduit les opérations du service d’inscription en réponses HTTP.</summary>
/// <remarks>Attributs déclarés : ApiController ; Route("api/tournaments/{tournamentId:int}/registrations"). Types de base ou interfaces : ControllerBase.</remarks>
[ApiController]
[Route("api/tournaments/{tournamentId:int}/registrations")]
public class TournamentRegistrationsController : ControllerBase
{
    /// <summary>Constante TournamentNotFoundMessage de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string TournamentNotFoundMessage =
        "Tournoi introuvable.";

    /// <summary>Constante TournamentLockedMessage de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string TournamentLockedMessage =
        "Les inscriptions et désinscriptions sont " +
        "verrouillées 5 minutes avant le début du tournoi.";

    /// <summary>Champ _service de type TournamentRegistrationService.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly TournamentRegistrationService _service;

    /// <summary>Initialise une instance de TournamentRegistrationsController avec les dépendances indiquées par la signature.</summary>
    /// <param name="service">Paramètre service de type TournamentRegistrationService.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public TournamentRegistrationsController(
        TournamentRegistrationService service)
    {
        _service = service;
    }

    /// <summary>Récupère l’identité du joueur et traduit les statuts du service en réponses HTTP, dont 201 en cas de succès.</summary>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : Authorize(Roles = "Player") ; HttpPost ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : GetCurrentPlayerId, IsNullOrWhiteSpace, Unauthorized, RegisterAsync, StatusCode, TournamentNotFound, Conflict, TournamentLocked. Statuts référencés : RegistrationStatus.Success, RegistrationStatus.TournamentNotFound, RegistrationStatus.SimulatedTournament, RegistrationStatus.TournamentStarted, RegistrationStatus.AlreadyRegistered, RegistrationStatus.TournamentFull.</remarks>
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

    /// <summary>Récupère l’identité du joueur et traduit les statuts de désinscription en réponses HTTP, dont 204 en cas de succès.</summary>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : Authorize(Roles = "Player") ; HttpDelete ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : GetCurrentPlayerId, IsNullOrWhiteSpace, Unauthorized, UnregisterAsync, NoContent, TournamentNotFound, Conflict, TournamentLocked, NotFound. Statuts référencés : RegistrationStatus.Success, RegistrationStatus.TournamentNotFound, RegistrationStatus.SimulatedTournament, RegistrationStatus.TournamentStarted, RegistrationStatus.RegistrationNotFound.</remarks>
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

    /// <summary>Consultation : GetCount (TournamentRegistrationsController).</summary>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Authorize(Roles = "Player,Admin") ; HttpGet("count"). Appels observés dans la syntaxe : TournamentExistsAsync, TournamentNotFound, GetRegistrationCountAsync, Ok.</remarks>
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

    /// <summary>Consultation : GetMine (TournamentRegistrationsController).</summary>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Authorize(Roles = "Player") ; HttpGet("mine"). Appels observés dans la syntaxe : GetCurrentPlayerId, IsNullOrWhiteSpace, Unauthorized, TournamentExistsAsync, TournamentNotFound, GetPlayerTournamentRegistrationAsync, Ok, Empty.</remarks>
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

    /// <summary>Opération : TournamentNotFound (TournamentRegistrationsController).</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : NotFound.</remarks>
    private IActionResult TournamentNotFound()
    {
        return NotFound(new
        {
            Message = TournamentNotFoundMessage
        });
    }

    /// <summary>Opération : TournamentLocked (TournamentRegistrationsController).</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Conflict.</remarks>
    private IActionResult TournamentLocked()
    {
        return Conflict(new
        {
            Message = TournamentLockedMessage
        });
    }

    /// <summary>Consultation : GetCurrentPlayerId (TournamentRegistrationsController).</summary>
    /// <returns>Résultat de type string?.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : FindFirstValue.</remarks>
    private string? GetCurrentPlayerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}