using System.Net;
using System.Text.RegularExpressions;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : AuthenticationPageTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public class AuthenticationPageTests
{
    /// <summary>Scénario de test : AdministrationAnonymeEstRedirigeeVersLaPageConnexion.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : VerifierBaseTest, CreateClient, GetAsync, Equal, NotNull, Contains.</remarks>
    [Fact]
    public async Task AdministrationAnonymeEstRedirigeeVersLaPageConnexion()
    {
        await using var factory = new EsportifyWebApplicationFactory();
        factory.VerifierBaseTest();

        using var client = CreateClient(factory);
        using var response = await client.GetAsync("/Administration");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("/Connexion", response.Headers.Location.AbsolutePath);
        Assert.Contains("ReturnUrl=", response.Headers.Location.Query);
    }

    /// <summary>Scénario de test : PlayerEstRedirigeVersUnePageAccesRefuseExistante.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : InitializeAsync, LoginAsync, GetAsync, Equal, NotNull, Contains, ReadAsStringAsync.</remarks>
    [Fact]
    public async Task PlayerEstRedirigeVersUnePageAccesRefuseExistante()
    {
        await using var fixture = new TestDatabaseFixture();
        await fixture.InitializeAsync();

        using var player = await TestApi.LoginAsync(fixture, fixture.Player1);
        using var response = await player.GetAsync("/Administration");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("/AccesRefuse", response.Headers.Location.AbsolutePath);

        using var deniedPage = await player.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.Forbidden, deniedPage.StatusCode);
        Assert.Contains("Accès refusé", await deniedPage.Content.ReadAsStringAsync());
    }

    /// <summary>Scénario de test : DeconnexionEstUnPostProtegeEtEffaceLaSession.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : VerifierBaseTest, CreateClient, NewGuid, CreateUserAsync, GetStringAsync, GetAntiforgeryToken, PostAsync, LoginForm, Equal, Contains, GetAsync, DoesNotContain, DeleteUserAsync.</remarks>
    [Fact]
    public async Task DeconnexionEstUnPostProtegeEtEffaceLaSession()
    {
        await using var factory = new EsportifyWebApplicationFactory();
        factory.VerifierBaseTest();

        using var client = CreateClient(factory);
        var email = $"logout-{Guid.NewGuid():N}@example.test";
        const string password = "TestSecurite123!";
        var userId = await CreateUserAsync(factory, email, password, "Logout Test");

        try
        {
            var loginPage = await client.GetStringAsync("/Connexion");
            var loginToken = GetAntiforgeryToken(loginPage);

            using var loginResponse = await client.PostAsync(
                "/Connexion", LoginForm(email, password, loginToken));
            Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);

            var signedInPage = await client.GetStringAsync("/");
            Assert.Contains("Déconnexion", signedInPage);

            using var getLogout = await client.GetAsync("/Deconnexion");
            var pageAfterGet = await client.GetStringAsync("/");
            Assert.Contains("Déconnexion", pageAfterGet);

            using var missingTokenResponse = await client.PostAsync(
                "/Deconnexion",
                new FormUrlEncodedContent(new Dictionary<string, string>()));
            Assert.Equal(HttpStatusCode.BadRequest, missingTokenResponse.StatusCode);

            var token = GetAntiforgeryToken(pageAfterGet);
            using var logoutResponse = await client.PostAsync(
                "/Deconnexion",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = token
                }));

            Assert.Equal(HttpStatusCode.Redirect, logoutResponse.StatusCode);
            Assert.Equal("/", logoutResponse.Headers.Location?.OriginalString);

            var signedOutPage = await client.GetStringAsync("/");
            Assert.DoesNotContain("Déconnexion", signedOutPage);
            Assert.Contains("Connexion", signedOutPage);
        }
        finally
        {
            await DeleteUserAsync(factory, userId);
        }
    }

    /// <summary>Scénario de test : AncienCompteEstActivePuisVerrouilleApresCinqEchecs.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : VerifierBaseTest, CreateClient, NewGuid, CreateUserAsync, GetStringAsync, GetAntiforgeryToken, PostAsync, LoginForm, Equal, ReloadUserAsync, True, ReadAsStringAsync, Match, Trim.</remarks>
    [Fact]
    public async Task AncienCompteEstActivePuisVerrouilleApresCinqEchecs()
    {
        await using var factory = new EsportifyWebApplicationFactory();
        factory.VerifierBaseTest();

        using var client = CreateClient(factory);
        var email = $"lockout-{Guid.NewGuid():N}@example.test";
        const string password = "TestSecurite123!";
        var userId = await CreateUserAsync(
            factory, email, password, "Legacy Lockout Test", lockoutEnabled: false);

        try
        {
            var page = await client.GetStringAsync("/Connexion");
            var token = GetAntiforgeryToken(page);

            using var firstAttempt = await client.PostAsync(
                "/Connexion", LoginForm(email, "WrongPassword123!", token));
            Assert.Equal(HttpStatusCode.OK, firstAttempt.StatusCode);

            var stateAfterFirstAttempt = await ReloadUserAsync(factory, userId);
            Assert.True(stateAfterFirstAttempt.LockoutEnabled);
            Assert.Equal(1, stateAfterFirstAttempt.AccessFailedCount);

            for (var attempt = 1; attempt < 5; attempt++)
            {
                using var invalidResponse = await client.PostAsync(
                    "/Connexion", LoginForm(email, "WrongPassword123!", token));
                Assert.Equal(HttpStatusCode.OK, invalidResponse.StatusCode);
            }

            var stateAfterAttempts = await ReloadUserAsync(factory, userId);
            Assert.True(stateAfterAttempts.LockoutEnd > DateTimeOffset.UtcNow);

            using var lockedResponse = await client.PostAsync(
                "/Connexion", LoginForm(email, password, token));
            Assert.Equal(HttpStatusCode.OK, lockedResponse.StatusCode);
            var lockedHtml = await lockedResponse.Content.ReadAsStringAsync();
            var alert = Regex.Match(
                lockedHtml,
                "<div[^>]*role=\"alert\"[^>]*>(.*?)</div>",
                RegexOptions.Singleline);
            var alertText = alert.Success
                ? WebUtility.HtmlDecode(
                    Regex.Replace(alert.Groups[1].Value, "<[^>]+>", " ")).Trim()
                : "No alert rendered.";

            Assert.Contains("Connexion impossible.", alertText, StringComparison.Ordinal);

            var stateAfterCorrectPassword = await ReloadUserAsync(factory, userId);
            Assert.True(stateAfterCorrectPassword.LockoutEnd > DateTimeOffset.UtcNow);
        }
        finally
        {
            await DeleteUserAsync(factory, userId);
        }
    }

    /// <summary>Création : CreateClient (AuthenticationPageTests).</summary>
    /// <param name="factory">Paramètre factory de type EsportifyWebApplicationFactory.</param>
    /// <returns>Résultat de type HttpClient.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateClient.</remarks>
    private static HttpClient CreateClient(EsportifyWebApplicationFactory factory)
    {
        return factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = true
        });
    }

    /// <summary>Création : CreateUserAsync (AuthenticationPageTests).</summary>
    /// <param name="factory">Paramètre factory de type EsportifyWebApplicationFactory.</param>
    /// <param name="email">Paramètre email de type string.</param>
    /// <param name="password">Paramètre password de type string.</param>
    /// <param name="displayName">Paramètre displayName de type string.</param>
    /// <param name="lockoutEnabled">Paramètre lockoutEnabled de type bool.</param>
    /// <returns>Résultat de type Task&lt;string&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, CreateAsync, True, Join, Select.</remarks>
    private static async Task<string> CreateUserAsync(
        EsportifyWebApplicationFactory factory,
        string email,
        string password,
        string displayName,
        bool lockoutEnabled = true)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = displayName,
            LockoutEnabled = lockoutEnabled
        };

        var creation = await users.CreateAsync(user, password);
        Assert.True(creation.Succeeded,
            string.Join(", ", creation.Errors.Select(error => error.Code)));
        return user.Id;
    }

    /// <summary>Suppression : DeleteUserAsync (AuthenticationPageTests).</summary>
    /// <param name="factory">Paramètre factory de type EsportifyWebApplicationFactory.</param>
    /// <param name="userId">Identifiant du compte utilisateur.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, FindByIdAsync, DeleteAsync, True, Join, Select.</remarks>
    private static async Task DeleteUserAsync(
        EsportifyWebApplicationFactory factory, string userId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var persisted = await users.FindByIdAsync(userId);
        if (persisted is null)
        {
            return;
        }

        var deletion = await users.DeleteAsync(persisted);
        Assert.True(deletion.Succeeded,
            string.Join(", ", deletion.Errors.Select(error => error.Code)));
    }

    /// <summary>Consultation : GetAntiforgeryToken (AuthenticationPageTests).</summary>
    /// <param name="html">Paramètre html de type string.</param>
    /// <returns>Résultat de type string.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Match, True, HtmlDecode.</remarks>
    private static string GetAntiforgeryToken(string html)
    {
        var match = Regex.Match(
            html,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

        Assert.True(match.Success, "Antiforgery token not found.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    /// <summary>Opération : LoginForm (AuthenticationPageTests).</summary>
    /// <param name="email">Paramètre email de type string.</param>
    /// <param name="password">Paramètre password de type string.</param>
    /// <param name="token">Paramètre token de type string.</param>
    /// <returns>Résultat de type FormUrlEncodedContent.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static FormUrlEncodedContent LoginForm(
        string email, string password, string token)
    {
        return new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["Input.Password"] = password,
            ["__RequestVerificationToken"] = token
        });
    }

    /// <summary>Opération : ReloadUserAsync (AuthenticationPageTests).</summary>
    /// <param name="factory">Paramètre factory de type EsportifyWebApplicationFactory.</param>
    /// <param name="userId">Identifiant du compte utilisateur.</param>
    /// <returns>Résultat de type Task&lt;AppUser&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, FindByIdAsync.</remarks>
    private static async Task<AppUser> ReloadUserAsync(
        EsportifyWebApplicationFactory factory, string userId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        return await users.FindByIdAsync(userId)
            ?? throw new InvalidOperationException("Test user not found.");
    }
}