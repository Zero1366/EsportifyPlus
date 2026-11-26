
using System.Net;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : ProductionErrorTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public class ProductionErrorTests
{
    /// <summary>Scénario de test : ErreurInterne RetourneMessageGenerique.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateClient, GetAsync, ReadAsStringAsync, Equal, Contains, DoesNotContain.</remarks>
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