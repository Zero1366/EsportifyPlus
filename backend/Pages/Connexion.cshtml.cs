using System.ComponentModel.DataAnnotations;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Esportify.Api.Pages;

public sealed class ConnexionModel : PageModel
{
    private const string InvalidCredentialsMessage =
        "Connexion impossible. Vérifiez vos identifiants, " +
        "la confirmation de votre adresse e-mail ou " +
        "l'état de votre compte.";

    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;

    public ConnexionModel(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public sealed class InputModel
    {
        [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
        [EmailAddress(ErrorMessage = "Adresse e-mail invalide.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
        [StringLength(
            1024,
            ErrorMessage = "Le mot de passe est trop long.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }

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

    private void AddLoginError()
    {
        ModelState.AddModelError(
            string.Empty,
            InvalidCredentialsMessage);
    }
}