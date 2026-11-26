using System.Text;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace Esportify.Api.Pages;

/// <summary>Modèle Razor de confirmation de l’adresse électronique.</summary>
/// <remarks>Types de base ou interfaces : PageModel.</remarks>
public sealed class ConfirmerEmailModel : PageModel
{
    /// <summary>Constante IncompleteLinkMessage de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string IncompleteLinkMessage =
        "Le lien de confirmation est incomplet ou invalide.";

    /// <summary>Constante InvalidLinkMessage de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string InvalidLinkMessage =
        "Ce lien de confirmation est invalide ou expiré.";

    /// <summary>Champ _users de type UserManager&lt;AppUser&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly UserManager<AppUser> _users;

    /// <summary>Initialise une instance de ConfirmerEmailModel avec les dépendances indiquées par la signature.</summary>
    /// <param name="users">Paramètre users de type UserManager&lt;AppUser&gt;.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public ConfirmerEmailModel(UserManager<AppUser> users)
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

    /// <summary>Propriété Message de type string?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public string? Message { get; private set; }

    /// <summary>Propriété IsConfirmed de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool IsConfirmed { get; private set; }

    /// <summary>Propriété CanConfirm de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : expression.</remarks>
    public bool CanConfirm =>
        !string.IsNullOrWhiteSpace(UserId) &&
        !string.IsNullOrWhiteSpace(Code);

    /// <summary>Opération : OnGet (ConfirmerEmailModel).</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public void OnGet()
    {
        if (!CanConfirm)
        {
            Message = IncompleteLinkMessage;
        }
    }

    /// <summary>Opération : OnPostConfirmAsync (ConfirmerEmailModel).</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Page, FindByIdAsync, Base64UrlDecode, GetString, ConfirmEmailAsync.</remarks>
    public async Task<IActionResult> OnPostConfirmAsync()
    {
        if (!CanConfirm)
        {
            Message = IncompleteLinkMessage;
            return Page();
        }

        var user = await _users.FindByIdAsync(UserId!);

        if (user is null)
        {
            Message = InvalidLinkMessage;
            return Page();
        }

        try
        {
            var tokenBytes = WebEncoders.Base64UrlDecode(Code!);
            var token = Encoding.UTF8.GetString(tokenBytes);

            var result = await _users.ConfirmEmailAsync(user, token);

            IsConfirmed = result.Succeeded;
            Message = IsConfirmed
                ? "Adresse e-mail confirmée. Vous pouvez maintenant vous connecter."
                : "Ce lien de confirmation est invalide ou expiré. Demandez-en un nouveau.";
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException)
        {
            Message = InvalidLinkMessage;
        }

        return Page();
    }
}