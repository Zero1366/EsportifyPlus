using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;

namespace Esportify.Api.Controllers;

/// <summary>Expose le jeton antifalsification utilisé par les requêtes de modification.</summary>
/// <remarks>Attributs déclarés : ApiController ; Route("api/security"). Types de base ou interfaces : ControllerBase.</remarks>
[ApiController]
[Route("api/security")]
public class SecurityController : ControllerBase
{
    /// <summary>Champ _antiforgery de type IAntiforgery.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly IAntiforgery _antiforgery;

    /// <summary>Initialise une instance de SecurityController avec les dépendances indiquées par la signature.</summary>
    /// <param name="antiforgery">Paramètre antiforgery de type IAntiforgery.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public SecurityController(IAntiforgery antiforgery)
    {
        _antiforgery = antiforgery;
    }

    /// <summary>Génère et stocke les jetons antifalsification et interdit la mise en cache de la réponse.</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpGet("csrf"). Appels observés dans la syntaxe : GetAndStoreTokens, Ok.</remarks>
    [HttpGet("csrf")]
    public IActionResult GetCsrfToken()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);

        Response.Headers.CacheControl = "no-store";

        return Ok(new
        {
            Token = tokens.RequestToken
        });
    }
}