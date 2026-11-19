using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Esportify.Api.Tests;

internal static class TestApi
{
    public static string RegistrationUrl(int tournamentId)
        => $"/api/tournaments/{tournamentId}/registrations";

    public static async Task<HttpClient> LoginAsync(
        TestDatabaseFixture fixture,
        TestAccount account)
    {
        var client = fixture.CreateClient();

        try
        {
            await RefreshCsrfAsync(client);

            using var response = await client.PostAsJsonAsync(
                "/api/auth/login",
                new
                {
                    email = account.Email,
                    password = account.Password
                });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            await RefreshCsrfAsync(client);
            return client;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    public static async Task RefreshCsrfAsync(HttpClient client)
    {
        using var response = await client.GetAsync("/api/security/csrf");
        response.EnsureSuccessStatusCode();

        using var json = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());

        var token = json.RootElement.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));

        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", token);
    }

    public static async Task<int> CreateTournamentAsync(
        HttpClient admin,
        int maxPlayers)
    {
        using var response = await admin.PostAsJsonAsync(
            "/api/tournaments",
            new
            {
                name = "Test " + Guid.NewGuid().ToString("N")[..8],
                description = "Tournoi temporaire de tests automatises.",
                startDate = DateTime.UtcNow.AddDays(7),
                maxPlayers,
                isSimulated = false
            });

        // Afficher la cause exacte d'un refus de validation HTTP 400.
        // Conserver la réponse pour diagnostiquer toute validation refusée.
        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            $"Création du tournoi refusée. HTTP {(int)response.StatusCode} " +
            $"({response.StatusCode}). Réponse API : {responseBody}");

        using var json = JsonDocument.Parse(responseBody);
        return json.RootElement.GetProperty("id").GetInt32();
    }

    public static async Task DeleteTournamentAsync(
        HttpClient admin,
        int tournamentId)
    {
        using var response = await admin.DeleteAsync(
            $"/api/tournaments/{tournamentId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}