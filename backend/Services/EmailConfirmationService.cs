using System.Text;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace Esportify.Api.Services;

/// <summary>Énumération ConfirmationEmailStatus.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public enum ConfirmationEmailStatus
{
    /// <summary>Valeur Sent de l’énumération ConfirmationEmailStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    Sent,
    /// <summary>Valeur NotConfigured de l’énumération ConfirmationEmailStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    NotConfigured,
    /// <summary>Valeur Failed de l’énumération ConfirmationEmailStatus.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    Failed
}

/// <summary>Prépare et envoie les confirmations d’adresse électronique.</summary>
public sealed class EmailConfirmationService
{
    // Cette durée doit correspondre à la configuration
    // effective du fournisseur de jetons ASP.NET Core Identity.
    /// <summary>Constante ConfirmationTokenLifetimeHours de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 2.</remarks>
    public const int ConfirmationTokenLifetimeHours = 2;

    /// <summary>Champ _users de type UserManager&lt;AppUser&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly UserManager<AppUser> _users;
    /// <summary>Champ _emailSender de type IEmailSender.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly IEmailSender _emailSender;
    /// <summary>Champ _configuration de type IConfiguration.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly IConfiguration _configuration;
    /// <summary>Champ _environment de type IWebHostEnvironment.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly IWebHostEnvironment _environment;
    /// <summary>Champ _logger de type ILogger&lt;EmailConfirmationService&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly ILogger<EmailConfirmationService> _logger;

    /// <summary>Initialise une instance de EmailConfirmationService avec les dépendances indiquées par la signature.</summary>
    /// <param name="users">Paramètre users de type UserManager&lt;AppUser&gt;.</param>
    /// <param name="emailSender">Paramètre emailSender de type IEmailSender.</param>
    /// <param name="configuration">Paramètre configuration de type IConfiguration.</param>
    /// <param name="environment">Paramètre environment de type IWebHostEnvironment.</param>
    /// <param name="logger">Paramètre logger de type ILogger&lt;EmailConfirmationService&gt;.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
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

    /// <summary>Opération : SendAsync (EmailConfirmationService).</summary>
    /// <param name="user">Paramètre user de type AppUser.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;ConfirmationEmailStatus&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfNull, ThrowIfCancellationRequested, IsNullOrWhiteSpace, LogWarning, TryGetPublicConfirmationUrl, GenerateEmailConfirmationTokenAsync, Base64UrlEncode, GetBytes, AddQueryString, SendAsync. Statuts référencés : ConfirmationEmailStatus.Failed, ConfirmationEmailStatus.NotConfigured, ConfirmationEmailStatus.Sent.</remarks>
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

    /// <summary>Opération : TryGetPublicConfirmationUrl (EmailConfirmationService).</summary>
    /// <param name="configuredBaseUrl">Paramètre configuredBaseUrl de type string?.</param>
    /// <param name="confirmationUrl">Paramètre confirmationUrl de type string.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : TryCreate, IsNullOrEmpty, IsDevelopment, Equals, EndsWith, Concat.</remarks>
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