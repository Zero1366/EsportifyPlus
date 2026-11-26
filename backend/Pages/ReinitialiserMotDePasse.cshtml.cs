using System.ComponentModel.DataAnnotations;
using System.Text;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace Esportify.Api.Pages;

/// <summary>Modèle Razor de réinitialisation du mot de passe.</summary>
/// <remarks>Types de base ou interfaces : PageModel.</remarks>
public sealed class ReinitialiserMotDePasseModel : PageModel
{
    /// <summary>Constante IncompleteLinkMessage de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string IncompleteLinkMessage =
        "Ce lien de réinitialisation est incomplet ou invalide.";

    /// <summary>Constante InvalidLinkMessage de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string InvalidLinkMessage =
        "Ce lien de réinitialisation est invalide ou expiré.";

    /// <summary>Constante MaxPasswordLength de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 1024.</remarks>
    private const int MaxPasswordLength = 1024;

    /// <summary>Champ _users de type UserManager&lt;AppUser&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly UserManager<AppUser> _users;

    /// <summary>Initialise une instance de ReinitialiserMotDePasseModel avec les dépendances indiquées par la signature.</summary>
    /// <param name="users">Paramètre users de type UserManager&lt;AppUser&gt;.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public ReinitialiserMotDePasseModel(UserManager<AppUser> users)
    {
        _users = users;
    }

    /// <summary>Propriété UserId de type string?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : BindProperty. Accesseurs déclarés : get, set.</remarks>
    [BindProperty(SupportsGet = true)]
    public string? UserId { get; set; }

    /// <summary>Propriété Code de type string?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : BindProperty. Accesseurs déclarés : get, set.</remarks>
    [BindProperty(SupportsGet = true)]
    public string? Code { get; set; }

    /// <summary>Propriété Input de type PasswordInput.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : BindProperty. Accesseurs déclarés : get, set.</remarks>
    [BindProperty]
    public PasswordInput Input { get; set; } = new();

    /// <summary>Propriété Message de type string?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public string? Message { get; private set; }
    /// <summary>Propriété IsReset de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool IsReset { get; private set; }

    /// <summary>Propriété CanReset de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : expression.</remarks>
    public bool CanReset =>
        !string.IsNullOrWhiteSpace(UserId) &&
        !string.IsNullOrWhiteSpace(Code);

    /// <summary>Modèle de page Razor PasswordInput.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public sealed class PasswordInput
    {
        /// <summary>Propriété Password de type string.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required(ErrorMessage = "Le mot de passe est obligatoire.") ; StringLength(              MaxPasswordLength,              MinimumLength = 12,              ErrorMessage =                  "Le mot de passe doit contenir entre 12 et 1024 caractères.") ; DataType. Accesseurs déclarés : get, set.</remarks>
        [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
        [StringLength(
            MaxPasswordLength,
            MinimumLength = 12,
            ErrorMessage =
                "Le mot de passe doit contenir entre 12 et 1024 caractères.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        /// <summary>Propriété ConfirmPassword de type string.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required(ErrorMessage = "Confirmez votre mot de passe.") ; StringLength(              MaxPasswordLength,              ErrorMessage = "Le mot de passe de confirmation est trop long.") ; Compare ; DataType. Accesseurs déclarés : get, set.</remarks>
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

    /// <summary>Opération : OnGet (ReinitialiserMotDePasseModel).</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public void OnGet()
    {
        if (!CanReset)
        {
            Message = IncompleteLinkMessage;
        }
    }

    /// <summary>Opération : OnPostAsync (ReinitialiserMotDePasseModel).</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Page, FindByIdAsync, GetString, Base64UrlDecode, ResetPasswordAsync, Any, AddModelError.</remarks>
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