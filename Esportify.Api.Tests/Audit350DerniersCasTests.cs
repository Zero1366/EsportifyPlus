using System.Net;
using System.Text.Json;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : Audit350DerniersCasTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IClassFixture&lt;TestDatabaseFixture&gt;.</remarks>
public sealed class Audit350DerniersCasTests : IClassFixture<TestDatabaseFixture>
{
    /// <summary>Champ _fixture de type TestDatabaseFixture.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly TestDatabaseFixture _fixture;

    /// <summary>Initialise une instance de Audit350DerniersCasTests avec les dépendances indiquées par la signature.</summary>
    /// <param name="fixture">Paramètre fixture de type TestDatabaseFixture.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public Audit350DerniersCasTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    // Vérifie des pages réellement remplies, distinctes et limitées.
    // Deux tournois temporaires assurent la présence d'au moins deux résultats.
    /// <summary>Scénario de test : Tournois PaginationValide RenvoieDesPagesDistinctes.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, CreateTournamentAsync, GetAsync, Equal, Parse, ReadAsStringAsync, GetArrayLength, GetInt32, GetProperty, NotEqual, DeleteTournamentAsync.</remarks>
    [Fact]
    public async Task Tournois_PaginationValide_RenvoieDesPagesDistinctes()
    {
        using var admin = await TestApi.LoginAsync(_fixture, _fixture.Admin);
        using var player = await TestApi.LoginAsync(_fixture, _fixture.Player1);

        int? firstId = null;
        int? secondId = null;

        try
        {
            firstId = await TestApi.CreateTournamentAsync(admin, 4);
            secondId = await TestApi.CreateTournamentAsync(admin, 4);

            using var firstResponse = await player.GetAsync(
                "/api/tournaments?page=1&pageSize=1");
            using var secondResponse = await player.GetAsync(
                "/api/tournaments?page=2&pageSize=1");

            Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
            Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

            using var firstJson = JsonDocument.Parse(
                await firstResponse.Content.ReadAsStringAsync());
            using var secondJson = JsonDocument.Parse(
                await secondResponse.Content.ReadAsStringAsync());

            Assert.Equal(JsonValueKind.Array, firstJson.RootElement.ValueKind);
            Assert.Equal(JsonValueKind.Array, secondJson.RootElement.ValueKind);
            Assert.Equal(1, firstJson.RootElement.GetArrayLength());
            Assert.Equal(1, secondJson.RootElement.GetArrayLength());

            var firstPageId = firstJson.RootElement[0]
                .GetProperty("id").GetInt32();
            var secondPageId = secondJson.RootElement[0]
                .GetProperty("id").GetInt32();

            Assert.NotEqual(firstPageId, secondPageId);
        }
        finally
        {
            if (secondId.HasValue)
            {
                await TestApi.DeleteTournamentAsync(admin, secondId.Value);
            }

            if (firstId.HasValue)
            {
                await TestApi.DeleteTournamentAsync(admin, firstId.Value);
            }
        }
    }

    // La fixture possède plusieurs comptes : les pages doivent être distinctes.
    /// <summary>Scénario de test : Administration PaginationValide RenvoieDesComptesDistincts.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal, Parse, ReadAsStringAsync, GetInt32, GetProperty, True, GetArrayLength, NotEqual, GetString.</remarks>
    [Fact]
    public async Task Administration_PaginationValide_RenvoieDesComptesDistincts()
    {
        using var admin = await TestApi.LoginAsync(_fixture, _fixture.Admin);

        using var firstResponse = await admin.GetAsync(
            "/api/admin/users/paged?page=1&pageSize=1");
        using var secondResponse = await admin.GetAsync(
            "/api/admin/users/paged?page=2&pageSize=1");

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        using var firstJson = JsonDocument.Parse(
            await firstResponse.Content.ReadAsStringAsync());
        using var secondJson = JsonDocument.Parse(
            await secondResponse.Content.ReadAsStringAsync());

        var first = firstJson.RootElement;
        var second = secondJson.RootElement;

        Assert.Equal(1, first.GetProperty("pageSize").GetInt32());
        Assert.Equal(1, second.GetProperty("pageSize").GetInt32());
        // D'autres tests peuvent creer ou supprimer des comptes entre
        // les deux requetes : le total global n'est pas un instantane.
        Assert.True(first.GetProperty("total").GetInt32() >= 2);
        Assert.True(second.GetProperty("total").GetInt32() >= 2);

        var firstItems = first.GetProperty("items");
        var secondItems = second.GetProperty("items");

        Assert.Equal(1, firstItems.GetArrayLength());
        Assert.Equal(1, secondItems.GetArrayLength());
        Assert.NotEqual(
            firstItems[0].GetProperty("id").GetString(),
            secondItems[0].GetProperty("id").GetString());
    }
}