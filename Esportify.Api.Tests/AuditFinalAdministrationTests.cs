using System.Net;
using System.Text.Json;
using Esportify.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : AuditFinalAdministrationTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IClassFixture&lt;TestDatabaseFixture&gt;.</remarks>
public sealed class AuditFinalAdministrationTests
    : IClassFixture<TestDatabaseFixture>
{
    /// <summary>Champ _fixture de type TestDatabaseFixture.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly TestDatabaseFixture _fixture;

    /// <summary>Initialise une instance de AuditFinalAdministrationTests avec les dépendances indiquées par la signature.</summary>
    /// <param name="fixture">Paramètre fixture de type TestDatabaseFixture.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public AuditFinalAdministrationTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Scénario de test : RechercheAdmin NInterpretePasCaracteresSpeciaux.</summary>
    /// <param name="search">Paramètre search de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : LoginAsync, EscapeDataString, GetAsync, Equal, Parse, ReadAsStringAsync, GetProperty, EnumerateArray, GetString, True, Contains.</remarks>
    [Theory]
    [InlineData("%")]
    [InlineData("_")]
    [InlineData("\\")]
    public async Task RechercheAdmin_NInterpretePasCaracteresSpeciaux(
        string search)
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var url = "/api/admin/users/paged?search=" +
            Uri.EscapeDataString(search);

        using var response = await admin.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var items = json.RootElement.GetProperty("items");

        foreach (var item in items.EnumerateArray())
        {
            var email = item.GetProperty("email").GetString() ?? "";
            var name = item.GetProperty("displayName").GetString() ?? "";

            Assert.True(
                email.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                name.Contains(search, StringComparison.OrdinalIgnoreCase),
                "La recherche a traite un caractere special comme joker.");
        }
    }

    /// <summary>Scénario de test : RechercheAdmin RetrouveComptePrecis.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, EscapeDataString, GetAsync, Equal, Parse, ReadAsStringAsync, GetProperty, Contains, EnumerateArray, GetString.</remarks>
    [Fact]
    public async Task RechercheAdmin_RetrouveComptePrecis()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var email = _fixture.Player1.Email;
        var url = "/api/admin/users/paged?search=" +
            Uri.EscapeDataString(email);

        using var response = await admin.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var items = json.RootElement.GetProperty("items");
        Assert.Contains(
            items.EnumerateArray(),
            item => item.GetProperty("id").GetString() ==
                _fixture.Player1.Id);
    }

    /// <summary>Scénario de test : DetailJoueur RetourneCompteEtIdentite.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal, Parse, ReadAsStringAsync, GetString, GetProperty.</remarks>
    [Fact]
    public async Task DetailJoueur_RetourneCompteEtIdentite()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        using var response = await admin.GetAsync(
            $"/api/admin/players/{_fixture.Player2.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Equal(
            _fixture.Player2.Id,
            json.RootElement.GetProperty("id").GetString());

        Assert.Equal(
            _fixture.Player2.Email,
            json.RootElement.GetProperty("email").GetString());
    }

    /// <summary>Scénario de test : DetailJoueur CompteAdminNestPasUnJoueur.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal.</remarks>
    [Fact]
    public async Task DetailJoueur_CompteAdminNestPasUnJoueur()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        using var response = await admin.GetAsync(
            $"/api/admin/players/{_fixture.Admin.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>Scénario de test : ReactivationAdmin EstRefusee.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, PostAsync, Equal, CreateAsyncScope, GetRequiredService, True, AnyAsync, AsNoTracking.</remarks>
    [Fact]
    public async Task ReactivationAdmin_EstRefusee()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        using var response = await admin.PostAsync(
            $"/api/admin/users/{_fixture.Admin.Id}/reactivate",
            null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.True(await db.Users.AsNoTracking()
            .AnyAsync(user => user.Id == _fixture.Admin.Id));
    }

    /// <summary>Scénario de test : SuppressionCompteProprietaire PreserveRessources.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, CreateTournamentAsync, CreateAsyncScope, GetRequiredService, SingleAsync, AsNoTracking, DeleteAsync, Equal, GetAsync, DeleteTournamentAsync.</remarks>
    [Fact]
    public async Task SuppressionCompteProprietaire_PreserveRessources()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);
        using var player = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);

        var tournamentId = await TestApi.CreateTournamentAsync(
            player, 4);

        try
        {
            await using var scope = _fixture.Factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var beforeAccount = await db.Users.AsNoTracking()
                .SingleAsync(user => user.Id == _fixture.Player1.Id);
            var beforeTournament = await db.Tournaments.AsNoTracking()
                .SingleAsync(tournament => tournament.Id == tournamentId);

            using var deletion = await admin.DeleteAsync(
                $"/api/admin/users/{_fixture.Player1.Id}");

            Assert.Equal(HttpStatusCode.Conflict, deletion.StatusCode);

            using var account = await admin.GetAsync(
                $"/api/admin/users/{_fixture.Player1.Id}");
            Assert.Equal(HttpStatusCode.OK, account.StatusCode);

            using var tournament = await admin.GetAsync(
                $"/api/tournaments/{tournamentId}");
            Assert.Equal(HttpStatusCode.OK, tournament.StatusCode);

            var afterAccount = await db.Users.AsNoTracking()
                .SingleAsync(user => user.Id == _fixture.Player1.Id);
            var afterTournament = await db.Tournaments.AsNoTracking()
                .SingleAsync(item => item.Id == tournamentId);

            Assert.Equal(beforeAccount.Email, afterAccount.Email);
            Assert.Equal(beforeAccount.UserName, afterAccount.UserName);
            Assert.Equal(beforeTournament.AdminId, afterTournament.AdminId);
            Assert.Equal(beforeTournament.MaxPlayers, afterTournament.MaxPlayers);
        }
        finally
        {
            await TestApi.DeleteTournamentAsync(admin, tournamentId);
        }
    }
}