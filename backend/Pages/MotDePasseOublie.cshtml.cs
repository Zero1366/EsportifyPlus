using System.ComponentModel.DataAnnotations;
using System.Text;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace Esportify.Api.Pages;

/// <summary>Modèle Razor de demande de réinitialisation du mot de passe.</summary>
/// <remarks>Types de base ou interfaces : PageModel.</remarks>
public sealed class MotDePasseOublieModel : PageModel
{
    /// <summary>Constante SubmittedKey de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string SubmittedKey = "PasswordResetRequestSubmitted";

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
    /// <summary>Champ _logger de type ILogger&lt;MotDePasseOublieModel&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly ILogger<MotDePasseOublieModel> _logger;

    /// <summary>Initialise une instance de MotDePasseOublieModel avec les dépendances indiquées par la signature.</summary>
    /// <param name="users">Paramètre users de type UserManager&lt;AppUser&gt;.</param>
    /// <param name="emailSender">Paramètre emailSender de type IEmailSender.</param>
    /// <param name="configuration">Paramètre configuration de type IConfiguration.</param>
    /// <param name="environment">Paramètre environment de type IWebHostEnvironment.</param>
    /// <param name="logger">Paramètre logger de type ILogger&lt;MotDePasseOublieModel&gt;.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public MotDePasseOublieModel(
        UserManager<AppUser> users,
        IEmailSender emailSender,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger<MotDePasseOublieModel> logger)
    {
        _users = users;
        _emailSender = emailSender;
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    /// <summary>Propriété Input de type InputModel.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : BindProperty. Accesseurs déclarés : get, set.</remarks>
    [BindProperty]
    public InputModel Input { get; set; } = new();

    /// <summary>Propriété Submitted de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool Submitted { get; private set; }

    /// <summary>Modèle de page Razor InputModel.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public sealed class InputModel
    {
        /// <summary>Propriété Email de type string.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required(ErrorMessage = "L'adresse e-mail est obligatoire.") ; EmailAddress ; StringLength(256). Accesseurs déclarés : get, set.</remarks>
        [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
        [EmailAddress(ErrorMessage = "Adresse e-mail invalide.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>Opération : OnGet (MotDePasseOublieModel).</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public void OnGet()
    {
        Submitted = TempData[SubmittedKey] is true;
    }

    /// <summary>Opération : OnPostAsync (MotDePasseOublieModel).</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Page, Trim, FindByEmailAsync, IsNullOrWhiteSpace, TryGetResetUrl, GeneratePasswordResetTokenAsync, Base64UrlEncode, GetBytes, AddQueryString, SendAsync, LogWarning, RedirectToPage.</remarks>
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var email = Input.Email.Trim();
        var user = await _users.FindByEmailAsync(email);

        // Même réponse quelle que soit l'existence du compte.
        if (user is not null &&
            user.EmailConfirmed &&
            !string.IsNullOrWhiteSpace(user.Email))
        {
            try
            {
                var baseUrl = _configuration["Email:PublicBaseUrl"];
                if (TryGetResetUrl(baseUrl, out var resetUrl))
                {
                    var token = await _users.GeneratePasswordResetTokenAsync(user);
                    var code = WebEncoders.Base64UrlEncode(
                        Encoding.UTF8.GetBytes(token));

                    var link = QueryHelpers.AddQueryString(
                        resetUrl,
                        new Dictionary<string, string?>
                        {
                            ["userId"] = user.Id,
                            ["code"] = code
                        });

                    var body =
                        "Pour réinitialiser votre mot de passe Esportify+, " +
                        "ouvrez ce lien :\n\n" + link +
                        "\n\nCe lien est temporaire. Si vous n'avez pas " +
                        "demandé cette modification, ignorez cet e-mail.";

                    var sent = await _emailSender.SendAsync(
                        user.Email,
                        "Réinitialisation du mot de passe Esportify+",
                        body,
                        HttpContext.RequestAborted);

                    if (!sent)
                    {
                        _logger.LogWarning(
                            "Le service SMTP n'a pas confirmé l'envoi " +
                            "du lien de réinitialisation.");
                    }
                }
                else
                {
                    _logger.LogWarning(
                        "Email:PublicBaseUrl invalide pour la réinitialisation.");
                }
            }
            catch (OperationCanceledException)
                when (HttpContext.RequestAborted.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception,
                    "Échec d'envoi du lien de réinitialisation.");
            }
        }

        TempData[SubmittedKey] = true;
        return RedirectToPage("/MotDePasseOublie");
    }

    /// <summary>Opération : TryGetResetUrl (MotDePasseOublieModel).</summary>
    /// <param name="configured">Paramètre configured de type string?.</param>
    /// <param name="resetUrl">Paramètre resetUrl de type string.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : TryCreate, IsNullOrEmpty, IsDevelopment, EndsWith.</remarks>
    private bool TryGetResetUrl(string? configured, out string resetUrl)
    {
        resetUrl = string.Empty;
        if (!Uri.TryCreate(configured, UriKind.Absolute, out var uri) ||
            !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment) ||
            !string.IsNullOrEmpty(uri.UserInfo))
        {
            return false;
        }

        var allowed = uri.Scheme == Uri.UriSchemeHttps ||
            (_environment.IsDevelopment() &&
             uri.Scheme == Uri.UriSchemeHttp &&
             uri.IsLoopback);

        if (!allowed) return false;

        var publicBase = uri.AbsoluteUri.EndsWith("/",
            StringComparison.Ordinal)
            ? uri.AbsoluteUri
            : uri.AbsoluteUri + "/";

        resetUrl = new Uri(
            new Uri(publicBase, UriKind.Absolute),
            "ReinitialiserMotDePasse").AbsoluteUri;

        return true;
    }
}