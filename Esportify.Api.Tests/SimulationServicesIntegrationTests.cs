using Esportify.Api.Data;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : SimulationServicesIntegrationTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IClassFixture&lt;TestDatabaseFixture&gt;.</remarks>
public sealed class SimulationServicesIntegrationTests
    : IClassFixture<TestDatabaseFixture>
{
    /// <summary>Champ _fixture de type TestDatabaseFixture.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly TestDatabaseFixture _fixture;

    /// <summary>Initialise une instance de SimulationServicesIntegrationTests avec les dépendances indiquées par la signature.</summary>
    /// <param name="fixture">Paramètre fixture de type TestDatabaseFixture.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public SimulationServicesIntegrationTests(
        TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Création : CreateTournamentAsync (SimulationServicesIntegrationTests).</summary>
    /// <param name="start">Paramètre start de type DateTime.</param>
    /// <param name="official">Paramètre official de type bool.</param>
    /// <param name="simulated">Paramètre simulated de type bool.</param>
    /// <param name="capacity">Paramètre capacity de type int.</param>
    /// <returns>Résultat de type Task&lt;int&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, Add, SaveChangesAsync.</remarks>
    private async Task<int> CreateTournamentAsync(
        DateTime start,
        bool official = true,
        bool simulated = true,
        int capacity = 4)
    {
        await using var scope = _fixture.Factory.Services
            .CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var tournament = new Tournament
        {
            Name = "Simulation test",
            Description = "Tournoi temporaire de verification.",
            AdminId = _fixture.Admin.Id,
            StartDate = start,
            MaxPlayers = capacity,
            IsOfficial = official,
            IsSimulated = simulated
        };

        db.Tournaments.Add(tournament);
        await db.SaveChangesAsync();

        return tournament.Id;
    }

    /// <summary>Création : CreateEventAsync (SimulationServicesIntegrationTests).</summary>
    /// <param name="start">Paramètre start de type DateTime.</param>
    /// <param name="end">Paramètre end de type DateTime.</param>
    /// <param name="simulated">Paramètre simulated de type bool.</param>
    /// <param name="category">Paramètre category de type CommunityEventCategory.</param>
    /// <param name="goal">Paramètre goal de type decimal.</param>
    /// <returns>Résultat de type Task&lt;int&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, Add, SaveChangesAsync.</remarks>
    private async Task<int> CreateEventAsync(
        DateTime start,
        DateTime end,
        bool simulated,
        CommunityEventCategory category =
            CommunityEventCategory.Classic,
        decimal goal = 0)
    {
        await using var scope = _fixture.Factory.Services
            .CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var item = new CommunityEvent
        {
            Name = "Simulation temporaire",
            Description = "Evenement cree pour un test d'integration.",
            CreatorId = _fixture.Admin.Id,
            Category = category,
            StartDate = start,
            EndDate = end,
            IsOfficial = true,
            IsSimulated = simulated,
            CharityCause = category == CommunityEventCategory.Charity
                ? "Objectif de verification"
                : null,
            DonationGoal = goal
        };

        db.CommunityEvents.Add(item);
        await db.SaveChangesAsync();

        return item.Id;
    }

    /// <summary>Suppression : DeleteTournamentAsync (SimulationServicesIntegrationTests).</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, FindAsync, Remove, SaveChangesAsync.</remarks>
    private async Task DeleteTournamentAsync(int id)
    {
        await using var scope = _fixture.Factory.Services
            .CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var item = await db.Tournaments.FindAsync(id);

        if (item != null)
        {
            db.Tournaments.Remove(item);
            await db.SaveChangesAsync();
        }
    }

    /// <summary>Suppression : DeleteEventAsync (SimulationServicesIntegrationTests).</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, FindAsync, Remove, SaveChangesAsync.</remarks>
    private async Task DeleteEventAsync(int id)
    {
        await using var scope = _fixture.Factory.Services
            .CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var item = await db.CommunityEvents.FindAsync(id);

        if (item != null)
        {
            db.CommunityEvents.Remove(item);
            await db.SaveChangesAsync();
        }
    }

    /// <summary>Opération : AssertNoOtherDueEventsAsync (SimulationServicesIntegrationTests).</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, AnyAsync, False.</remarks>
    private async Task AssertNoOtherDueEventsAsync()
    {
        await using var scope = _fixture.Factory.Services
            .CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var now = DateTime.UtcNow;

        var otherDueEvents = await db.CommunityEvents
            .AnyAsync(item =>
                !item.IsCompleted &&
                item.StartDate <= now &&
                (
                    (item.IsOfficial && item.IsSimulated) ||
                    item.EndDate <= now
                ));

        Assert.False(otherDueEvents,
            "D'autres evenements sont eligibles dans esportify_test. " +
            "Traitement global refuse par precaution.");
    }

    /// <summary>Scénario de test : Tournament IdInexistant RefuseLesOperations.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, Equal, AddSimulatedPlayersAsync, False, CompleteTournamentAsync.</remarks>
    [Fact]
    public async Task Tournament_IdInexistant_RefuseLesOperations()
    {
        await using var scope = _fixture.Factory.Services
            .CreateAsyncScope();

        var service = scope.ServiceProvider
            .GetRequiredService<TournamentSimulationService>();

        Assert.Equal(
            0,
            await service.AddSimulatedPlayersAsync(int.MaxValue));

        Assert.False(
            await service.CompleteTournamentAsync(int.MaxValue));
    }

    /// <summary>Scénario de test : Tournament NonSimule NeChangePas.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateTournamentAsync, AddHours, CreateAsyncScope, GetRequiredService, Equal, AddSimulatedPlayersAsync, False, CompleteTournamentAsync, DeleteTournamentAsync.</remarks>
    [Fact]
    public async Task Tournament_NonSimule_NeChangePas()
    {
        var id = await CreateTournamentAsync(
            DateTime.UtcNow.AddHours(2),
            simulated: false);

        try
        {
            await using var scope = _fixture.Factory.Services
                .CreateAsyncScope();

            var service = scope.ServiceProvider
                .GetRequiredService<TournamentSimulationService>();

            Assert.Equal(0, await service.AddSimulatedPlayersAsync(id));
            Assert.False(await service.CompleteTournamentAsync(id));
        }
        finally
        {
            await DeleteTournamentAsync(id);
        }
    }

    /// <summary>Scénario de test : Tournament Futur AjouteSansDepasserCapacite.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateTournamentAsync, AddHours, CreateAsyncScope, GetRequiredService, AddSimulatedPlayersAsync, InRange, False, CompleteTournamentAsync, SingleAsync, AsNoTracking, DeleteTournamentAsync.</remarks>
    [Fact]
    public async Task Tournament_Futur_AjouteSansDepasserCapacite()
    {
        var id = await CreateTournamentAsync(
            DateTime.UtcNow.AddHours(2),
            capacity: 4);

        try
        {
            await using (var scope = _fixture.Factory.Services
                .CreateAsyncScope())
            {
                var service = scope.ServiceProvider
                    .GetRequiredService<TournamentSimulationService>();

                var added = await service.AddSimulatedPlayersAsync(id);

                Assert.InRange(added, 1, 3);
                Assert.False(await service.CompleteTournamentAsync(id));
            }

            await using var verifyScope = _fixture.Factory.Services
                .CreateAsyncScope();

            var db = verifyScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var item = await db.Tournaments
                .AsNoTracking()
                .SingleAsync(t => t.Id == id);

            Assert.InRange(item.SimulatedPlayersCount, 1, 4);
            Assert.False(item.IsCompleted);
        }
        finally
        {
            await DeleteTournamentAsync(id);
        }
    }

    /// <summary>Scénario de test : Tournament Echu SeClotureAvecResultatUnique.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateTournamentAsync, AddMinutes, CreateAsyncScope, GetRequiredService, True, CompleteTournamentAsync, False, Equal, AddSimulatedPlayersAsync, SingleAsync, AsNoTracking, NotNull, NotEqual, IsNullOrWhiteSpace.</remarks>
    [Fact]
    public async Task Tournament_Echu_SeClotureAvecResultatUnique()
    {
        var id = await CreateTournamentAsync(
            DateTime.UtcNow.AddMinutes(-2));

        try
        {
            await using (var scope = _fixture.Factory.Services
                .CreateAsyncScope())
            {
                var service = scope.ServiceProvider
                    .GetRequiredService<TournamentSimulationService>();

                Assert.True(await service.CompleteTournamentAsync(id));
                Assert.False(await service.CompleteTournamentAsync(id));
                Assert.Equal(0, await service.AddSimulatedPlayersAsync(id));
            }

            await using var verifyScope = _fixture.Factory.Services
                .CreateAsyncScope();

            var db = verifyScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var item = await db.Tournaments
                .AsNoTracking()
                .SingleAsync(t => t.Id == id);

            Assert.True(item.IsCompleted);
            Assert.NotNull(item.CompletedAt);
            Assert.NotEqual(item.TeamOneName, item.TeamTwoName);
            Assert.False(string.IsNullOrWhiteSpace(item.TeamOneName));
            Assert.False(string.IsNullOrWhiteSpace(item.TeamTwoName));
            Assert.NotEqual(item.TeamOneScore, item.TeamTwoScore);
            Assert.InRange(item.TeamOneScore!.Value, 1, 15);
            Assert.InRange(item.TeamTwoScore!.Value, 1, 15);
            Assert.InRange(item.MatchDurationMinutes!.Value, 20, 90);
            Assert.Equal(
                item.TeamOneScore + item.TeamTwoScore,
                item.RoundsPlayed);
        }
        finally
        {
            await DeleteTournamentAsync(id);
        }
    }

    /// <summary>Scénario de test : Event Futur NEstPasTraite.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : AssertNoOtherDueEventsAsync, CreateEventAsync, AddDays, CreateAsyncScope, GetRequiredService, Equal, ProcessDueEventsAsync, DeleteEventAsync.</remarks>
    [Fact]
    public async Task Event_Futur_NEstPasTraite()
    {
        await AssertNoOtherDueEventsAsync();

        var id = await CreateEventAsync(
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(2),
            simulated: true);

        try
        {
            await using var scope = _fixture.Factory.Services
                .CreateAsyncScope();

            var service = scope.ServiceProvider
                .GetRequiredService<CommunityEventSimulationService>();

            Assert.Equal(
                0,
                await service.ProcessDueEventsAsync(
                    CancellationToken.None));
        }
        finally
        {
            await DeleteEventAsync(id);
        }
    }

    /// <summary>Scénario de test : Event Actif GenereDesActivites.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : AssertNoOtherDueEventsAsync, CreateEventAsync, AddMinutes, AddHours, CreateAsyncScope, GetRequiredService, Equal, ProcessDueEventsAsync, SingleAsync, AsNoTracking, ToListAsync, Where, True, False.</remarks>
    [Fact]
    public async Task Event_Actif_GenereDesActivites()
    {
        await AssertNoOtherDueEventsAsync();

        var id = await CreateEventAsync(
            DateTime.UtcNow.AddMinutes(-2),
            DateTime.UtcNow.AddHours(1),
            simulated: true);

        try
        {
            await using (var scope = _fixture.Factory.Services
                .CreateAsyncScope())
            {
                var service = scope.ServiceProvider
                    .GetRequiredService<CommunityEventSimulationService>();

                Assert.Equal(
                    1,
                    await service.ProcessDueEventsAsync(
                        CancellationToken.None));
            }

            await using var verifyScope = _fixture.Factory.Services
                .CreateAsyncScope();

            var db = verifyScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var item = await db.CommunityEvents
                .AsNoTracking()
                .SingleAsync(e => e.Id == id);

            var activities = await db.CommunityEventActivities
                .AsNoTracking()
                .Where(a => a.CommunityEventId == id)
                .ToListAsync();

            Assert.True(item.SimulatedPlayersCount > 0);
            Assert.True(item.SimulatedGamesCount > 0);
            Assert.False(item.IsCompleted);

            Assert.Contains(activities,
                a => a.ActivityType == "games_played");

            Assert.Equal(
                activities.Count,
                activities.Select(a => a.SequenceNumber)
                    .Distinct().Count());
        }
        finally
        {
            await DeleteEventAsync(id);
        }
    }


    /// <summary>Scénario de test : Event Caritatif Simule RespecteLePlafond.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : AssertNoOtherDueEventsAsync, CreateEventAsync, AddHours, CreateAsyncScope, GetRequiredService, Equal, ProcessDueEventsAsync, SingleAsync, AsNoTracking, True, NotNull, InRange, CountAsync, DeleteEventAsync.</remarks>
    [Fact]
    public async Task Event_Caritatif_Simule_RespecteLePlafond()
    {
        await AssertNoOtherDueEventsAsync();

        var id = await CreateEventAsync(
            DateTime.UtcNow.AddHours(-2),
            DateTime.UtcNow.AddHours(-1),
            simulated: true,
            category: CommunityEventCategory.Charity,
            goal: 5m);

        try
        {
            await using (var scope = _fixture.Factory.Services
                .CreateAsyncScope())
            {
                var service = scope.ServiceProvider
                    .GetRequiredService<CommunityEventSimulationService>();

                Assert.Equal(1,
                    await service.ProcessDueEventsAsync(
                        CancellationToken.None));
            }

            await using var verifyScope = _fixture.Factory.Services
                .CreateAsyncScope();

            var db = verifyScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var item = await db.CommunityEvents
                .AsNoTracking()
                .SingleAsync(e => e.Id == id);

            Assert.True(item.IsCompleted);
            Assert.NotNull(item.CompletedAt);
            Assert.True(item.SimulatedGamesCount > 0);
            Assert.InRange(item.SimulatedDonations, 0m, 5m);

            var completions = await db.CommunityEventActivities
                .CountAsync(a =>
                    a.CommunityEventId == id &&
                    a.ActivityType == "completed");

            Assert.Equal(1, completions);
        }
        finally
        {
            await DeleteEventAsync(id);
        }
    }
}