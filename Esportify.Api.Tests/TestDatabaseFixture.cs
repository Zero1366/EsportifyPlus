using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : TestDatabaseFixture.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IAsyncLifetime.</remarks>
public sealed class TestDatabaseFixture : IAsyncLifetime
{
    /// <summary>Champ _createdUserIds de type List&lt;string&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly List<string> _createdUserIds = new();
    /// <summary>Champ _disposed de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private bool _disposed;

    /// <summary>Propriété Factory de type EsportifyWebApplicationFactory.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get.</remarks>
    public EsportifyWebApplicationFactory Factory { get; } = new();

    /// <summary>Propriété Admin de type TestAccount.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public TestAccount Admin { get; private set; } = null!;
    /// <summary>Propriété Player1 de type TestAccount.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public TestAccount Player1 { get; private set; } = null!;
    /// <summary>Propriété Player2 de type TestAccount.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public TestAccount Player2 { get; private set; } = null!;
    /// <summary>Propriété Player3 de type TestAccount.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public TestAccount Player3 { get; private set; } = null!;

    /// <summary>Opération : InitializeAsync (TestDatabaseFixture).</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : VerifierBaseTest, CreateAsyncScope, GetRequiredService, IsNpgsql, GetDbConnection, Equals, CanConnectAsync, Any, GetPendingMigrationsAsync, EnsureRoleExistsAsync, CreateAccountAsync.</remarks>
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

    /// <summary>Opération : EnsureRoleExistsAsync (TestDatabaseFixture).</summary>
    /// <param name="roles">Paramètre roles de type RoleManager&lt;IdentityRole&gt;.</param>
    /// <param name="roleName">Paramètre roleName de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : RoleExistsAsync, CreateAsync, RoleExistsAfterConcurrentCreationAsync, EnsureSuccess.</remarks>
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

    /// <summary>Opération : RoleExistsAfterConcurrentCreationAsync (TestDatabaseFixture).</summary>
    /// <param name="roles">Paramètre roles de type RoleManager&lt;IdentityRole&gt;.</param>
    /// <param name="roleName">Paramètre roleName de type string.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : RoleExistsAsync.</remarks>
    private static async Task<bool> RoleExistsAfterConcurrentCreationAsync(
        RoleManager<IdentityRole> roles,
        string roleName)
    {
        // Relit le rôle après une éventuelle création concurrente.
        return await roles.RoleExistsAsync(roleName);
    }

    /// <summary>Création : CreateClient (TestDatabaseFixture).</summary>
    /// <returns>Résultat de type HttpClient.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateClient.</remarks>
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

    /// <summary>Création : CreateAccountAsync (TestDatabaseFixture).</summary>
    /// <param name="users">Paramètre users de type UserManager&lt;AppUser&gt;.</param>
    /// <param name="role">Paramètre role de type string.</param>
    /// <returns>Résultat de type Task&lt;TestAccount&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToString, NewGuid, CreateAsync, EnsureSuccess, Add, AddToRoleAsync.</remarks>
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

    /// <summary>Opération : DisposeAsync (TestDatabaseFixture).</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, FindByIdAsync, DeleteAsync, EnsureSuccess, Clear, DisposeAsync, NettoyerLiteDbTest.</remarks>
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

    /// <summary>Opération : EnsureSuccess (TestDatabaseFixture).</summary>
    /// <param name="result">Paramètre result de type IdentityResult.</param>
    /// <param name="operation">Paramètre operation de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Join, Select.</remarks>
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

/// <summary>Type d’enregistrement TestAccount.</summary>
/// <param name="Id">Paramètre Id de type string.</param>
/// <param name="Email">Paramètre Email de type string.</param>
/// <param name="Password">Paramètre Password de type string.</param>
/// <param name="Role">Paramètre Role de type string.</param>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public sealed record TestAccount(
    string Id,
    string Email,
    string Password,
    string Role);