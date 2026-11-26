using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : RateLimitingPageTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public class RateLimitingPageTests
{
    /// <summary>Scénario de test : InscriptionLimiteLesPostSansLimiterLesGet.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : VerifierBaseTest, CreateClient, GetAsync, Equal, SubmitEmptyFormAsync.</remarks>
    [Fact]
    public async Task InscriptionLimiteLesPostSansLimiterLesGet()
    {
        await using var factory = new EsportifyWebApplicationFactory();
        factory.VerifierBaseTest();

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        for (var attempt = 0; attempt < 7; attempt++)
        {
            using var getResponse = await client.GetAsync("/inscription");
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        }

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var response = await SubmitEmptyFormAsync(client);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var rejected = await SubmitEmptyFormAsync(client);
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
    }

    /// <summary>Scénario de test : ConnexionLimiteLesPostSansLimiterLesGet.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : VerifierBaseTest, CreateClient, GetAsync, Equal, ReadAsStringAsync, GetAntiforgeryToken, SubmitLoginAsync.</remarks>
    [Fact]
    public async Task ConnexionLimiteLesPostSansLimiterLesGet()
    {
        await using var factory = new EsportifyWebApplicationFactory();
        factory.VerifierBaseTest();

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        string token = string.Empty;
        for (var attempt = 0; attempt < 12; attempt++)
        {
            using var getResponse = await client.GetAsync("/Connexion");
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
            var html = await getResponse.Content.ReadAsStringAsync();
            token = GetAntiforgeryToken(html);
        }

        for (var attempt = 0; attempt < 500; attempt++)
        {
            using var response = await SubmitLoginAsync(client, token);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var rejected = await SubmitLoginAsync(client, token);
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
    }

    /// <summary>Opération : SubmitEmptyFormAsync (RateLimitingPageTests).</summary>
    /// <param name="client">Paramètre client de type HttpClient.</param>
    /// <returns>Résultat de type Task&lt;HttpResponseMessage&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetStringAsync, Match, True, PostAsync.</remarks>
    private static async Task<HttpResponseMessage> SubmitEmptyFormAsync(
        HttpClient client)
    {
        var page = await client.GetStringAsync("/inscription");
        var tokenMatch = Regex.Match(
            page,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

        Assert.True(tokenMatch.Success, "Antiforgery token not found.");

        return await client.PostAsync(
            "/inscription",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.DisplayName"] = string.Empty,
                ["Input.Email"] = string.Empty,
                ["Input.Password"] = string.Empty,
                ["__RequestVerificationToken"] = tokenMatch.Groups[1].Value
            }));
    }

    /// <summary>Opération : SubmitLoginAsync (RateLimitingPageTests).</summary>
    /// <param name="client">Paramètre client de type HttpClient.</param>
    /// <param name="token">Paramètre token de type string.</param>
    /// <returns>Résultat de type Task&lt;HttpResponseMessage&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : PostAsync.</remarks>
    private static async Task<HttpResponseMessage> SubmitLoginAsync(
        HttpClient client,
        string token)
    {
        return await client.PostAsync(
            "/Connexion",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = "missing@example.test",
                ["Input.Password"] = "TestSecurite123!",
                ["__RequestVerificationToken"] = token
            }));
    }

    /// <summary>Consultation : GetAntiforgeryToken (RateLimitingPageTests).</summary>
    /// <param name="html">Paramètre html de type string.</param>
    /// <returns>Résultat de type string.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Match, True.</remarks>
    private static string GetAntiforgeryToken(string html)
    {
        var tokenMatch = Regex.Match(
            html,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

        Assert.True(tokenMatch.Success, "Antiforgery token not found.");
        return tokenMatch.Groups[1].Value;
    }
}