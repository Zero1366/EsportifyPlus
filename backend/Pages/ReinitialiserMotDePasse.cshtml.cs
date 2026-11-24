using System.ComponentModel.DataAnnotations;
using System.Text;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace Esportify.Api.Pages;

public sealed class ReinitialiserMotDePasseModel : PageModel
{
    private const string IncompleteLinkMessage =
        "Ce lien de réinitialisation est incomplet ou invalide.";

    private const string InvalidLinkMessage =
        "Ce lien de réinitialisation est invalide ou expiré.";

    private const int MaxPasswordLength = 1024;

    private readonly UserManager<AppUser> _users;

    public ReinitialiserMotDePasseModel(UserManager<AppUser> users)
    {
        _users = users;
    }

    [BindProperty(SupportsGet = true)]
    public string? UserId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Code { get; set; }

    [BindProperty]
    public PasswordInput Input { get; set; } = new();

    public string? Message { get; private set; }
    public bool IsReset { get; private set; }

    public bool CanReset =>
        !string.IsNullOrWhiteSpace(UserId) &&
        !string.IsNullOrWhiteSpace(Code);

    public sealed class PasswordInput
    {
        [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
        [StringLength(
            MaxPasswordLength,
            MinimumLength = 12,
            ErrorMessage =
                "Le mot de passe doit contenir entre 12 et 1024 caractères.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirmez votre mot de passe.")]
        [StringLength(
            MaxPasswordLength,
            ErrorMessage = "Le mot de passe de confirmation est trop long.")]
        [Compare(
            nameof(Password),
            ErrorMessage = "Les mots de passe ne correspondent pas.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public void OnGet()
    {
        if (!CanReset)
        {
            Message = IncompleteLinkMessage;
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!CanReset)
        {
            Message = IncompleteLinkMessage;
            return Page();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await _users.FindByIdAsync(UserId!);

        if (user is null || !user.EmailConfirmed)
        {
            Message = InvalidLinkMessage;
            return Page();
        }

        string token;

        try
        {
            token = Encoding.UTF8.GetString(
                WebEncoders.Base64UrlDecode(Code!));
        }
        catch (Exception exception)
            when (exception is FormatException or ArgumentException)
        {
            Message = InvalidLinkMessage;
            return Page();
        }

        var result = await _users.ResetPasswordAsync(
            user,
            token,
            Input.Password);

        if (result.Succeeded)
        {
            IsReset = true;
            Message = "Mot de passe modifié. Vous pouvez vous connecter.";
            return Page();
        }

        // Ne jamais exposer le jeton ou les informations du compte.
        if (result.Errors.Any(error => error.Code == "InvalidToken"))
        {
            Message = InvalidLinkMessage;
        }
        else
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    "Input.Password",
                    error.Description);
            }
        }

        return Page();
    }
}