using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : AuditAdministrationTournoisApprofondiTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IClassFixture&lt;TestDatabaseFixture&gt;.</remarks>
public sealed class AuditAdministrationTournoisApprofondiTests
    : IClassFixture<TestDatabaseFixture>
{
    /// <summary>Champ _fixture de type TestDatabaseFixture.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly TestDatabaseFixture _fixture;

    /// <summary>Initialise une instance de AuditAdministrationTournoisApprofondiTests avec les dépendances indiquées par la signature.</summary>
    /// <param name="fixture">Paramètre fixture de type TestDatabaseFixture.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public AuditAdministrationTournoisApprofondiTests(
        TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Scénario de test : Administration CycleCompletSuspensionReactiver.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal, PostAsync.</remarks>
    [Fact]
    public async Task Administration_CycleCompletSuspensionReactiver()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var playerId = _fixture.Player3.Id;
        var suspendUrl = $"/api/admin/users/{playerId}/suspend";
        var reactivateUrl = $"/api/admin/users/{playerId}/reactivate";
        var suspended = false;

        try
        {
            using (var initial = await admin.GetAsync(
                $"/api/admin/users/{playerId}"))
            {
                Assert.Equal(HttpStatusCode.OK, initial.StatusCode);
            }

            using (var suspend = await admin.PostAsync(suspendUrl, null))
            {
                Assert.Equal(HttpStatusCode.OK, suspend.StatusCode);
                suspended = true;
            }

            using (var duplicate = await admin.PostAsync(suspendUrl, null))
            {
                Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
            }

            using (var reactivate = await admin.PostAsync(reactivateUrl, null))
            {
                Assert.Equal(HttpStatusCode.OK, reactivate.StatusCode);
                suspended = false;
            }

            using (var duplicate = await admin.PostAsync(reactivateUrl, null))
            {
                Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
            }
        }
        finally
        {
            // Ne pas laisser le joueur de la fixture suspendu si une
            // assertion échoue après la première suspension.
            if (suspended)
            {
                using var cleanup = await admin.PostAsync(reactivateUrl, null);
                Assert.Equal(HttpStatusCode.OK, cleanup.StatusCode);
            }
        }
    }

    /// <summary>Scénario de test : Administration ProtegeLesComptesAdministrateurs.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, PostAsync, Equal, DeleteAsync, GetAsync.</remarks>
    [Fact]
    public async Task Administration_ProtegeLesComptesAdministrateurs()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var adminId = _fixture.Admin.Id;

        using var suspend = await admin.PostAsync(
            $"/api/admin/users/{adminId}/suspend", null);

        Assert.Equal(HttpStatusCode.Conflict, suspend.StatusCode);

        using var delete = await admin.DeleteAsync(
            $"/api/admin/users/{adminId}");

        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);

        using var stillPresent = await admin.GetAsync(
            $"/api/admin/users/{adminId}");

        Assert.Equal(HttpStatusCode.OK, stillPresent.StatusCode);
    }

    /// <summary>Scénario de test : Administration OperationsSurIdentifiantInexistant Retournent404.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, ToString, NewGuid, PostAsync, Equal.</remarks>
    [Fact]
    public async Task Administration_OperationsSurIdentifiantInexistant_Retournent404()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var id = "compte-inexistant-" + Guid.NewGuid().ToString("N");

        // La lecture d'un identifiant inexistant est déjà vérifiée dans
        // AuditMetierRealisteTests. Ici, nous testons les deux mutations.
        using var suspend = await admin.PostAsync(
            $"/api/admin/users/{id}/suspend", null);

        Assert.Equal(HttpStatusCode.NotFound, suspend.StatusCode);

        using var reactivate = await admin.PostAsync(
            $"/api/admin/users/{id}/reactivate", null);

        Assert.Equal(HttpStatusCode.NotFound, reactivate.StatusCode);
    }

    /// <summary>Scénario de test : Administration RechercheTropLongue.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal.</remarks>
    [Fact]
    public async Task Administration_RechercheTropLongue()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var search = new string('A', 101);

        using var response = await admin.GetAsync(
            $"/api/admin/users/paged?search={search}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>Scénario de test : Administration AccepteRechercheDe100Caracteres.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal, Parse, ReadAsStringAsync, GetProperty.</remarks>
    [Fact]
    public async Task Administration_AccepteRechercheDe100Caracteres()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var search = new string('x', 100);

        using var response = await admin.GetAsync(
            "/api/admin/users/paged?search=" + search);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = System.Text.Json.JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Equal(
            System.Text.Json.JsonValueKind.Array,
            document.RootElement.GetProperty("items").ValueKind);
    }

    /// <summary>Scénario de test : Tournois JoueurNePeutCreerSimulation.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, PostAsJsonAsync, AddDays, Equal.</remarks>
    [Fact]
    public async Task Tournois_JoueurNePeutCreerSimulation()
    {
        using var player = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);

        using var response = await player.PostAsJsonAsync(
            "/api/tournaments",
            new
            {
                name = "Simulation non autorisee",
                description = "Refus attendu.",
                startDate = DateTime.UtcNow.AddDays(10),
                maxPlayers = 4,
                isSimulated = true
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}