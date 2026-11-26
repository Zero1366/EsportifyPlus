using Microsoft.AspNetCore.Mvc;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : TestErrorController.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : ApiController ; Route("api/test/error"). Types de base ou interfaces : ControllerBase.</remarks>
[ApiController]
[Route("api/test/error")]
public class TestErrorController : ControllerBase
{
    /// <summary>Consultation : Get (TestErrorController).</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : HttpGet.</remarks>
    [HttpGet]
    public IActionResult Get()
    {
        throw new InvalidOperationException(
                "ERREUR_INTERNE_SECRETE");
    }
}