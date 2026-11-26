
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Esportify.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : AuditDemonstrationsTournoisTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IClassFixture&lt;TestDatabaseFixture&gt;.</remarks>
public sealed class AuditDemonstrationsTournoisTests
    : IClassFixture<TestDatabaseFixture>
{
    /// <summary>Champ _fixture de type TestDatabaseFixture.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly TestDatabaseFixture _fixture;

    /// <summary>Initialise une instance de AuditDemonstrationsTournoisTests avec les dépendances indiquées par la signature.</summary>
    /// <param name="fixture">Paramètre fixture de type TestDatabaseFixture.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public AuditDemonstrationsTournoisTests(
        TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Opération : ReadIdAsync (AuditDemonstrationsTournoisTests).</summary>
    /// <param name="response">Paramètre response de type HttpResponseMessage.</param>
    /// <returns>Résultat de type Task&lt;int&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ReadAsStringAsync, True, Parse, GetInt32, GetProperty.</remarks>
    private static async Task<int> ReadIdAsync(
        HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            $"HTTP {(int)response.StatusCode} : {body}");

        using var document = JsonDocument.Parse(body);

        return document.RootElement
            .GetProperty("id")
            .GetInt32();
    }

    /// <summary>Suppression : DeleteCreatedTournamentAsync (AuditDemonstrationsTournoisTests).</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, FindAsync, Remove, SaveChangesAsync.</remarks>
    private async Task DeleteCreatedTournamentAsync(int id)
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

    /// <summary>Scénario de test : DemoImmediate CreeUnResultatArchive.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, PostAsync, ReadIdAsync, CreateAsyncScope, GetRequiredService, SingleAsync, AsNoTracking, True, NotNull, Equal, False, IsNullOrWhiteSpace, NotEqual, InRange.</remarks>
    [Fact]
    public async Task DemoImmediate_CreeUnResultatArchive()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        int? id = null;

        try
        {
            using var response = await admin.PostAsync(
                "/api/tournaments/demo-immediate", null);

            id = await ReadIdAsync(response);

            await using var scope = _fixture.Factory.Services
                .CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var tournament = await db.Tournaments
                .AsNoTracking()
                .SingleAsync(item => item.Id == id.Value);

            Assert.True(tournament.IsOfficial);
            Assert.True(tournament.IsSimulated);
            Assert.True(tournament.IsCompleted);
            Assert.NotNull(tournament.CompletedAt);
            Assert.Equal(
                tournament.MaxPlayers,
                tournament.SimulatedPlayersCount);

            Assert.False(string.IsNullOrWhiteSpace(
                tournament.TeamOneName));

            Assert.False(string.IsNullOrWhiteSpace(
                tournament.TeamTwoName));

            Assert.NotEqual(
                tournament.TeamOneName,
                tournament.TeamTwoName);

            Assert.NotNull(tournament.TeamOneScore);
            Assert.NotNull(tournament.TeamTwoScore);

            Assert.NotEqual(
                tournament.TeamOneScore,
                tournament.TeamTwoScore);

            Assert.InRange(
                tournament.MatchDurationMinutes!.Value,
                20, 90);
        }
        finally
        {
            if (id.HasValue)
            {
                await DeleteCreatedTournamentAsync(id.Value);
            }
        }
    }

    /// <summary>Scénario de test : DemoRapide CreeUneSimulationFuture.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, PostAsync, ReadIdAsync, CreateAsyncScope, GetRequiredService, SingleAsync, AsNoTracking, True, False, Null, InRange, AddMinutes, Equal, FromMinutes.</remarks>
    [Fact]
    public async Task DemoRapide_CreeUneSimulationFuture()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        int? id = null;

        try
        {
            var before = DateTime.UtcNow;

            using var response = await admin.PostAsync(
                "/api/tournaments/demo-quick", null);

            id = await ReadIdAsync(response);

            await using var scope = _fixture.Factory.Services
                .CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var tournament = await db.Tournaments
                .AsNoTracking()
                .SingleAsync(item => item.Id == id.Value);

            Assert.True(tournament.IsOfficial);
            Assert.True(tournament.IsSimulated);
            Assert.True(tournament.IsQuickMode);
            Assert.False(tournament.IsCompleted);
            Assert.Null(tournament.CompletedAt);

            // Le lancement de la simulation rapide
            // est prévu après cinq minutes de préparation.
            Assert.True(tournament.QuickStartDate.HasValue);

            Assert.InRange(
                tournament.QuickStartDate.Value,
                before.AddMinutes(4),
                DateTime.UtcNow.AddMinutes(6));

            // StartDate représente la fin prévue :
            // 5 minutes de préparation + 15 minutes
            // de simulation, soit 20 minutes.
            Assert.InRange(
                tournament.StartDate,
                before.AddMinutes(19),
                DateTime.UtcNow.AddMinutes(21));

            // La simulation doit durer exactement
            // quinze minutes après son lancement.
            Assert.Equal(
                TimeSpan.FromMinutes(15),
                tournament.StartDate -
                tournament.QuickStartDate.Value);
        }
        finally
        {
            if (id.HasValue)
            {
                await DeleteCreatedTournamentAsync(id.Value);
            }
        }
    }

    /// <summary>Scénario de test : Demo InterditeAuxJoueurs.</summary>
    /// <param name="route">Paramètre route de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : LoginAsync, PostAsync, Equal.</remarks>
    [Theory]
    [InlineData("/api/tournaments/demo-immediate")]
    [InlineData("/api/tournaments/demo-quick")]
    public async Task Demo_InterditeAuxJoueurs(string route)
    {
        using var player = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);

        using var response = await player.PostAsync(route, null);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    /// <summary>Scénario de test : DemoRapide InterditInscriptionReelle.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, PostAsync, ReadIdAsync, RegistrationUrl, Equal, CreateAsyncScope, GetRequiredService, CountAsync, DeleteCreatedTournamentAsync.</remarks>
    [Fact]
    public async Task DemoRapide_InterditInscriptionReelle()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        using var player = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);

        int? id = null;

        try
        {
            using var creation = await admin.PostAsync(
                "/api/tournaments/demo-quick", null);

            id = await ReadIdAsync(creation);

            var url = TestApi.RegistrationUrl(id.Value);

            using var inscription = await player.PostAsync(
                url, null);

            Assert.Equal(
                HttpStatusCode.Conflict,
                inscription.StatusCode);

            await using var scope = _fixture.Factory.Services
                .CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var realRegistrations = await db
                .TournamentRegistrations
                .CountAsync(item =>
                    item.TournamentId == id.Value);

            Assert.Equal(0, realRegistrations);
        }
        finally
        {
            if (id.HasValue)
            {
                await DeleteCreatedTournamentAsync(id.Value);
            }
        }
    }

    /// <summary>Scénario de test : DemoRapide NePeutEtreSupprimeeCommeArchive.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, PostAsync, ReadIdAsync, DeleteAsync, Equal, CreateAsyncScope, GetRequiredService, True, AnyAsync, DeleteCreatedTournamentAsync.</remarks>
    [Fact]
    public async Task DemoRapide_NePeutEtreSupprimeeCommeArchive()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        int? id = null;

        try
        {
            using var creation = await admin.PostAsync(
                "/api/tournaments/demo-quick", null);

            id = await ReadIdAsync(creation);

            using var deletion = await admin.DeleteAsync(
                $"/api/tournaments/{id.Value}/archive");

            Assert.Equal(
                HttpStatusCode.Conflict,
                deletion.StatusCode);

            await using var scope = _fixture.Factory.Services
                .CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            Assert.True(await db.Tournaments
                .AnyAsync(item => item.Id == id.Value));
        }
        finally
        {
            if (id.HasValue)
            {
                await DeleteCreatedTournamentAsync(id.Value);
            }
        }
    }
}
