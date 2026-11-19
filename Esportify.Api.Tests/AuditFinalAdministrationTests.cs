using System.Net;
using System.Text.Json;
using Esportify.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

public sealed class AuditFinalAdministrationTests
    : IClassFixture<TestDatabaseFixture>
{
    private readonly TestDatabaseFixture _fixture;

    public AuditFinalAdministrationTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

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

    [Fact]
    public async Task DetailJoueur_CompteAdminNestPasUnJoueur()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        using var response = await admin.GetAsync(
            $"/api/admin/players/{_fixture.Admin.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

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