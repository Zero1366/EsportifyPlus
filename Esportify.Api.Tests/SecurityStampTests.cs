using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : SecurityStampTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public class SecurityStampTests
{
    /// <summary>Scénario de test : SessionEstRevoqueeApresChangementDuSecurityStamp.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : VerifierBaseTest, WithWebHostBuilder, ConfigureTestServices, PostConfigure, CreateClient, NewGuid, CreateScope, GetRequiredService, CreateAsync, True, Join, Select, GetAsync, Equal.</remarks>
    [Fact]
    public async Task SessionEstRevoqueeApresChangementDuSecurityStamp()
    {
        await using var baseFactory = new EsportifyWebApplicationFactory();
        baseFactory.VerifierBaseTest();

        // La production conserve son intervalle d'une minute.
        // Pour ce test uniquement, chaque requete valide le SecurityStamp :
        // on controle ainsi la revocation sans attendre artificiellement.
        using var factory = baseFactory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.PostConfigure<SecurityStampValidatorOptions>(options =>
                    options.ValidationInterval = TimeSpan.Zero)));

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        var email = $"test-{Guid.NewGuid():N}@example.test";
        const string password = "TestSecurite123!";
        string? userId = null;

        try
        {
            // Creer un utilisateur de test isole dans esportify_test.
            using (var scope = factory.Services.CreateScope())
            {
                var users = scope.ServiceProvider
                    .GetRequiredService<UserManager<AppUser>>();

                var user = new AppUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    DisplayName = "Test Session"
                };

                var creation = await users.CreateAsync(user, password);
                Assert.True(creation.Succeeded,
                    string.Join(", ", creation.Errors.Select(e => e.Code)));
                userId = user.Id;
            }

            using var csrfResponse = await client.GetAsync("/api/security/csrf");
            Assert.Equal(HttpStatusCode.OK, csrfResponse.StatusCode);

            using var csrfJson = JsonDocument.Parse(
                await csrfResponse.Content.ReadAsStringAsync());
            var csrfToken = csrfJson.RootElement
                .GetProperty("token").GetString();
            Assert.False(string.IsNullOrWhiteSpace(csrfToken));

            using var loginRequest = new HttpRequestMessage(
                HttpMethod.Post, "/api/auth/login");
            loginRequest.Headers.Add("X-CSRF-TOKEN", csrfToken);
            loginRequest.Content = JsonContent.Create(new
            {
                Email = email,
                Password = password
            });

            using var loginResponse = await client.SendAsync(loginRequest);
            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            using var before = await client.GetAsync("/api/auth/me");
            Assert.Equal(HttpStatusCode.OK, before.StatusCode);

            // Changement effectif du SecurityStamp dans un autre scope.
            using (var scope = factory.Services.CreateScope())
            {
                var users = scope.ServiceProvider
                    .GetRequiredService<UserManager<AppUser>>();
                var user = await users.FindByIdAsync(userId!);
                Assert.NotNull(user);

                var update = await users.UpdateSecurityStampAsync(user);
                Assert.True(update.Succeeded,
                    string.Join(", ", update.Errors.Select(e => e.Code)));
            }

            // Le validateur ayant un intervalle nul pour ce test,
            // le cookie precedent doit desormais etre refuse.
            using var after = await client.GetAsync("/api/auth/me");
            Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
        }
        finally
        {
            if (userId is not null)
            {
                using var scope = factory.Services.CreateScope();
                var users = scope.ServiceProvider
                    .GetRequiredService<UserManager<AppUser>>();
                var user = await users.FindByIdAsync(userId);

                if (user is not null)
                {
                    var deletion = await users.DeleteAsync(user);
                    Assert.True(deletion.Succeeded,
                        string.Join(", ", deletion.Errors.Select(e => e.Code)));
                }
            }
        }
    }
}