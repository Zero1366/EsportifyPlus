using System.ComponentModel.DataAnnotations;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging.Abstractions;

namespace Esportify.Api.Pages;

/// <summary>Modèle Razor de renvoi de confirmation.</summary>
/// <remarks>Types de base ou interfaces : PageModel.</remarks>
public sealed class RenvoyerConfirmationModel : PageModel
{
    /// <summary>Constante SubmittedKey de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string SubmittedKey = "ConfirmationRequestSubmitted";

    /// <summary>Champ _users de type UserManager&lt;AppUser&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly UserManager<AppUser> _users;
    /// <summary>Champ _confirmation de type EmailConfirmationService.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly EmailConfirmationService _confirmation;
    /// <summary>Champ _logger de type ILogger&lt;RenvoyerConfirmationModel&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly ILogger<RenvoyerConfirmationModel> _logger;

    /// <summary>Initialise une instance de RenvoyerConfirmationModel avec les dépendances indiquées par la signature.</summary>
    /// <param name="users">Paramètre users de type UserManager&lt;AppUser&gt;.</param>
    /// <param name="confirmation">Paramètre confirmation de type EmailConfirmationService.</param>
    /// <param name="logger">Paramètre logger de type ILogger&lt;RenvoyerConfirmationModel&gt;?.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public RenvoyerConfirmationModel(
        UserManager<AppUser> users,
        EmailConfirmationService confirmation,
        ILogger<RenvoyerConfirmationModel>? logger = null)
    {
        _users = users;
        _confirmation = confirmation;
        _logger = logger ?? NullLogger<RenvoyerConfirmationModel>.Instance;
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

    /// <summary>Opération : OnGet (RenvoyerConfirmationModel).</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public void OnGet()
    {
        Submitted = TempData[SubmittedKey] is true;
    }

    /// <summary>Opération : OnPostAsync (RenvoyerConfirmationModel).</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Page, ThrowIfCancellationRequested, FindByEmailAsync, Trim, SendAsync, LogWarning, RedirectToPage.</remarks>
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var cancellationToken = HttpContext.RequestAborted;
        cancellationToken.ThrowIfCancellationRequested();

        var user = await _users.FindByEmailAsync(Input.Email.Trim());
        cancellationToken.ThrowIfCancellationRequested();

        if (user is not null && !user.EmailConfirmed)
        {
            try
            {
                await _confirmation.SendAsync(user, cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                // Ne pas révéler l'existence du compte dans la réponse.
                _logger.LogWarning(
                    exception,
                    "Échec du renvoi de confirmation par e-mail.");
            }
        }

        TempData[SubmittedKey] = true;
        return RedirectToPage("/RenvoyerConfirmation");
    }
}