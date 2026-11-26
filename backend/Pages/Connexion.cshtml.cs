using System.ComponentModel.DataAnnotations;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Esportify.Api.Pages;

/// <summary>Modèle Razor du formulaire de connexion.</summary>
/// <remarks>Types de base ou interfaces : PageModel.</remarks>
public sealed class ConnexionModel : PageModel
{
    /// <summary>Constante InvalidCredentialsMessage de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string InvalidCredentialsMessage =
        "Connexion impossible. Vérifiez vos identifiants, " +
        "la confirmation de votre adresse e-mail ou " +
        "l'état de votre compte.";

    /// <summary>Champ _userManager de type UserManager&lt;AppUser&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly UserManager<AppUser> _userManager;
    /// <summary>Champ _signInManager de type SignInManager&lt;AppUser&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly SignInManager<AppUser> _signInManager;

    /// <summary>Initialise une instance de ConnexionModel avec les dépendances indiquées par la signature.</summary>
    /// <param name="userManager">Paramètre userManager de type UserManager&lt;AppUser&gt;.</param>
    /// <param name="signInManager">Paramètre signInManager de type SignInManager&lt;AppUser&gt;.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public ConnexionModel(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    /// <summary>Propriété Input de type InputModel.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : BindProperty. Accesseurs déclarés : get, set.</remarks>
    [BindProperty]
    public InputModel Input { get; set; } = new();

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

        /// <summary>Propriété Password de type string.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required(ErrorMessage = "Le mot de passe est obligatoire.") ; StringLength(              1024,              ErrorMessage = "Le mot de passe est trop long.") ; DataType. Accesseurs déclarés : get, set.</remarks>
        [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
        [StringLength(
            1024,
            ErrorMessage = "Le mot de passe est trop long.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>Opération : OnPostAsync (ConnexionModel).</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Page, Trim, FindByEmailAsync, AddLoginError, SetLockoutEnabledAsync, AddModelError, PasswordSignInAsync, RedirectToPage.</remarks>
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var email = Input.Email.Trim();

        var user = await _userManager.FindByEmailAsync(email);

        if (user is null)
        {
            AddLoginError();
            return Page();
        }

        // Maintien du verrouillage pour les anciens comptes
        // dont cette fonctionnalité serait désactivée.
        if (!user.LockoutEnabled)
        {
            var lockoutResult =
                await _userManager.SetLockoutEnabledAsync(
                    user,
                    true);

            if (!lockoutResult.Succeeded)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Connexion temporairement indisponible.");

                return Page();
            }
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            Input.Password,
            isPersistent: false,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            AddLoginError();
            return Page();
        }

        return RedirectToPage("/Index");
    }

    /// <summary>Opération : AddLoginError (ConnexionModel).</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : AddModelError.</remarks>
    private void AddLoginError()
    {
        ModelState.AddModelError(
            string.Empty,
            InvalidCredentialsMessage);
    }
}