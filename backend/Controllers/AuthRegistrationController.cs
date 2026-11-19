using Esportify.Api.Dtos;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Esportify.Api.Controllers;

[ApiController]
[Route("api/auth")]
#pragma warning disable S6960 // Inscription et confirmation : même processus métier.
public class AuthRegistrationController : ControllerBase
#pragma warning restore S6960
{
    private const int MaximumEmailLength = 256;
    private const int MinimumDisplayNameLength = 3;
    private const int MaximumDisplayNameLength = 30;

    private const string InvalidRegistrationMessage =
        "Inscription impossible. Vérifiez les informations fournies.";

    private const string ResendConfirmationMessage =
        "Si un compte non confirmé correspond à cette adresse, " +
        "un e-mail sera envoyé si le service est configuré.";

    // Journalisation sans données sensibles.
    private static readonly Action<ILogger, Exception?>
        LogConfirmationEmailFailure =
            LoggerMessage.Define(
                LogLevel.Warning,
                new EventId(1001, "ConfirmationEmailFailure"),
                "Échec du renvoi de confirmation par e-mail.");

    private readonly UserManager<AppUser> _users;
    private readonly AccountRegistrationService _registration;
    private readonly EmailConfirmationService _confirmation;
    private readonly ILogger<AuthRegistrationController> _logger;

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

    private IActionResult InvalidRegistration()
    {
        return BadRequest(new
        {
            Message = InvalidRegistrationMessage
        });
    }

    private IActionResult ConfirmationRequestAccepted()
    {
        return Accepted(new
        {
            Message = ResendConfirmationMessage
        });
    }

    public sealed class ResendConfirmationRequest
    {
        public string Email { get; set; } = string.Empty;
    }
}