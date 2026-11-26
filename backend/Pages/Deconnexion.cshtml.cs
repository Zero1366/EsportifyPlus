using Esportify.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Threading.Tasks;

namespace Esportify.Api.Pages;

/// <summary>Modèle Razor de déconnexion.</summary>
/// <remarks>Attributs déclarés : Authorize. Types de base ou interfaces : PageModel.</remarks>
[Authorize]
public class DeconnexionModel : PageModel
{
    /// <summary>Champ _signInManager de type SignInManager&lt;AppUser&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly SignInManager<AppUser> _signInManager;

    /// <summary>Initialise une instance de DeconnexionModel avec les dépendances indiquées par la signature.</summary>
    /// <param name="signInManager">Paramètre signInManager de type SignInManager&lt;AppUser&gt;.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public DeconnexionModel(SignInManager<AppUser> signInManager)
    {
        _signInManager = signInManager;
    }

    /// <summary>Opération : OnPostAsync (DeconnexionModel).</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : SignOutAsync, RedirectToPage.</remarks>
    public async Task<IActionResult> OnPostAsync()
    {
        await _signInManager.SignOutAsync();
        return RedirectToPage("/Index");
    }
}