
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Esportify.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : AuditModificationTournoisTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IClassFixture&lt;TestDatabaseFixture&gt;.</remarks>
public sealed class AuditModificationTournoisTests
    : IClassFixture<TestDatabaseFixture>
{
    /// <summary>Champ _fixture de type TestDatabaseFixture.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly TestDatabaseFixture _fixture;

    /// <summary>Initialise une instance de AuditModificationTournoisTests avec les dépendances indiquées par la signature.</summary>
    /// <param name="fixture">Paramètre fixture de type TestDatabaseFixture.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public AuditModificationTournoisTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Modification : UpdateData (AuditModificationTournoisTests).</summary>
    /// <param name="capacity">Paramètre capacity de type int.</param>
    /// <returns>Résultat de type object.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : AddDays.</remarks>
    private static object UpdateData(int capacity = 4) => new
    {
        name = "Tournoi modifie",
        description = "Description modifiee pour le test.",
        startDate = DateTime.UtcNow.AddDays(8),
        maxPlayers = capacity
    };

    /// <summary>Scénario de test : Proprietaire PeutModifierSonTournoi.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, CreateTournamentAsync, PutAsJsonAsync, UpdateData, Equal, GetAsync, Parse, ReadAsStringAsync, GetString, GetProperty, False, GetBoolean, CreateAsyncScope, GetRequiredService.</remarks>
    [Fact]
    public async Task Proprietaire_PeutModifierSonTournoi()
    {
        using var owner = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var id = await TestApi.CreateTournamentAsync(owner, 4);

        try
        {
            using var update = await owner.PutAsJsonAsync(
                $"/api/tournaments/{id}", UpdateData());

            Assert.Equal(HttpStatusCode.OK, update.StatusCode);

            using var read = await owner.GetAsync(
                $"/api/tournaments/{id}");

            Assert.Equal(HttpStatusCode.OK, read.StatusCode);

            using var json = JsonDocument.Parse(
                await read.Content.ReadAsStringAsync());

            Assert.Equal(
                "Tournoi modifie",
                json.RootElement.GetProperty("name").GetString());
            Assert.False(
                json.RootElement.GetProperty("isOfficial").GetBoolean());

            await using var scope = _fixture.Factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var stored = await db.Tournaments.AsNoTracking()
                .SingleAsync(t => t.Id == id);

            Assert.Equal("Tournoi modifie", stored.Name);
            Assert.Equal("Description modifiee pour le test.", stored.Description);
            Assert.Equal(_fixture.Player1.Id, stored.AdminId);
            Assert.Equal(4, stored.MaxPlayers);
            Assert.False(stored.IsOfficial);
            Assert.False(stored.IsCompleted);
        }
        finally
        {
            await TestApi.DeleteTournamentAsync(admin, id);
        }

        await using var verificationScope = _fixture.Factory.Services.CreateAsyncScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await verificationDb.Tournaments.AsNoTracking()
            .AnyAsync(t => t.Id == id));
        Assert.False(await verificationDb.TournamentRegistrations.AsNoTracking()
            .AnyAsync(r => r.TournamentId == id));
    }

    /// <summary>Scénario de test : AutreJoueur NePeutPasModifierTournoi.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, CreateTournamentAsync, CreateAsyncScope, GetRequiredService, SingleAsync, AsNoTracking, PutAsJsonAsync, UpdateData, Equal, DeleteTournamentAsync.</remarks>
    [Fact]
    public async Task AutreJoueur_NePeutPasModifierTournoi()
    {
        using var owner = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);
        using var stranger = await TestApi.LoginAsync(
            _fixture, _fixture.Player2);
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var id = await TestApi.CreateTournamentAsync(owner, 4);

        try
        {
            await using var scope = _fixture.Factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var original = await db.Tournaments.AsNoTracking()
                .SingleAsync(t => t.Id == id);

            using var response = await stranger.PutAsJsonAsync(
                $"/api/tournaments/{id}", UpdateData());

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

            var persisted = await db.Tournaments.AsNoTracking()
                .SingleAsync(t => t.Id == id);

            Assert.Equal(original.Name, persisted.Name);
            Assert.Equal(original.Description, persisted.Description);
            Assert.Equal(original.StartDate, persisted.StartDate);
            Assert.Equal(original.MaxPlayers, persisted.MaxPlayers);
            Assert.Equal(original.AdminId, persisted.AdminId);
            Assert.Equal(original.IsOfficial, persisted.IsOfficial);
        }
        finally
        {
            await TestApi.DeleteTournamentAsync(admin, id);
        }
    }

    /// <summary>Scénario de test : CapaciteInferieureAuxInscrits EstRefusee.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, CreateTournamentAsync, PostAsync, RegistrationUrl, Equal, CreateAsyncScope, GetRequiredService, ToListAsync, Select, Where, AsNoTracking, Contains, PutAsJsonAsync, UpdateData.</remarks>
    [Fact]
    public async Task CapaciteInferieureAuxInscrits_EstRefusee()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);
        using var player1 = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);
        using var player2 = await TestApi.LoginAsync(
            _fixture, _fixture.Player2);
        using var player3 = await TestApi.LoginAsync(
            _fixture, _fixture.Player3);

        var id = await TestApi.CreateTournamentAsync(admin, 4);

        try
        {
            foreach (var player in new[] { player1, player2, player3 })
            {
                using var registration = await player.PostAsync(
                    TestApi.RegistrationUrl(id), null);

                Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
            }

            await using var scope = _fixture.Factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var before = await db.TournamentRegistrations.AsNoTracking()
                .Where(r => r.TournamentId == id)
                .Select(r => r.PlayerId)
                .ToListAsync();

            Assert.Equal(3, before.Count);
            Assert.Contains(_fixture.Player1.Id, before);
            Assert.Contains(_fixture.Player2.Id, before);
            Assert.Contains(_fixture.Player3.Id, before);

            using var update = await admin.PutAsJsonAsync(
                $"/api/tournaments/{id}", UpdateData(2));

            Assert.Equal(HttpStatusCode.Conflict, update.StatusCode);

            using var read = await admin.GetAsync(
                $"/api/tournaments/{id}");

            Assert.Equal(HttpStatusCode.OK, read.StatusCode);

            using var json = JsonDocument.Parse(
                await read.Content.ReadAsStringAsync());

            Assert.Equal(
                4,
                json.RootElement.GetProperty("maxPlayers").GetInt32());

            var tournament = await db.Tournaments.AsNoTracking()
                .SingleAsync(t => t.Id == id);

            Assert.Equal(4, tournament.MaxPlayers);

            var after = await db.TournamentRegistrations.AsNoTracking()
                .Where(r => r.TournamentId == id)
                .Select(r => r.PlayerId)
                .ToListAsync();

            Assert.Equal(3, after.Count);
            Assert.True(
                before.OrderBy(playerId => playerId)
                    .SequenceEqual(
                        after.OrderBy(playerId => playerId)));
        }
        finally
        {
            // Nettoyage limité aux inscriptions du tournoi
            // créé par ce test dans la base de tests isolée.
            await using (var scope =
                _fixture.Factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                await db.TournamentRegistrations
                    .Where(r => r.TournamentId == id)
                    .ExecuteDeleteAsync();
            }

            // La suppression normale est désormais autorisée,
            // puisque le tournoi ne possède plus d'inscriptions.
            await TestApi.DeleteTournamentAsync(admin, id);
        }
    }

    /// <summary>Scénario de test : AutreJoueur NePeutPasSupprimerTournoi.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, CreateTournamentAsync, DeleteAsync, Equal, GetAsync, CreateAsyncScope, GetRequiredService, SingleAsync, AsNoTracking, False, DeleteTournamentAsync.</remarks>
    [Fact]
    public async Task AutreJoueur_NePeutPasSupprimerTournoi()
    {
        using var owner = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);
        using var stranger = await TestApi.LoginAsync(
            _fixture, _fixture.Player2);
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var id = await TestApi.CreateTournamentAsync(owner, 4);

        try
        {
            using var deletion = await stranger.DeleteAsync(
                $"/api/tournaments/{id}");

            Assert.Equal(HttpStatusCode.Forbidden, deletion.StatusCode);

            using var read = await owner.GetAsync(
                $"/api/tournaments/{id}");

            Assert.Equal(HttpStatusCode.OK, read.StatusCode);

            await using var scope = _fixture.Factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var stored = await db.Tournaments.AsNoTracking()
                .SingleAsync(t => t.Id == id);

            Assert.Equal(_fixture.Player1.Id, stored.AdminId);
            Assert.False(stored.IsCompleted);
        }
        finally
        {
            await TestApi.DeleteTournamentAsync(admin, id);
        }
    }

    /// <summary>Scénario de test : ModificationTournoiInexistant Retourne404.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, PutAsJsonAsync, UpdateData, Equal.</remarks>
    [Fact]
    public async Task ModificationTournoiInexistant_Retourne404()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        using var response = await admin.PutAsJsonAsync(
            "/api/tournaments/2147483647", UpdateData());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
