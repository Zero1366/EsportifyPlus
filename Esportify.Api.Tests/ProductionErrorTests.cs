
using System.Net;

namespace Esportify.Api.Tests;

public class ProductionErrorTests
{
    [Fact]
    public async Task ErreurInterne_RetourneMessageGenerique()
    {
        using var factory = new EsportifyWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/test/error");
        var contenu = await response.Content.ReadAsStringAsync();

        Assert.Equal(
            HttpStatusCode.InternalServerError,
            response.StatusCode);

        Assert.Contains(
            "Une erreur interne est survenue.",
            contenu);

        Assert.DoesNotContain(
            "ERREUR_INTERNE_SECRETE",
            contenu);
    }
}