using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Esportify.Api.Tests;

public sealed class AccountRecoveryHttpIntegrationTests
{
    private const string InitialPassword = "InitialPassword123!";
    private const string NewPassword = "NewPassword123!";

    [Fact]
    public async Task MotDePasseOublie_CompteConfirme_EnvoieUnLienEtNeRevelePasLesComptes()
    {
        await using var factory = new EsportifyWebApplicationFactory();
        factory.VerifierBaseTest();
        using var client = CreateClient(factory);
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var sender = scope.ServiceProvider.GetRequiredService<TestEmailSender>();
        var user = await CreateUserAsync(users, confirmed: true);

        try
        {
            using var knownResponse = await PostFormAsync(
                client, "/MotDePasseOublie", ("Input.Email", user.Email!));
            Assert.Equal(HttpStatusCode.Redirect, knownResponse.StatusCode);
            Assert.Equal("/MotDePasseOublie", knownResponse.Headers.Location?.OriginalString);

            var email = Assert.Single(sender.Messages);
            Assert.Equal(user.Email, email.Recipient);
            Assert.Contains("ReinitialiserMotDePasse", email.Body);
            Assert.Contains("userId=", email.Body);
            Assert.Contains("code=", email.Body);

            using var knownPage = await client.GetAsync("/MotDePasseOublie");
            Assert.Equal(HttpStatusCode.OK, knownPage.StatusCode);
            var knownHtml = await knownPage.Content.ReadAsStringAsync();
            Assert.Contains("Si un compte confirmé correspond", knownHtml);

            using var unknownResponse = await PostFormAsync(
                client, "/MotDePasseOublie",
                ("Input.Email", $"absent-{Guid.NewGuid():N}@example.test"));
            Assert.Equal(knownResponse.StatusCode, unknownResponse.StatusCode);
            Assert.Equal(knownResponse.Headers.Location?.OriginalString,
                unknownResponse.Headers.Location?.OriginalString);
            Assert.Single(sender.Messages);

            using var unknownPage = await client.GetAsync("/MotDePasseOublie");
            var unknownHtml = await unknownPage.Content.ReadAsStringAsync();
            Assert.Contains("Si un compte confirmé correspond", unknownHtml);
        }
        finally
        {
            await DeleteUserAsync(factory.Services, user);
        }
    }

    [Fact]
    public async Task ReinitialiserMotDePasse_RejetteJetonInvalidePuisModifieMotDePasse()
    {
        await using var factory = new EsportifyWebApplicationFactory();
        factory.VerifierBaseTest();
        using var client = CreateClient(factory);
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = await CreateUserAsync(users, confirmed: true);

        try
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var url = "/ReinitialiserMotDePasse?userId=" +
                Uri.EscapeDataString(user.Id) + "&code=" + Uri.EscapeDataString(code);

            using var invalidResponse = await PostFormAsync(client, url,
                ("UserId", user.Id),
                ("Code", WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes("invalid-token"))),
                ("Input.Password", NewPassword),
                ("Input.ConfirmPassword", NewPassword));
            Assert.Equal(HttpStatusCode.OK, invalidResponse.StatusCode);
            Assert.Contains("invalide ou expiré",
                WebUtility.HtmlDecode(await invalidResponse.Content.ReadAsStringAsync()));
            using (var invalidScope = factory.Services.CreateScope())
            {
                var invalidUsers = invalidScope.ServiceProvider
                    .GetRequiredService<UserManager<AppUser>>();

                var unchangedUser = await invalidUsers.FindByIdAsync(user.Id)
                    ?? throw new InvalidOperationException(
                        "Compte introuvable après le jeton invalide.");

                Assert.True(await invalidUsers.CheckPasswordAsync(
                    unchangedUser, InitialPassword));
            }

            using var validResponse = await PostFormAsync(client, url,
                ("UserId", user.Id),
                ("Code", code),
                ("Input.Password", NewPassword),
                ("Input.ConfirmPassword", NewPassword));
            Assert.Equal(HttpStatusCode.OK, validResponse.StatusCode);
            Assert.Contains("Mot de passe modifié",
                WebUtility.HtmlDecode(await validResponse.Content.ReadAsStringAsync()));
            using (var verificationScope = factory.Services.CreateScope())
            {
                var verificationUsers = verificationScope.ServiceProvider
                    .GetRequiredService<UserManager<AppUser>>();

                var updatedUser = await verificationUsers.FindByIdAsync(user.Id)
                    ?? throw new InvalidOperationException(
                        "Compte introuvable après réinitialisation.");

                Assert.True(await verificationUsers.CheckPasswordAsync(
                    updatedUser, NewPassword));

                Assert.False(await verificationUsers.CheckPasswordAsync(
                    updatedUser, InitialPassword));
            }

            using var reusedResponse = await PostFormAsync(client, url,
                ("UserId", user.Id),
                ("Code", code),
                ("Input.Password", InitialPassword),
                ("Input.ConfirmPassword", InitialPassword));
            Assert.Equal(HttpStatusCode.OK, reusedResponse.StatusCode);
            Assert.Contains("invalide ou expiré",
                WebUtility.HtmlDecode(await reusedResponse.Content.ReadAsStringAsync()));
            using (var finalScope = factory.Services.CreateScope())
            {
                var finalUsers = finalScope.ServiceProvider
                    .GetRequiredService<UserManager<AppUser>>();

                var finalUser = await finalUsers.FindByIdAsync(user.Id)
                    ?? throw new InvalidOperationException(
                        "Compte introuvable après la tentative de réutilisation du jeton.");

                Assert.True(await finalUsers.CheckPasswordAsync(
                    finalUser, NewPassword));

                Assert.False(await finalUsers.CheckPasswordAsync(
                    finalUser, InitialPassword));
            }
        }
        finally
        {
            await DeleteUserAsync(factory.Services, user);
        }
    }

    [Fact]
    public async Task RenvoyerConfirmation_EnvoieSeulementPourCompteNonConfirme()
    {
        await using var factory = new EsportifyWebApplicationFactory();
        factory.VerifierBaseTest();
        using var client = CreateClient(factory);
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var sender = scope.ServiceProvider.GetRequiredService<TestEmailSender>();
        var pending = await CreateUserAsync(users, confirmed: false);
        AppUser? confirmed = null;

        try
        {
            confirmed = await CreateUserAsync(users, confirmed: true);

            using var pendingResponse = await PostFormAsync(
                client, "/RenvoyerConfirmation", ("Input.Email", pending.Email!));
            Assert.Equal(HttpStatusCode.Redirect, pendingResponse.StatusCode);
            Assert.Equal("/RenvoyerConfirmation", pendingResponse.Headers.Location?.OriginalString);
            var sentEmail = Assert.Single(sender.Messages);
            Assert.Equal(pending.Email, sentEmail.Recipient);
            Assert.Contains("ConfirmerEmail", sentEmail.Body);

            using var successPage = await client.GetAsync("/RenvoyerConfirmation");
            Assert.Contains("Si un compte non confirmé correspond",
                await successPage.Content.ReadAsStringAsync());

            using var confirmedResponse = await PostFormAsync(
                client, "/RenvoyerConfirmation", ("Input.Email", confirmed.Email!));
            Assert.Equal(pendingResponse.StatusCode, confirmedResponse.StatusCode);
            Assert.Equal(pendingResponse.Headers.Location?.OriginalString,
                confirmedResponse.Headers.Location?.OriginalString);
            Assert.Single(sender.Messages);

            using var unknownResponse = await PostFormAsync(
                client, "/RenvoyerConfirmation",
                ("Input.Email", $"absent-{Guid.NewGuid():N}@example.test"));
            Assert.Equal(pendingResponse.StatusCode, unknownResponse.StatusCode);
            Assert.Single(sender.Messages);
        }
        finally
        {
            if (confirmed is not null)
            {
                await DeleteUserAsync(factory.Services, confirmed);
            }
            await DeleteUserAsync(factory.Services, pending);
        }
    }

    private static HttpClient CreateClient(EsportifyWebApplicationFactory factory)
    {
        return factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    private static async Task<AppUser> CreateUserAsync(
        UserManager<AppUser> users, bool confirmed)
    {
        var email = $"recovery-{Guid.NewGuid():N}@example.test";
        var user = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = confirmed,
            DisplayName = "Recovery Test",
            LockoutEnabled = true
        };

        var result = await users.CreateAsync(user, InitialPassword);
        Assert.True(result.Succeeded,
            string.Join(", ", result.Errors.Select(error => error.Code)));
        return user;
    }

    private static async Task DeleteUserAsync(
        IServiceProvider services,
        AppUser user)
    {
        using var scope = services.CreateScope();

        var freshUsers = scope.ServiceProvider
            .GetRequiredService<UserManager<AppUser>>();

        var persisted = await freshUsers.FindByIdAsync(user.Id);

        if (persisted is null)
        {
            return;
        }

        var result = await freshUsers.DeleteAsync(persisted);

        Assert.True(
            result.Succeeded,
            string.Join(", ", result.Errors.Select(error => error.Code)));
    }

    private static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client,
        string url,
        params (string Name, string Value)[] fields)
    {
        using var getResponse = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var page = await getResponse.Content.ReadAsStringAsync();
        var match = Regex.Match(page,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(match.Success, "Jeton antiforgery introuvable.");

        var values = fields.Select(field =>
            new KeyValuePair<string, string>(field.Name, field.Value))
            .Append(new KeyValuePair<string, string>(
                "__RequestVerificationToken", WebUtility.HtmlDecode(match.Groups[1].Value)));

        using var form = new FormUrlEncodedContent(values);
        return await client.PostAsync(url, form);
    }
}