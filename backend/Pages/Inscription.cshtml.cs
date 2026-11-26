using System.ComponentModel.DataAnnotations;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Esportify.Api.Pages;

/// <summary>Modèle Razor du formulaire d’inscription.</summary>
/// <remarks>Types de base ou interfaces : PageModel.</remarks>
public sealed class InscriptionModel : PageModel
{
    /// <summary>Constante SuccessMessage de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string SuccessMessage =
        "Compte créé. Consultez votre boîte e-mail et confirmez " +
        "votre adresse avant de vous connecter.";

    /// <summary>Constante EmailFailureMessage de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string EmailFailureMessage =
        "Compte créé, mais l'e-mail de confirmation n'a pas pu " +
        "être envoyé. Demandez un nouveau lien lorsque le " +
        "service sera disponible.";

    /// <summary>Constante RegistrationFailureMessage de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string RegistrationFailureMessage =
        "Inscription impossible. Vérifiez les informations fournies. " +
        "Si vous possédez déjà un compte, connectez-vous ou " +
        "demandez un nouveau lien de confirmation.";

    /// <summary>Champ _registration de type AccountRegistrationService.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly AccountRegistrationService _registration;

    /// <summary>Initialise une instance de InscriptionModel avec les dépendances indiquées par la signature.</summary>
    /// <param name="registration">Paramètre registration de type AccountRegistrationService.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public InscriptionModel(AccountRegistrationService registration)
    {
        _registration = registration;
    }

    /// <summary>Propriété Input de type InputModel.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : BindProperty. Accesseurs déclarés : get, set.</remarks>
    [BindProperty]
    public InputModel Input { get; set; } = new();

    /// <summary>Propriété RegistrationMessage de type string?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public string? RegistrationMessage { get; private set; }

    /// <summary>Modèle de page Razor InputModel.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public sealed class InputModel
    {
        /// <summary>Propriété DisplayName de type string.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required(ErrorMessage = "Le pseudonyme est obligatoire.") ; StringLength(              30,              MinimumLength = 3,              ErrorMessage = "Le pseudonyme doit contenir entre 3 et 30 caractères."). Accesseurs déclarés : get, set.</remarks>
        [Required(ErrorMessage = "Le pseudonyme est obligatoire.")]
        [StringLength(
            30,
            MinimumLength = 3,
            ErrorMessage = "Le pseudonyme doit contenir entre 3 et 30 caractères.")]
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>Propriété Email de type string.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required(ErrorMessage = "L'adresse e-mail est obligatoire.") ; EmailAddress ; StringLength(256). Accesseurs déclarés : get, set.</remarks>
        [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
        [EmailAddress(ErrorMessage = "Adresse e-mail invalide.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        /// <summary>Propriété Password de type string.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required(ErrorMessage = "Le mot de passe est obligatoire.") ; DataType ; MinLength(              12,              ErrorMessage = "Le mot de passe doit contenir au moins 12 caractères.") ; MaxLength(              1024,              ErrorMessage = "Le mot de passe est trop long."). Accesseurs déclarés : get, set.</remarks>
        [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
        [DataType(DataType.Password)]
        [MinLength(
            12,
            ErrorMessage = "Le mot de passe doit contenir au moins 12 caractères.")]
        [MaxLength(
            1024,
            ErrorMessage = "Le mot de passe est trop long.")]
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>Opération : OnGet (InscriptionModel).</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public void OnGet()
    {
        RegistrationMessage = TempData["RegistrationMessage"] as string;
    }

    /// <summary>Opération : OnPostAsync (InscriptionModel).</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Page, RegisterPlayerAsync, AddModelError, RedirectToPage.</remarks>
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _registration.RegisterPlayerAsync(
            Input.Email,
            Input.DisplayName,
            Input.Password,
            HttpContext.RequestAborted);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                RegistrationFailureMessage);

            return Page();
        }

        TempData["RegistrationMessage"] = result.ConfirmationEmailSent
            ? SuccessMessage
            : EmailFailureMessage;

        return RedirectToPage("/Inscription");
    }
}