using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

public sealed class TestDatabaseFixture : IAsyncLifetime
{
    private readonly List<string> _createdUserIds = new();
    private bool _disposed;

    public EsportifyWebApplicationFactory Factory { get; } = new();

    public TestAccount Admin { get; private set; } = null!;
    public TestAccount Player1 { get; private set; } = null!;
    public TestAccount Player2 { get; private set; } = null!;
    public TestAccount Player3 { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        // Vérifier l'isolation avant toute écriture.
        Factory.VerifierBaseTest();

        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (!db.Database.IsNpgsql())
        {
            throw new InvalidOperationException(
                "Les tests exigent PostgreSQL.");
        }

        var databaseName = db.Database.GetDbConnection().Database;
        if (!string.Equals(
                databaseName,
                "esportify_test",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Sécurité : base de test incorrecte.");
        }

        if (!await db.Database.CanConnectAsync())
        {
            throw new InvalidOperationException(
                "Impossible de joindre PostgreSQL de test.");
        }

        // La fixture ne modifie jamais le schéma.
        if ((await db.Database.GetPendingMigrationsAsync()).Any())
        {
            throw new InvalidOperationException(
                "Des migrations sont en attente dans esportify_test.");
        }

        var roles = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        await EnsureRoleExistsAsync(roles, "Player");
        await EnsureRoleExistsAsync(roles, "Admin");

        var users = scope.ServiceProvider
            .GetRequiredService<UserManager<AppUser>>();

        Admin = await CreateAccountAsync(users, "Admin");
        Player1 = await CreateAccountAsync(users, "Player");
        Player2 = await CreateAccountAsync(users, "Player");
        Player3 = await CreateAccountAsync(users, "Player");
    }

    private static async Task EnsureRoleExistsAsync(
        RoleManager<IdentityRole> roles,
        string roleName)
    {
        if (await roles.RoleExistsAsync(roleName))
        {
            return;
        }

        // Plusieurs fixtures peuvent être initialisées en parallèle.
        // Si une autre fixture a créé le rôle entre les deux appels,
        // on vérifie son existence avant de déclarer un échec.
        IdentityResult result;
        try
        {
            result = await roles.CreateAsync(new IdentityRole(roleName));
        }
        catch (DbUpdateException)
        {
            if (await RoleExistsAfterConcurrentCreationAsync(roles, roleName))
            {
                return;
            }

            throw;
        }

        if (!result.Succeeded &&
            !await RoleExistsAfterConcurrentCreationAsync(roles, roleName))
        {
            EnsureSuccess(result, "Création du rôle " + roleName);
        }
    }

    private static async Task<bool> RoleExistsAfterConcurrentCreationAsync(
        RoleManager<IdentityRole> roles,
        string roleName)
    {
        // Relit le rôle après une éventuelle création concurrente.
        return await roles.RoleExistsAsync(roleName);
    }

    public HttpClient CreateClient()
    {
        return Factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
                HandleCookies = true
            });
    }

    private async Task<TestAccount> CreateAccountAsync(
        UserManager<AppUser> users,
        string role)
    {
        var uniqueId = Guid.NewGuid().ToString("N");
        var email = $"test-{uniqueId}@example.test";
        var password = $"Test!2026Aa{uniqueId}";

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            DisplayName = role == "Admin" ? "Admin Test" : "Player Test",
            EmailConfirmed = true
        };

        var creation = await users.CreateAsync(user, password);
        EnsureSuccess(creation, "Création du compte " + role);

        // Conserver l'identifiant dès la création, même si l'attribution
        // du rôle échoue ensuite, pour permettre le nettoyage.
        _createdUserIds.Add(user.Id);

        var assignment = await users.AddToRoleAsync(user, role);
        EnsureSuccess(assignment, "Attribution du rôle " + role);

        return new TestAccount(user.Id, email, password, role);
    }

    public async Task DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        try
        {
            if (_createdUserIds.Count > 0)
            {
                await using var scope = Factory.Services.CreateAsyncScope();
                var users = scope.ServiceProvider
                    .GetRequiredService<UserManager<AppUser>>();

                foreach (var id in _createdUserIds)
                {
                    var user = await users.FindByIdAsync(id);
                    if (user is null)
                    {
                        continue;
                    }

                    var result = await users.DeleteAsync(user);
                    EnsureSuccess(result, "Nettoyage du compte de test");
                }
            }
        }
        finally
        {
            _createdUserIds.Clear();
            try
            {
                await Factory.DisposeAsync();
            }
            finally
            {
                Factory.NettoyerLiteDbTest();
            }
        }
    }

    private static void EnsureSuccess(IdentityResult result, string operation)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join(
            "; ",
            result.Errors.Select(error =>
                $"{error.Code}: {error.Description}"));

        throw new InvalidOperationException(
            $"{operation} impossible : {errors}");
    }
}

public sealed record TestAccount(
    string Id,
    string Email,
    string Password,
    string Role);