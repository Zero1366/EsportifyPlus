using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : AdministrationSecurityTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public class AdministrationSecurityTests
{
    /// <summary>Scénario de test : NouveauJoueur NePeutPasDevenirAdmin.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : VerifierBaseTest, CreateScope, GetRequiredService, RoleExistsAsync, CreateAsync, True, CreateClient, GetAsync, EnsureSuccessStatusCode, Parse, ReadAsStringAsync, GetString, GetProperty, False.</remarks>
    [Fact]
    public async Task NouveauJoueur_NePeutPasDevenirAdmin()
    {
        await using var factory = new EsportifyWebApplicationFactory();
        factory.VerifierBaseTest();

        // Préparer les rôles sans conflit entre les fixtures de test.
        foreach (var role in new[] { "Player", "Admin" })
        {
            using var scope = factory.Services.CreateScope();

            var roles = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            if (await roles.RoleExistsAsync(role))
            {
                continue;
            }

            IdentityResult result;

            try
            {
                result = await roles.CreateAsync(new IdentityRole(role));
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is PostgresException postgres &&
                postgres.SqlState == "23505" &&
                postgres.ConstraintName == "RoleNameIndex")
            {
                using var verificationScope = factory.Services.CreateScope();

                var verificationRoles = verificationScope.ServiceProvider
                    .GetRequiredService<RoleManager<IdentityRole>>();

                if (!await verificationRoles.RoleExistsAsync(role))
                {
                    throw;
                }

                continue;
            }

            if (!result.Succeeded)
            {
                using var verificationScope = factory.Services.CreateScope();

                var verificationRoles = verificationScope.ServiceProvider
                    .GetRequiredService<RoleManager<IdentityRole>>();

                var duplicateRole = result.Errors.Any(
                    error => error.Code == "DuplicateRoleName");

                Assert.True(
                    duplicateRole &&
                    await verificationRoles.RoleExistsAsync(role));
            }
        }

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                HandleCookies = true,
                AllowAutoRedirect = false
            });

        using var csrfResponse = await client.GetAsync("/api/security/csrf");
        csrfResponse.EnsureSuccessStatusCode();

        using var csrfJson = JsonDocument.Parse(
            await csrfResponse.Content.ReadAsStringAsync());
        var token = csrfJson.RootElement.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));

        var email = $"joueur-{Guid.NewGuid():N}@gmail.com";
        const string password = "TestSecurite123!";

        try
        {
            using (var request = new HttpRequestMessage(
                HttpMethod.Post, "/api/auth/register"))
            {
                request.Headers.Add("X-CSRF-TOKEN", token);
                request.Content = JsonContent.Create(new
                {
                    Email = email,
                    Password = password,
                    DisplayName = "Joueur Test"
                });

                using var registration = await client.SendAsync(request);
                Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
            }

            // Vérifier la création et les rôles via le vrai UserManager.
            // Confirmer le compte avec un vrai jeton Identity pour permettre
            // une connexion HTTP, sans dépendre de la livraison d'un e-mail.
            using (var scope = factory.Services.CreateScope())
            {
                var users = scope.ServiceProvider
                    .GetRequiredService<UserManager<AppUser>>();

                var user = await users.FindByEmailAsync(email);
                Assert.NotNull(user);
                Assert.True(await users.IsInRoleAsync(user, "Player"));
                Assert.False(await users.IsInRoleAsync(user, "Admin"));

                var confirmationToken =
                    await users.GenerateEmailConfirmationTokenAsync(user);
                var confirmation =
                    await users.ConfirmEmailAsync(user, confirmationToken);
                Assert.True(confirmation.Succeeded);
            }

            // Se connecter réellement : cookie Identity et jeton CSRF.
            using (var request = new HttpRequestMessage(
                HttpMethod.Post, "/api/auth/Login"))
            {
                request.Headers.Add("X-CSRF-TOKEN", token);
                request.Content = JsonContent.Create(new
                {
                    Email = email,
                    Password = password
                });

                using var login = await client.SendAsync(request);
                Assert.Equal(HttpStatusCode.OK, login.StatusCode);
            }

            // Vérifier que la requête est authentifiée (et non anonyme).
            using (var me = await client.GetAsync("/api/auth/me"))
            {
                Assert.Equal(HttpStatusCode.OK, me.StatusCode);

                using var document = JsonDocument.Parse(
                    await me.Content.ReadAsStringAsync());

                var roles = document.RootElement.GetProperty("roles");
                Assert.Contains(roles.EnumerateArray(),
                    role => role.GetString() == "Player");
                Assert.DoesNotContain(roles.EnumerateArray(),
                    role => role.GetString() == "Admin");
            }

            // Joueur CONNECTÉ : l'accès au rôle Admin est interdit.
            using var adminResponse =
                await client.GetAsync("/api/auth/admin-test");
            Assert.Equal(HttpStatusCode.Forbidden, adminResponse.StatusCode);
        }
        finally
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var users = scope.ServiceProvider
                .GetRequiredService<UserManager<AppUser>>();

            var user = await users.FindByEmailAsync(email);
            if (user is not null)
            {
                var deletion = await users.DeleteAsync(user);
                Assert.True(deletion.Succeeded);
            }
        }
    }
}
