using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>
/// Tests HTTP anonymes des protections des API de compétition.
/// Aucun compte ni donnée métier n'est créé par ces tests.
/// </summary>
public sealed class JuryFunctionalTests :
    IClassFixture<EsportifyWebApplicationFactory>
{
    /// <summary>Champ _factory de type EsportifyWebApplicationFactory.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly EsportifyWebApplicationFactory _factory;

    /// <summary>Initialise une instance de JuryFunctionalTests avec les dépendances indiquées par la signature.</summary>
    /// <param name="factory">Paramètre factory de type EsportifyWebApplicationFactory.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public JuryFunctionalTests(EsportifyWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>Création : CreateClient (JuryFunctionalTests).</summary>
    /// <returns>Résultat de type HttpClient.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateClient.</remarks>
    private HttpClient CreateClient()
    {
        return _factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
    }

    /// <summary>Scénario de test : CsrfEndpointReturnsNonEmptyToken.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateClient, GetAsync, Equal, ParseAsync, ReadAsStreamAsync, True, TryGetProperty, False, IsNullOrWhiteSpace, GetString.</remarks>
    [Fact]
    public async Task CsrfEndpointReturnsNonEmptyToken()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync("/api/security/csrf");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            "application/json",
            response.Content.Headers.ContentType?.MediaType);

        using var json = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());

        Assert.True(
            json.RootElement.TryGetProperty("token", out var tokenElement));
        Assert.False(string.IsNullOrWhiteSpace(tokenElement.GetString()));
    }

    // P0.3 : les API de compétition ne sont pas accessibles aux anonymes.
    /// <summary>Scénario de test : AnonymousUsersCannotReadCompetitionApis.</summary>
    /// <param name="path">Paramètre path de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : CreateClient, GetAsync, Contains.</remarks>
    [Theory]
    [InlineData("/api/tournaments")]
    [InlineData("/api/community-events")]
    [InlineData("/api/friendly-matches")]
    public async Task AnonymousUsersCannotReadCompetitionApis(string path)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(path);

        Assert.Contains(
            response.StatusCode,
            new[]
            {
                HttpStatusCode.Unauthorized,
                HttpStatusCode.Forbidden,
                HttpStatusCode.Redirect
            });
    }

    /// <summary>Scénario de test : AnonymousUserCannotCreateTournament.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateClient, PostAsJsonAsync, AddDays, Contains.</remarks>
    [Fact]
    public async Task AnonymousUserCannotCreateTournament()
    {
        using var client = CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/tournaments",
            new
            {
                name = "Unauthorized jury test",
                description = "Tentative anonyme de création.",
                startDate = DateTime.UtcNow.AddDays(7),
                maxPlayers = 2
            });

        // Un code 400 (validation ou antiforgery) ne démontre pas à lui seul
        // une protection par autorisation. Ce test exige un refus explicite.
        Assert.Contains(
            response.StatusCode,
            new[]
            {
                HttpStatusCode.Unauthorized,
                HttpStatusCode.Forbidden,
                HttpStatusCode.Redirect
            });
    }
}