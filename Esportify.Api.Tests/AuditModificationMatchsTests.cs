using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Esportify.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

public sealed class AuditModificationMatchsTests
    : IClassFixture<TestDatabaseFixture>
{
    private readonly TestDatabaseFixture _fixture;

    public AuditModificationMatchsTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    private static object Request(int capacity = 4) => new
    {
        name = "Match modifie",
        description = "Description valide du match modifie.",
        gameName = "Jeu de test",
        startDate = DateTime.UtcNow.AddDays(9),
        maxPlayers = capacity
    };

    private static async Task<int> CreateAsync(HttpClient creator)
    {
        using var response = await creator.PostAsJsonAsync(
            "/api/friendly-matches",
            new
            {
                name = "Audit " + Guid.NewGuid().ToString("N")[..8],
                description = "Match temporaire pour tests de modification.",
                gameName = "Jeu de test",
                startDate = DateTime.UtcNow.AddDays(8),
                maxPlayers = 4
            });

        var body = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            $"Creation : HTTP {(int)response.StatusCode} - {body}");

        using var json = JsonDocument.Parse(body);
        return json.RootElement.GetProperty("id").GetInt32();
    }

    private async Task CleanAsync(int id)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var match = await db.FriendlyMatches.FindAsync(id);

        if (match is not null)
        {
            db.FriendlyMatches.Remove(match);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Createur_PeutModifierMatch()
    {
        using var creator = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);

        var id = await CreateAsync(creator);

        try
        {
            using var response = await creator.PutAsJsonAsync(
                $"/api/friendly-matches/{id}", Request());

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            await using var scope = _fixture.Factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var match = await db.FriendlyMatches.AsNoTracking()
                .SingleAsync(m => m.Id == id);

            Assert.Equal("Match modifie", match.Name);
            Assert.Equal("Description valide du match modifie.", match.Description);
            Assert.Equal(_fixture.Player1.Id, match.CreatorId);
            Assert.Equal(4, match.MaxPlayers);
        }
        finally
        {
            await CleanAsync(id);
        }
    }

    [Fact]
    public async Task AutreJoueur_NePeutPasModifierMatch()
    {
        using var creator = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);
        using var stranger = await TestApi.LoginAsync(
            _fixture, _fixture.Player2);

        var id = await CreateAsync(creator);

        try
        {
            await using var scope = _fixture.Factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var original = await db.FriendlyMatches.AsNoTracking()
                .SingleAsync(m => m.Id == id);

            using var response = await stranger.PutAsJsonAsync(
                $"/api/friendly-matches/{id}", Request(8));

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

            var stored = await db.FriendlyMatches.AsNoTracking()
                .SingleAsync(m => m.Id == id);

            Assert.Equal(original.Name, stored.Name);
            Assert.Equal(original.Description, stored.Description);
            Assert.Equal(original.GameName, stored.GameName);
            Assert.Equal(original.StartDate, stored.StartDate);
            Assert.Equal(original.MaxPlayers, stored.MaxPlayers);
            Assert.Equal(original.CreatorId, stored.CreatorId);
        }
        finally
        {
            await CleanAsync(id);
        }
    }

    [Fact]
    public async Task CapaciteInferieureAuxInscrits_EstRefusee()
    {
        using var creator = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);
        using var player2 = await TestApi.LoginAsync(
            _fixture, _fixture.Player2);
        using var player3 = await TestApi.LoginAsync(
            _fixture, _fixture.Player3);

        var id = await CreateAsync(creator);

        try
        {
            foreach (var player in new[] { player2, player3 })
            {
                using var join = await player.PostAsync(
                    $"/api/friendly-matches/{id}/join", null);

                Assert.Equal(HttpStatusCode.Created, join.StatusCode);
            }

            await using var scope = _fixture.Factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var registeredPlayerIds = await db.FriendlyMatchRegistrations
                .AsNoTracking()
                .Where(r => r.FriendlyMatchId == id)
                .Select(r => r.PlayerId)
                .ToListAsync();

            Assert.Equal(3, registeredPlayerIds.Count);
            Assert.Contains(_fixture.Player1.Id, registeredPlayerIds);
            Assert.Contains(_fixture.Player2.Id, registeredPlayerIds);
            Assert.Contains(_fixture.Player3.Id, registeredPlayerIds);

            using var update = await creator.PutAsJsonAsync(
                $"/api/friendly-matches/{id}", Request(2));

            Assert.Equal(HttpStatusCode.Conflict, update.StatusCode);

            var match = await db.FriendlyMatches.AsNoTracking()
                .SingleAsync(m => m.Id == id);

            Assert.Equal(4, match.MaxPlayers);
            Assert.Equal(3, await db.FriendlyMatchRegistrations
                .CountAsync(r => r.FriendlyMatchId == id));
        }
        finally
        {
            await CleanAsync(id);
        }
    }

    [Fact]
    public async Task MatchInexistant_Retourne404()
    {
        using var creator = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);

        using var response = await creator.PutAsJsonAsync(
            "/api/friendly-matches/2147483647",
            Request());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}