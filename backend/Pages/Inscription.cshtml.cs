using System.ComponentModel.DataAnnotations;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Esportify.Api.Pages;

public sealed class InscriptionModel : PageModel
{
    private const string SuccessMessage =
        "Compte créé. Consultez votre boîte e-mail et confirmez " +
        "votre adresse avant de vous connecter.";

    private const string EmailFailureMessage =
        "Compte créé, mais l'e-mail de confirmation n'a pas pu " +
        "être envoyé. Demandez un nouveau lien lorsque le " +
        "service sera disponible.";

    private const string RegistrationFailureMessage =
        "Inscription impossible. Vérifiez les informations fournies. " +
        "Si vous possédez déjà un compte, connectez-vous ou " +
        "demandez un nouveau lien de confirmation.";

    private readonly AccountRegistrationService _registration;

    public InscriptionModel(AccountRegistrationService registration)
    {
        _registration = registration;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? RegistrationMessage { get; private set; }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Le pseudonyme est obligatoire.")]
        [StringLength(
            30,
            MinimumLength = 3,
            ErrorMessage = "Le pseudonyme doit contenir entre 3 et 30 caractères.")]
        public string DisplayName { get; set; } = string.Empty;

        [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
        [EmailAddress(ErrorMessage = "Adresse e-mail invalide.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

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

    public void OnGet()
    {
        RegistrationMessage = TempData["RegistrationMessage"] as string;
    }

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