using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Esportify.Api.Pages;

/// <summary>Modèle Razor de la page de refus d’accès.</summary>
/// <remarks>Types de base ou interfaces : PageModel.</remarks>
public class AccesRefuseModel : PageModel
{
    /// <summary>Opération : OnGet (AccesRefuseModel).</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public void OnGet()
    {
        Response.StatusCode = 403;
    }
}