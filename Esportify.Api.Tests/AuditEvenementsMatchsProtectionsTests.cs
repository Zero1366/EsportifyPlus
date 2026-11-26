using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Esportify.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : AuditEvenementsMatchsProtectionsTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IClassFixture&lt;TestDatabaseFixture&gt;.</remarks>
public sealed class AuditEvenementsMatchsProtectionsTests
    : IClassFixture<TestDatabaseFixture>
{
    /// <summary>Champ _fixture de type TestDatabaseFixture.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly TestDatabaseFixture _fixture;

    /// <summary>Initialise une instance de AuditEvenementsMatchsProtectionsTests avec les dépendances indiquées par la signature.</summary>
    /// <param name="fixture">Paramètre fixture de type TestDatabaseFixture.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public AuditEvenementsMatchsProtectionsTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Opération : ReadCreatedId (AuditEvenementsMatchsProtectionsTests).</summary>
    /// <param name="response">Paramètre response de type HttpResponseMessage.</param>
    /// <returns>Résultat de type Task&lt;int&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ReadAsStringAsync, True, Parse, GetInt32, GetProperty.</remarks>
    private static async Task<int> ReadCreatedId(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            $"Creation refusee : HTTP {(int)response.StatusCode} - {body}");

        using var document = JsonDocument.Parse(body);
        return document.RootElement.GetProperty("id").GetInt32();
    }

    /// <summary>Création : CreateMatch (AuditEvenementsMatchsProtectionsTests).</summary>
    /// <param name="creator">Paramètre creator de type HttpClient.</param>
    /// <param name="capacity">Paramètre capacity de type int.</param>
    /// <returns>Résultat de type Task&lt;int&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : PostAsJsonAsync, ToString, NewGuid, AddDays, ReadCreatedId.</remarks>
    private static async Task<int> CreateMatch(HttpClient creator, int capacity = 4)
    {
        using var response = await creator.PostAsJsonAsync(
            "/api/friendly-matches",
            new
            {
                name = "Audit " + Guid.NewGuid().ToString("N")[..8],
                description = "Match temporaire pour verifier les droits.",
                gameName = "Jeu de test",
                startDate = DateTime.UtcNow.AddDays(8),
                maxPlayers = capacity
            });

        return await ReadCreatedId(response);
    }

    /// <summary>Création : CreateEvent (AuditEvenementsMatchsProtectionsTests).</summary>
    /// <param name="creator">Paramètre creator de type HttpClient.</param>
    /// <returns>Résultat de type Task&lt;int&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : PostAsJsonAsync, ToString, NewGuid, AddDays, ReadCreatedId.</remarks>
    private static async Task<int> CreateEvent(HttpClient creator)
    {
        using var response = await creator.PostAsJsonAsync(
            "/api/community-events",
            new
            {
                name = "Audit " + Guid.NewGuid().ToString("N")[..8],
                description = "Evenement temporaire pour verifier les droits.",
                category = "Classic",
                startDate = DateTime.UtcNow.AddDays(9),
                endDate = DateTime.UtcNow.AddDays(10),
                isOfficial = false,
                isSimulated = false
            });

        return await ReadCreatedId(response);
    }

    /// <summary>Opération : RemoveMatch (AuditEvenementsMatchsProtectionsTests).</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, FindAsync, Remove, SaveChangesAsync.</remarks>
    private async Task RemoveMatch(int id)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var item = await db.FriendlyMatches.FindAsync(id);

        if (item is not null)
        {
            db.FriendlyMatches.Remove(item);
            await db.SaveChangesAsync();
        }
    }

    /// <summary>Opération : RemoveEvent (AuditEvenementsMatchsProtectionsTests).</summary>
    /// <param name="id">Paramètre id de type int.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, FindAsync, Remove, SaveChangesAsync.</remarks>
    private async Task RemoveEvent(int id)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var item = await db.CommunityEvents.FindAsync(id);

        if (item is not null)
        {
            db.CommunityEvents.Remove(item);
            await db.SaveChangesAsync();
        }
    }

    /// <summary>Scénario de test : Match AutreJoueur NePeutPasSupprimer.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, CreateMatch, DeleteAsync, Equal, CreateAsyncScope, GetRequiredService, SingleAsync, AsNoTracking, True, AnyAsync, RemoveMatch.</remarks>
    [Fact]
    public async Task Match_AutreJoueur_NePeutPasSupprimer()
    {
        using var creator = await TestApi.LoginAsync(_fixture, _fixture.Player1);
        using var stranger = await TestApi.LoginAsync(_fixture, _fixture.Player2);
        var id = await CreateMatch(creator);

        try
        {
            using var response = await stranger.DeleteAsync($"/api/friendly-matches/{id}");
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

            await using var scope = _fixture.Factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var persisted = await db.FriendlyMatches.AsNoTracking()
                .SingleAsync(m => m.Id == id);
            Assert.Equal(_fixture.Player1.Id, persisted.CreatorId);

            Assert.True(await db.FriendlyMatchRegistrations.AsNoTracking()
                .AnyAsync(r => r.FriendlyMatchId == id &&
                               r.PlayerId == _fixture.Player1.Id));
        }
        finally
        {
            await RemoveMatch(id);
        }
    }

    /// <summary>Scénario de test : Match Createur NePeutPasQuitter.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, CreateMatch, DeleteAsync, Equal, GetAsync, Parse, ReadAsStringAsync, True, GetBoolean, GetProperty, CreateAsyncScope, GetRequiredService, AnyAsync, AsNoTracking.</remarks>
    [Fact]
    public async Task Match_Createur_NePeutPasQuitter()
    {
        using var creator = await TestApi.LoginAsync(_fixture, _fixture.Player1);
        var id = await CreateMatch(creator);

        try
        {
            using var leave = await creator.DeleteAsync($"/api/friendly-matches/{id}/leave");
            Assert.Equal(HttpStatusCode.Conflict, leave.StatusCode);

            using var mine = await creator.GetAsync(
                $"/api/friendly-matches/{id}/participants/mine");
            Assert.Equal(HttpStatusCode.OK, mine.StatusCode);

            using var document = JsonDocument.Parse(
                await mine.Content.ReadAsStringAsync());
            Assert.True(document.RootElement.GetProperty("isRegistered").GetBoolean());

            await using var scope = _fixture.Factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(await db.FriendlyMatchRegistrations.AsNoTracking()
                .AnyAsync(r => r.FriendlyMatchId == id &&
                               r.PlayerId == _fixture.Player1.Id));
        }
        finally
        {
            await RemoveMatch(id);
        }
    }

    /// <summary>Scénario de test : Match Complet RefuseUnJoueurSupplementaire.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, CreateMatch, PostAsync, Equal, GetAsync, Parse, ReadAsStringAsync, GetInt32, GetProperty, CreateAsyncScope, GetRequiredService, Where, AsNoTracking, CountAsync.</remarks>
    [Fact]
    public async Task Match_Complet_RefuseUnJoueurSupplementaire()
    {
        using var creator = await TestApi.LoginAsync(_fixture, _fixture.Player1);
        using var player2 = await TestApi.LoginAsync(_fixture, _fixture.Player2);
        using var player3 = await TestApi.LoginAsync(_fixture, _fixture.Player3);
        var id = await CreateMatch(creator, capacity: 2);

        try
        {
            using (var join = await player2.PostAsync(
                $"/api/friendly-matches/{id}/join", null))
            {
                Assert.Equal(HttpStatusCode.Created, join.StatusCode);
            }

            using (var full = await player3.PostAsync(
                $"/api/friendly-matches/{id}/join", null))
            {
                Assert.Equal(HttpStatusCode.Conflict, full.StatusCode);
            }

            using var count = await creator.GetAsync(
                $"/api/friendly-matches/{id}/participants/count");
            Assert.Equal(HttpStatusCode.OK, count.StatusCode);

            using var document = JsonDocument.Parse(
                await count.Content.ReadAsStringAsync());
            Assert.Equal(2, document.RootElement.GetProperty("count").GetInt32());

            await using var scope = _fixture.Factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var registrations = db.FriendlyMatchRegistrations.AsNoTracking()
                .Where(r => r.FriendlyMatchId == id);

            Assert.Equal(2, await registrations.CountAsync());
            Assert.True(await registrations.AnyAsync(r =>
                r.PlayerId == _fixture.Player1.Id));
            Assert.True(await registrations.AnyAsync(r =>
                r.PlayerId == _fixture.Player2.Id));
            Assert.False(await registrations.AnyAsync(r =>
                r.PlayerId == _fixture.Player3.Id));
        }
        finally
        {
            await RemoveMatch(id);
        }
    }

    /// <summary>Scénario de test : Evenement NonInscrit NePeutPasSeDesinscrire.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, CreateEvent, DeleteAsync, Equal, GetAsync, Parse, ReadAsStringAsync, False, GetBoolean, GetProperty, CreateAsyncScope, GetRequiredService, AnyAsync, AsNoTracking.</remarks>
    [Fact]
    public async Task Evenement_NonInscrit_NePeutPasSeDesinscrire()
    {
        using var creator = await TestApi.LoginAsync(_fixture, _fixture.Player1);
        using var player = await TestApi.LoginAsync(_fixture, _fixture.Player2);
        var id = await CreateEvent(creator);

        try
        {
            using var response = await player.DeleteAsync(
                $"/api/community-events/{id}/participants");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            using var mine = await player.GetAsync(
                $"/api/community-events/{id}/participants/mine");
            Assert.Equal(HttpStatusCode.OK, mine.StatusCode);

            using var document = JsonDocument.Parse(
                await mine.Content.ReadAsStringAsync());
            Assert.False(document.RootElement.GetProperty("isRegistered").GetBoolean());

            await using var scope = _fixture.Factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.False(await db.CommunityEventRegistrations.AsNoTracking()
                .AnyAsync(r => r.CommunityEventId == id &&
                               r.PlayerId == _fixture.Player2.Id));
        }
        finally
        {
            await RemoveEvent(id);
        }
    }
}