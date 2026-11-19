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
    private readonly EsportifyWebApplicationFactory _factory;

    public JuryFunctionalTests(EsportifyWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateClient()
    {
        return _factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
    }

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