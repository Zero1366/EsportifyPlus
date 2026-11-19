using System.Net;
using System.Text.RegularExpressions;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

public class AuthenticationPageTests
{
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

    private static HttpClient CreateClient(EsportifyWebApplicationFactory factory)
    {
        return factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = true
        });
    }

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

    private static string GetAntiforgeryToken(string html)
    {
        var match = Regex.Match(
            html,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

        Assert.True(match.Success, "Antiforgery token not found.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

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

    private static async Task<AppUser> ReloadUserAsync(
        EsportifyWebApplicationFactory factory, string userId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        return await users.FindByIdAsync(userId)
            ?? throw new InvalidOperationException("Test user not found.");
    }
}