using System.Net;
using System.Text.RegularExpressions;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Esportify.Api.Tests;

public class RegistrationPageTests
{
    [Fact]
    public async Task InscriptionAfficheLesErreursUneFoisEtCreeUnPlayer()
    {
        await using var factory = new EsportifyWebApplicationFactory();
        factory.VerifierBaseTest();

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var scope = factory.Services.CreateScope();

        var users = scope.ServiceProvider
            .GetRequiredService<UserManager<AppUser>>();

        var roles = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        if (!await roles.RoleExistsAsync("Player"))
        {
            var roleResult = await roles.CreateAsync(
                new IdentityRole("Player"));

            // Une autre fixture peut avoir créé ce rôle simultanément.
            Assert.True(
                roleResult.Succeeded || await roles.RoleExistsAsync("Player"));
        }

        var existingEmail =
            $"existing-{Guid.NewGuid():N}@gmail.com";

        var existingUser = new AppUser
        {
            UserName = existingEmail,
            Email = existingEmail,
            DisplayName = "Existing Player"
        };

        const string strongPassword = "TestSecurite123!";

        var validEmail =
            $"valid-{Guid.NewGuid():N}@gmail.com";

        try
        {
            var existingResult = await users.CreateAsync(
                existingUser,
                strongPassword);

            Assert.True(existingResult.Succeeded);

            var initialPage = await client.GetStringAsync(
                "/inscription");

            Assert.Empty(GetFieldMessage(
                initialPage,
                "Input.DisplayName"));

            Assert.Empty(GetFieldMessage(
                initialPage,
                "Input.Email"));

            Assert.Empty(GetFieldMessage(
                initialPage,
                "Input.Password"));

            // Vérification des champs obligatoires.
            var emptyResponse = await SubmitAsync(
                client,
                ("Input.DisplayName", string.Empty),
                ("Input.Email", string.Empty),
                ("Input.Password", string.Empty));

            Assert.Equal(
                HttpStatusCode.OK,
                emptyResponse.StatusCode);

            Assert.Equal(
                "Le pseudonyme est obligatoire.",
                GetFieldMessage(
                    emptyResponse.Body,
                    "Input.DisplayName"));

            Assert.Equal(
                "L'adresse e-mail est obligatoire.",
                GetFieldMessage(
                    emptyResponse.Body,
                    "Input.Email"));

            Assert.Equal(
                "Le mot de passe est obligatoire.",
                GetFieldMessage(
                    emptyResponse.Body,
                    "Input.Password"));

            Assert.DoesNotContain(
                "obligatoire",
                GetSummaryText(emptyResponse.Body),
                StringComparison.OrdinalIgnoreCase);

            // Vérification d'une adresse e-mail invalide.
            var invalidEmail = await SubmitAsync(
                client,
                ("Input.DisplayName", "Valid Player"),
                ("Input.Email", "invalid-email"),
                ("Input.Password", strongPassword));

            Assert.Equal(
                HttpStatusCode.OK,
                invalidEmail.StatusCode);

            Assert.Equal(
                "Adresse e-mail invalide.",
                GetFieldMessage(
                    invalidEmail.Body,
                    "Input.Email"));

            Assert.DoesNotContain(
                "Adresse e-mail invalide.",
                GetSummaryText(invalidEmail.Body));

            // Vérification d'un mot de passe trop faible.
            var weakPassword = await SubmitAsync(
                client,
                ("Input.DisplayName", "Valid Player"),
                ("Input.Email",
                    $"weak-{Guid.NewGuid():N}@gmail.com"),
                ("Input.Password", "weak"));

            Assert.Equal(
                HttpStatusCode.OK,
                weakPassword.StatusCode);

            // La validation MinLength affiche désormais
            // l'erreur directement sous le champ Password.
            Assert.Equal(
                "Le mot de passe doit contenir au moins 12 caractères.",
                GetFieldMessage(
                    weakPassword.Body,
                    "Input.Password"));

            // Les erreurs de champs ne doivent pas être
            // répétées dans le résumé général.
            Assert.DoesNotContain(
                "12 caractères",
                GetSummaryText(weakPassword.Body),
                StringComparison.OrdinalIgnoreCase);

            // Vérification d'une adresse déjà enregistrée.
            var duplicateEmail = await SubmitAsync(
                client,
                ("Input.DisplayName", "Another Player"),
                ("Input.Email", existingEmail),
                ("Input.Password", strongPassword));

            Assert.Equal(
                HttpStatusCode.OK,
                duplicateEmail.StatusCode);

            Assert.NotEmpty(
                GetSummaryText(duplicateEmail.Body));

            Assert.Empty(GetFieldMessage(
                duplicateEmail.Body,
                "Input.Email"));

            // Vérification d'une inscription valide.
            var validResponse = await SubmitAsync(
                client,
                ("Input.DisplayName", "Valid Player"),
                ("Input.Email", validEmail),
                ("Input.Password", strongPassword));

            // L'inscription valide suit le modèle Post/Redirect/Get.
            Assert.Equal(
                HttpStatusCode.Redirect,
                validResponse.StatusCode);

            Assert.NotNull(validResponse.Location);
            var redirectPath = new Uri(
                new Uri("https://localhost"),
                validResponse.Location).AbsolutePath;

            Assert.True(
                string.Equals(
                    "/Inscription",
                    redirectPath,
                    StringComparison.OrdinalIgnoreCase),
                $"Redirection inattendue : {redirectPath}");

            // Vérifier la création réelle du compte, indépendamment du message.
            // Relire le compte avec un contexte Identity indépendant.
            using (var verifyScope = factory.Services.CreateScope())
            {
                var verifyUsers = verifyScope.ServiceProvider
                    .GetRequiredService<UserManager<AppUser>>();
                var createdUser = await verifyUsers.FindByEmailAsync(validEmail);
                Assert.NotNull(createdUser);

                Assert.True(await verifyUsers.IsInRoleAsync(createdUser, "Player"));
                Assert.False(await verifyUsers.IsInRoleAsync(createdUser, "Admin"));
                Assert.False(createdUser.EmailConfirmed);
            }

            // Le message de succès est fourni par TempData après redirection.
            using var successPage = await client.GetAsync(
                validResponse.Location);
            Assert.Equal(HttpStatusCode.OK, successPage.StatusCode);

            var successBody = await successPage.Content.ReadAsStringAsync();
            var decodedBody = WebUtility.HtmlDecode(successBody);

            Assert.Contains(
                "Compte créé",
                decodedBody,
                StringComparison.Ordinal);

            // Aucun message de validation sur les champs après succès.
            Assert.Empty(GetFieldMessage(
                successBody,
                "Input.DisplayName"));
            Assert.Empty(GetFieldMessage(
                successBody,
                "Input.Email"));
            Assert.Empty(GetFieldMessage(
                successBody,
                "Input.Password"));
            Assert.Empty(GetSummaryText(successBody));
        }
        finally
        {
            // Chaque suppression recharge le compte dans un contexte frais.
            // Ne jamais réutiliser une entité Identity suivie auparavant.
            try
            {
                await DeleteTestAccountAsync(factory, validEmail);
            }
            finally
            {
                await DeleteTestAccountAsync(factory, existingEmail);
            }
        }
    }

    private static async Task DeleteTestAccountAsync(
        EsportifyWebApplicationFactory factory,
        string email)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider
            .GetRequiredService<UserManager<AppUser>>();
        var account = await users.FindByEmailAsync(email);

        if (account is null)
        {
            return;
        }

        var deletion = await users.DeleteAsync(account);
        Assert.True(
            deletion.Succeeded,
            string.Join(", ", deletion.Errors.Select(error => error.Code)));
    }

    private static async Task<(
        HttpStatusCode StatusCode,
        string Body,
        string? Location)> SubmitAsync(
        HttpClient client,
        params (string Key, string Value)[] fields)
    {
        var page = await client.GetStringAsync(
            "/inscription");

        var tokenMatch = Regex.Match(
            page,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

        Assert.True(
            tokenMatch.Success,
            "Antiforgery token not found.");

        var formValues = fields
            .Select(field =>
                new KeyValuePair<string, string>(
                    field.Key,
                    field.Value))
            .Append(
                new KeyValuePair<string, string>(
                    "__RequestVerificationToken",
                    tokenMatch.Groups[1].Value));

        using var response = await client.PostAsync(
            "/inscription",
            new FormUrlEncodedContent(formValues));

        return (
            response.StatusCode,
            await response.Content.ReadAsStringAsync(),
            response.Headers.Location?.OriginalString);
    }

    private static string GetFieldMessage(
        string html,
        string fieldName)
    {
        var match = Regex.Match(
            html,
            $"<span[^>]*data-valmsg-for=\"{Regex.Escape(fieldName)}\"[^>]*>(.*?)</span>",
            RegexOptions.Singleline);

        Assert.True(
            match.Success,
            $"Validation span for {fieldName} not found.");

        return WebUtility.HtmlDecode(
            Regex.Replace(
                match.Groups[1].Value,
                "<[^>]+>",
                string.Empty)).Trim();
    }

    private static string GetSummaryText(string html)
    {
        var match = Regex.Match(
            html,
            "<div[^>]*role=\"alert\"[^>]*>(.*?)</div>",
            RegexOptions.Singleline);

        return match.Success
            ? WebUtility.HtmlDecode(
                Regex.Replace(
                    match.Groups[1].Value,
                    "<[^>]+>",
                    " ")).Trim()
            : string.Empty;
    }
}