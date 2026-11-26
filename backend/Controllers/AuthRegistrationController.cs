using Esportify.Api.Dtos;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Esportify.Api.Controllers;

/// <summary>Expose la création de compte joueur et le renvoi de confirmation par courriel.</summary>
/// <remarks>Attributs déclarés : ApiController ; Route("api/auth"). Types de base ou interfaces : ControllerBase.</remarks>
[ApiController]
[Route("api/auth")]
#pragma warning disable S6960 // Inscription et confirmation : même processus métier.
public class AuthRegistrationController : ControllerBase
#pragma warning restore S6960
{
    /// <summary>Longueur maximale de l’adresse électronique acceptée : 256 caractères.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 256.</remarks>
    private const int MaximumEmailLength = 256;
    /// <summary>Longueur minimale du pseudonyme accepté : trois caractères.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 3.</remarks>
    private const int MinimumDisplayNameLength = 3;
    /// <summary>Longueur maximale du pseudonyme accepté : 30 caractères.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 30.</remarks>
    private const int MaximumDisplayNameLength = 30;

    /// <summary>Message générique retourné en cas de refus d’inscription.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string InvalidRegistrationMessage =
        "Inscription impossible. Vérifiez les informations fournies.";

    /// <summary>Message uniforme de réception de demande de renvoi de confirmation.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string ResendConfirmationMessage =
        "Si un compte non confirmé correspond à cette adresse, " +
        "un e-mail sera envoyé si le service est configuré.";

    // Journalisation sans données sensibles.
    /// <summary>Champ LogConfirmationEmailFailure de type Action&lt;ILogger, Exception?&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly Action<ILogger, Exception?>
        LogConfirmationEmailFailure =
            LoggerMessage.Define(
                LogLevel.Warning,
                new EventId(1001, "ConfirmationEmailFailure"),
                "Échec du renvoi de confirmation par e-mail.");

    /// <summary>Champ _users de type UserManager&lt;AppUser&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly UserManager<AppUser> _users;
    /// <summary>Champ _registration de type AccountRegistrationService.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly AccountRegistrationService _registration;
    /// <summary>Champ _confirmation de type EmailConfirmationService.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly EmailConfirmationService _confirmation;
    /// <summary>Champ _logger de type ILogger&lt;AuthRegistrationController&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly ILogger<AuthRegistrationController> _logger;

    /// <summary>Initialise une instance de AuthRegistrationController avec les dépendances indiquées par la signature.</summary>
    /// <param name="users">Paramètre users de type UserManager&lt;AppUser&gt;.</param>
    /// <param name="registration">Paramètre registration de type AccountRegistrationService.</param>
    /// <param name="confirmation">Paramètre confirmation de type EmailConfirmationService.</param>
    /// <param name="logger">Paramètre logger de type ILogger&lt;AuthRegistrationController&gt;?.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public AuthRegistrationController(
        UserManager<AppUser> users,
        AccountRegistrationService registration,
        EmailConfirmationService confirmation,
        ILogger<AuthRegistrationController>? logger = null)
    {
        _users = users;
        _registration = registration;
        _confirmation = confirmation;

        _logger = logger ??
            NullLogger<AuthRegistrationController>.Instance;
    }

    /// <summary>Valide les données de création de compte et délègue l’inscription au service métier.</summary>
    /// <param name="request">Données de la requête (RegisterRequest?).</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpPost("register") ; EnableRateLimiting("register") ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : IsNullOrWhiteSpace, InvalidRegistration, Trim, BadRequest, ThrowIfCancellationRequested, RegisterPlayerAsync, StatusCode.</remarks>
    [HttpPost("register")]
    [EnableRateLimiting("register")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest? request,
        CancellationToken cancellationToken)
    {
        if (request is null ||
            string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            string.IsNullOrWhiteSpace(request.DisplayName))
        {
            return InvalidRegistration();
        }

        var email = request.Email.Trim();
        var displayName = request.DisplayName.Trim();

        if (email.Length > MaximumEmailLength)
        {
            return InvalidRegistration();
        }

        if (displayName.Length is
            < MinimumDisplayNameLength or > MaximumDisplayNameLength)
        {
            return BadRequest(new
            {
                Message =
                    "Le pseudonyme doit contenir entre 3 et 30 caractères."
            });
        }

        cancellationToken.ThrowIfCancellationRequested();

        var result = await _registration.RegisterPlayerAsync(
            email,
            displayName,
            request.Password,
            cancellationToken);

        if (!result.Succeeded)
        {
            return InvalidRegistration();
        }

        return StatusCode(201, new
        {
            Message = result.ConfirmationEmailSent
                ? "Compte créé. Consultez votre boîte e-mail pour le confirmer."
                : "Compte créé, mais l'e-mail de confirmation " +
                  "n'a pas pu être envoyé. Vous pourrez le redemander."
        });
    }

    /// <summary>Retourne une réponse uniforme et tente un envoi seulement pour un compte existant non confirmé.</summary>
    /// <param name="request">Données de la requête (ResendConfirmationRequest?).</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpPost("resend-confirmation") ; EnableRateLimiting("resend-confirmation") ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : IsNullOrWhiteSpace, ConfirmationRequestAccepted, ThrowIfCancellationRequested, FindByEmailAsync, SendAsync, LogConfirmationEmailFailure.</remarks>
    [HttpPost("resend-confirmation")]
    [EnableRateLimiting("resend-confirmation")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendConfirmation(
        [FromBody] ResendConfirmationRequest? request,
        CancellationToken cancellationToken)
    {
        var email = request?.Email?.Trim();

        if (string.IsNullOrWhiteSpace(email) ||
            email.Length > MaximumEmailLength)
        {
            return ConfirmationRequestAccepted();
        }

        cancellationToken.ThrowIfCancellationRequested();

        var user = await _users.FindByEmailAsync(email);

        cancellationToken.ThrowIfCancellationRequested();

        // Envoyer uniquement aux comptes non confirmés.
        if (user is not null && !user.EmailConfirmed)
        {
            try
            {
                await _confirmation.SendAsync(
                    user,
                    cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception)
            {
                // Ne journaliser ni adresse e-mail,
                // ni identifiant, ni jeton de confirmation.
                LogConfirmationEmailFailure(_logger, null);
            }
        }

        // Réponse identique indépendamment de l'existence du compte ou de l'envoi.
        return ConfirmationRequestAccepted();
    }

    /// <summary>Retourne une réponse HTTP 400 avec le message générique de refus d’inscription.</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : BadRequest.</remarks>
    private IActionResult InvalidRegistration()
    {
        return BadRequest(new
        {
            Message = InvalidRegistrationMessage
        });
    }

    /// <summary>Retourne une réponse HTTP 202 uniforme pour le renvoi de confirmation.</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Accepted.</remarks>
    private IActionResult ConfirmationRequestAccepted()
    {
        return Accepted(new
        {
            Message = ResendConfirmationMessage
        });
    }

    /// <summary>Composant C# ResendConfirmationRequest.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public sealed class ResendConfirmationRequest
    {
        /// <summary>Propriété Email de type string.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
        public string Email { get; set; } = string.Empty;
    }
}