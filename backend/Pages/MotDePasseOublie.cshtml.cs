using System.ComponentModel.DataAnnotations;
using System.Text;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace Esportify.Api.Pages;

public sealed class MotDePasseOublieModel : PageModel
{
    private const string SubmittedKey = "PasswordResetRequestSubmitted";

    private readonly UserManager<AppUser> _users;
    private readonly IEmailSender _emailSender;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<MotDePasseOublieModel> _logger;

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

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool Submitted { get; private set; }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
        [EmailAddress(ErrorMessage = "Adresse e-mail invalide.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;
    }

    public void OnGet()
    {
        Submitted = TempData[SubmittedKey] is true;
    }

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