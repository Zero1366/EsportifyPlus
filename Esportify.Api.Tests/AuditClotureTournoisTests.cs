using System.Net;
using System.Net.Http.Json;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : AuditClotureTournoisTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IClassFixture&lt;TestDatabaseFixture&gt;.</remarks>
public sealed class AuditClotureTournoisTests
    : IClassFixture<TestDatabaseFixture>
{
    /// <summary>Champ _fixture de type TestDatabaseFixture.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly TestDatabaseFixture _fixture;

    /// <summary>Initialise une instance de AuditClotureTournoisTests avec les dépendances indiquées par la signature.</summary>
    /// <param name="fixture">Paramètre fixture de type TestDatabaseFixture.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public AuditClotureTournoisTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Opération : ValidResult (AuditClotureTournoisTests).</summary>
    /// <returns>Résultat de type object.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static object ValidResult() => new
    {
        teamOneName = "Alpha",
        teamTwoName = "Omega",
        teamOneScore = 5,
        teamTwoScore = 3,
        matchDurationMinutes = 45,
        mvpPlayerName = "Joueur MVP",
        roundsPlayed = 8
    };

    /// <summary>Création : CreateStartedTournamentAsync (AuditClotureTournoisTests).</summary>
    /// <returns>Résultat de type Task&lt;int&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, AddHours, Add, SaveChangesAsync.</remarks>
    private async Task<int> CreateStartedTournamentAsync()
    {
        await using var scope = _fixture.Factory.Services
            .CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var item = new Tournament
        {
            Name = "Test cloture",
            Description = "Tournoi temporaire pour tester la cloture.",
            AdminId = _fixture.Admin.Id,
            IsOfficial = true,
            IsSimulated = false,
            StartDate = DateTime.UtcNow.AddHours(-2),
            MaxPlayers = 4
        };

        db.Tournaments.Add(item);
        await db.SaveChangesAsync();

        return item.Id;
    }

    /// <summary>Suppression : DeleteOwnTournamentAsync (AuditClotureTournoisTests).</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, FindAsync, Remove, SaveChangesAsync.</remarks>
    private async Task DeleteOwnTournamentAsync(int id)
    {
        await using var scope = _fixture.Factory.Services
            .CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var item = await db.Tournaments.FindAsync(id);

        if (item is not null)
        {
            db.Tournaments.Remove(item);
            await db.SaveChangesAsync();
        }
    }

    /// <summary>Opération : ReadTournamentAsync (AuditClotureTournoisTests).</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <returns>Résultat de type Task&lt;Tournament&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, SingleAsync, AsNoTracking.</remarks>
    private async Task<Tournament> ReadTournamentAsync(int id)
    {
        await using var scope = _fixture.Factory.Services
            .CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        return await db.Tournaments.AsNoTracking()
            .SingleAsync(t => t.Id == id);
    }

    /// <summary>Opération : AssertNotCompleted (AuditClotureTournoisTests).</summary>
    /// <param name="tournament">Paramètre tournament de type Tournament.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : False, Null.</remarks>
    private static void AssertNotCompleted(Tournament tournament)
    {
        Assert.False(tournament.IsCompleted);
        Assert.Null(tournament.CompletedAt);
        Assert.Null(tournament.TeamOneName);
        Assert.Null(tournament.TeamTwoName);
    }

    /// <summary>Scénario de test : RefuseClotureAvantDebut.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, CreateTournamentAsync, PostAsJsonAsync, ValidResult, Equal, AssertNotCompleted, ReadTournamentAsync, DeleteOwnTournamentAsync.</remarks>
    [Fact]
    public async Task RefuseClotureAvantDebut()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var id = await TestApi.CreateTournamentAsync(admin, 4);

        try
        {
            using var response = await admin.PostAsJsonAsync(
                $"/api/tournaments/{id}/complete",
                ValidResult());

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            AssertNotCompleted(await ReadTournamentAsync(id));
        }
        finally
        {
            await DeleteOwnTournamentAsync(id);
        }
    }

    /// <summary>Scénario de test : RefuseClotureParAutreJoueur.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, CreateStartedTournamentAsync, PostAsJsonAsync, ValidResult, Equal, AssertNotCompleted, ReadTournamentAsync, DeleteOwnTournamentAsync.</remarks>
    [Fact]
    public async Task RefuseClotureParAutreJoueur()
    {
        using var player = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);

        var id = await CreateStartedTournamentAsync();

        try
        {
            using var response = await player.PostAsJsonAsync(
                $"/api/tournaments/{id}/complete",
                ValidResult());

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            AssertNotCompleted(await ReadTournamentAsync(id));
        }
        finally
        {
            await DeleteOwnTournamentAsync(id);
        }
    }

    /// <summary>Scénario de test : RefuseDeuxEquipesIdentiques.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, CreateStartedTournamentAsync, PostAsJsonAsync, Equal, AssertNotCompleted, ReadTournamentAsync, DeleteOwnTournamentAsync.</remarks>
    [Fact]
    public async Task RefuseDeuxEquipesIdentiques()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var id = await CreateStartedTournamentAsync();

        try
        {
            using var response = await admin.PostAsJsonAsync(
                $"/api/tournaments/{id}/complete",
                new
                {
                    teamOneName = "Alpha",
                    teamTwoName = "alpha",
                    teamOneScore = 5,
                    teamTwoScore = 3,
                    matchDurationMinutes = 45,
                    roundsPlayed = 8
                });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            AssertNotCompleted(await ReadTournamentAsync(id));
        }
        finally
        {
            await DeleteOwnTournamentAsync(id);
        }
    }

    /// <summary>Scénario de test : ClotureArchiveEtSuppressionAdmin.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, CreateStartedTournamentAsync, PostAsJsonAsync, ValidResult, Equal, ReadTournamentAsync, True, NotNull, DeleteAsync, CreateAsyncScope, GetRequiredService, False, AnyAsync, AsNoTracking.</remarks>
    [Fact]
    public async Task ClotureArchiveEtSuppressionAdmin()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var id = await CreateStartedTournamentAsync();

        try
        {
            using (var complete = await admin.PostAsJsonAsync(
                $"/api/tournaments/{id}/complete",
                ValidResult()))
            {
                Assert.Equal(HttpStatusCode.OK, complete.StatusCode);
            }

            var completed = await ReadTournamentAsync(id);
            Assert.True(completed.IsCompleted);
            Assert.NotNull(completed.CompletedAt);
            Assert.Equal("Alpha", completed.TeamOneName);
            Assert.Equal("Omega", completed.TeamTwoName);
            Assert.Equal(5, completed.TeamOneScore);
            Assert.Equal(3, completed.TeamTwoScore);
            Assert.Equal(45, completed.MatchDurationMinutes);
            Assert.Equal(8, completed.RoundsPlayed);
            Assert.Equal("Joueur MVP", completed.MvpPlayerName);

            using (var duplicate = await admin.PostAsJsonAsync(
                $"/api/tournaments/{id}/complete",
                ValidResult()))
            {
                Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
            }

            var afterDuplicate = await ReadTournamentAsync(id);
            Assert.Equal(completed.CompletedAt, afterDuplicate.CompletedAt);
            Assert.Equal(completed.TeamOneName, afterDuplicate.TeamOneName);
            Assert.Equal(completed.TeamTwoName, afterDuplicate.TeamTwoName);
            Assert.Equal(completed.TeamOneScore, afterDuplicate.TeamOneScore);
            Assert.Equal(completed.TeamTwoScore, afterDuplicate.TeamTwoScore);
            Assert.Equal(completed.MatchDurationMinutes, afterDuplicate.MatchDurationMinutes);
            Assert.Equal(completed.RoundsPlayed, afterDuplicate.RoundsPlayed);
            Assert.Equal(completed.MvpPlayerName, afterDuplicate.MvpPlayerName);

            using (var archive = await admin.DeleteAsync(
                $"/api/tournaments/{id}/archive"))
            {
                Assert.Equal(HttpStatusCode.NoContent, archive.StatusCode);
            }

            await using var verifyScope = _fixture.Factory.Services
                .CreateAsyncScope();

            var verifyDb = verifyScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            Assert.False(await verifyDb.Tournaments.AsNoTracking()
                .AnyAsync(t => t.Id == id));
            Assert.False(await verifyDb.TournamentRegistrations.AsNoTracking()
                .AnyAsync(r => r.TournamentId == id));
        }
        finally
        {
            await DeleteOwnTournamentAsync(id);
        }
    }
}