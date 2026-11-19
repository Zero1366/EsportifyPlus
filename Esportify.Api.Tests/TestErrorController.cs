using Microsoft.AspNetCore.Mvc;

namespace Esportify.Api.Tests;

[ApiController]
[Route("api/test/error")]
public class TestErrorController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        throw new InvalidOperationException(
                "ERREUR_INTERNE_SECRETE");
    }
}