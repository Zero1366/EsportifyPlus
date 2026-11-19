using System.Text;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace Esportify.Api.Services;

public enum ConfirmationEmailStatus
{
    Sent,
    NotConfigured,
    Failed
}

public sealed class EmailConfirmationService
{
    // Cette durée doit correspondre à la configuration
    // effective du fournisseur de jetons ASP.NET Core Identity.
    public const int ConfirmationTokenLifetimeHours = 2;

    private readonly UserManager<AppUser> _users;
    private readonly IEmailSender _emailSender;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<EmailConfirmationService> _logger;

    public EmailConfirmationService(
        UserManager<AppUser> users,
        IEmailSender emailSender,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger<EmailConfirmationService> logger)
    {
        _users = users;
        _emailSender = emailSender;
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    public async Task<ConfirmationEmailStatus> SendAsync(
        AppUser user,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(user.Id) ||
            string.IsNullOrWhiteSpace(user.Email))
        {
            _logger.LogWarning(
                "Impossible de préparer une confirmation : " +
                "le compte ne possède pas les informations requises.");

            return ConfirmationEmailStatus.Failed;
        }

        var configuredBaseUrl =
            _configuration["Email:PublicBaseUrl"];

        if (!TryGetPublicConfirmationUrl(
                configuredBaseUrl,
                out var confirmationBaseUrl))
        {
            _logger.LogWarning(
                "L'URL publique de confirmation n'est pas configurée correctement.");

            return ConfirmationEmailStatus.NotConfigured;
        }

        try
        {
            var token = await _users
                .GenerateEmailConfirmationTokenAsync(user);

            cancellationToken.ThrowIfCancellationRequested();

            var encodedToken = WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(token));

            var confirmationUrl = QueryHelpers.AddQueryString(
                confirmationBaseUrl,
                new Dictionary<string, string?>
                {
                    ["userId"] = user.Id,
                    ["code"] = encodedToken
                });

            var message =
                "Pour confirmer votre adresse e-mail Esportify+, " +
                "ouvrez le lien suivant :\n\n" +
                confirmationUrl +
                "\n\nCe lien est temporaire. " +
                "Si vous n'avez pas demandé cette inscription, " +
                "vous pouvez ignorer cet e-mail.";

            var sent = await _emailSender.SendAsync(
                user.Email,
                "Confirmez votre adresse e-mail Esportify+",
                message,
                cancellationToken);

            if (!sent)
            {
                _logger.LogWarning(
                    "Le service de messagerie n'a pas confirmé " +
                    "l'envoi de l'e-mail d'inscription.");

                // Conserver le contrat actuel de IEmailSender :
                // false peut correspondre à une configuration absente.
                return ConfirmationEmailStatus.NotConfigured;
            }

            return ConfirmationEmailStatus.Sent;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "L'envoi d'un e-mail de confirmation a échoué.");

            return ConfirmationEmailStatus.Failed;
        }
    }

    private bool TryGetPublicConfirmationUrl(
        string? configuredBaseUrl,
        out string confirmationUrl)
    {
        confirmationUrl = string.Empty;

        if (!Uri.TryCreate(
                configuredBaseUrl,
                UriKind.Absolute,
                out var publicUri) ||
            !string.IsNullOrEmpty(publicUri.Query) ||
            !string.IsNullOrEmpty(publicUri.Fragment) ||
            !string.IsNullOrEmpty(publicUri.UserInfo))
        {
            return false;
        }

        var usesHttps =
            publicUri.Scheme == Uri.UriSchemeHttps;

        var usesLocalDevelopmentHttp =
            _environment.IsDevelopment() &&
            publicUri.Scheme == Uri.UriSchemeHttp &&
            (publicUri.IsLoopback ||
             string.Equals(
                 publicUri.Host,
                 "localhost",
                 StringComparison.OrdinalIgnoreCase));

        if (!usesHttps && !usesLocalDevelopmentHttp)
        {
            return false;
        }

        // Préserver les sous-chemins éventuels :
        // https://exemple.fr/esportify/
        var publicBaseUrl = publicUri.AbsoluteUri.EndsWith('/')
            ? publicUri.AbsoluteUri
            : string.Concat(publicUri.AbsoluteUri, "/");

        confirmationUrl = new Uri(
            new Uri(publicBaseUrl, UriKind.Absolute),
            "ConfirmerEmail").AbsoluteUri;

        return true;
    }
}