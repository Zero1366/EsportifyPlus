using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : TestApi.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
internal static class TestApi
{
    /// <summary>Opération : RegistrationUrl (TestApi).</summary>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <returns>Résultat de type string.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public static string RegistrationUrl(int tournamentId)
        => $"/api/tournaments/{tournamentId}/registrations";

    /// <summary>Opération : LoginAsync (TestApi).</summary>
    /// <param name="fixture">Paramètre fixture de type TestDatabaseFixture.</param>
    /// <param name="account">Paramètre account de type TestAccount.</param>
    /// <returns>Résultat de type Task&lt;HttpClient&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateClient, RefreshCsrfAsync, PostAsJsonAsync, Equal, Dispose.</remarks>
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

    /// <summary>Opération : RefreshCsrfAsync (TestApi).</summary>
    /// <param name="client">Paramètre client de type HttpClient.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetAsync, EnsureSuccessStatusCode, ParseAsync, ReadAsStreamAsync, GetString, GetProperty, False, IsNullOrWhiteSpace, Remove, Add.</remarks>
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

    /// <summary>Création : CreateTournamentAsync (TestApi).</summary>
    /// <param name="admin">Paramètre admin de type HttpClient.</param>
    /// <param name="maxPlayers">Paramètre maxPlayers de type int.</param>
    /// <returns>Résultat de type Task&lt;int&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : PostAsJsonAsync, ToString, NewGuid, AddDays, ReadAsStringAsync, True, Parse, GetInt32, GetProperty.</remarks>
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

    /// <summary>Suppression : DeleteTournamentAsync (TestApi).</summary>
    /// <param name="admin">Paramètre admin de type HttpClient.</param>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : DeleteAsync, Equal.</remarks>
    public static async Task DeleteTournamentAsync(
        HttpClient admin,
        int tournamentId)
    {
        using var response = await admin.DeleteAsync(
            $"/api/tournaments/{tournamentId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}