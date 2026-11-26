using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : AuditMetierRealisteTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IClassFixture&lt;TestDatabaseFixture&gt;.</remarks>
public sealed class AuditMetierRealisteTests :
    IClassFixture<TestDatabaseFixture>
{
    /// <summary>Champ _fixture de type TestDatabaseFixture.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly TestDatabaseFixture _fixture;

    /// <summary>Initialise une instance de AuditMetierRealisteTests avec les dépendances indiquées par la signature.</summary>
    /// <param name="fixture">Paramètre fixture de type TestDatabaseFixture.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public AuditMetierRealisteTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Opération : ReadId (AuditMetierRealisteTests).</summary>
    /// <param name="response">Paramètre response de type HttpResponseMessage.</param>
    /// <returns>Résultat de type Task&lt;int&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ReadAsStringAsync, True, Parse, GetInt32, GetProperty.</remarks>
    private static async Task<int> ReadId(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, json);

        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("id").GetInt32();
    }

    /// <summary>Scénario de test : Visiteur RefuseSurLesApiPrivees.</summary>
    /// <param name="route">Paramètre route de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : CreateClient, GetAsync, Contains.</remarks>
    [Theory]
    [InlineData("/api/admin/users")]
    [InlineData("/api/admin/users/paged")]
    [InlineData("/api/admin/players")]
    [InlineData("/api/tournaments")]
    [InlineData("/api/community-events")]
    [InlineData("/api/friendly-matches")]
    [InlineData("/api/community-events/2147483647")]
    [InlineData("/api/friendly-matches/2147483647")]
    public async Task Visiteur_RefuseSurLesApiPrivees(string route)
    {
        using var client = _fixture.CreateClient();
        using var response = await client.GetAsync(route);

        Assert.Contains(response.StatusCode, new[]
        {
            HttpStatusCode.Unauthorized,
            HttpStatusCode.Forbidden,
            HttpStatusCode.Redirect
        });
    }

    /// <summary>Scénario de test : Player NePeutPasLireAdministration.</summary>
    /// <param name="route">Paramètre route de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal.</remarks>
    [Theory]
    [InlineData("/api/admin/users")]
    [InlineData("/api/admin/users/paged")]
    [InlineData("/api/admin/players")]
    [InlineData("/api/admin/users/unknown")]
    [InlineData("/api/admin/players/unknown")]
    public async Task Player_NePeutPasLireAdministration(string route)
    {
        using var client = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);

        using var response = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>Scénario de test : Admin PeutConsulterLesListes.</summary>
    /// <param name="route">Paramètre route de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal.</remarks>
    [Theory]
    [InlineData("/api/admin/users")]
    [InlineData("/api/admin/users/paged")]
    [InlineData("/api/admin/players")]
    [InlineData("/api/tournaments")]
    [InlineData("/api/community-events")]
    [InlineData("/api/friendly-matches")]
    public async Task Admin_PeutConsulterLesListes(string route)
    {
        using var client = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        using var response = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>Scénario de test : Player PeutConsulterLesListes.</summary>
    /// <param name="route">Paramètre route de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal.</remarks>
    [Theory]
    [InlineData("/api/tournaments")]
    [InlineData("/api/community-events")]
    [InlineData("/api/community-events?filter=official")]
    [InlineData("/api/community-events?filter=community")]
    [InlineData("/api/community-events?status=active")]
    [InlineData("/api/community-events?status=archive")]
    [InlineData("/api/friendly-matches")]
    public async Task Player_PeutConsulterLesListes(string route)
    {
        using var client = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);

        using var response = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>Scénario de test : RessourceInexistante Retourne404.</summary>
    /// <param name="route">Paramètre route de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal.</remarks>
    [Theory]
    [InlineData("/api/tournaments/2147483647")]
    [InlineData("/api/community-events/2147483647")]
    [InlineData("/api/friendly-matches/2147483647")]
    [InlineData("/api/community-events/2147483647/participants")]
    [InlineData("/api/community-events/2147483647/participants/mine")]
    [InlineData("/api/friendly-matches/2147483647/participants/count")]
    [InlineData("/api/friendly-matches/2147483647/participants/mine")]
    [InlineData("/api/tournaments/2147483647/registrations/count")]
    [InlineData("/api/tournaments/2147483647/registrations/mine")]
    public async Task RessourceInexistante_Retourne404(string route)
    {
        using var client = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);

        using var response = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>Scénario de test : PaginationAdmin RejetteValeursInvalides.</summary>
    /// <param name="page">Paramètre page de type int.</param>
    /// <param name="pageSize">Paramètre pageSize de type int.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal.</remarks>
    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 301)]
    public async Task PaginationAdmin_RejetteValeursInvalides(
        int page, int pageSize)
    {
        using var client = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        using var response = await client.GetAsync(
            $"/api/admin/users/paged?page={page}&pageSize={pageSize}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>Scénario de test : PaginationTournois RejetteValeursInvalides.</summary>
    /// <param name="page">Paramètre page de type int.</param>
    /// <param name="pageSize">Paramètre pageSize de type int.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal.</remarks>
    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 301)]
    public async Task PaginationTournois_RejetteValeursInvalides(
        int page, int pageSize)
    {
        using var client = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        using var response = await client.GetAsync(
            $"/api/tournaments?page={page}&pageSize={pageSize}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>Scénario de test : Administration RetrouveSesComptesTemporaires.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal, ReadAsStringAsync, Contains.</remarks>
    [Fact]
    public async Task Administration_RetrouveSesComptesTemporaires()
    {
        using var client = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        using var response = await client.GetAsync(
            $"/api/admin/users/{_fixture.Player1.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains(_fixture.Player1.Email, body);
    }

    /// <summary>Scénario de test : Administration RefuseLesIdentifiantsInexistants.</summary>
    /// <param name="route">Paramètre route de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal.</remarks>
    [Theory]
    [InlineData("/api/admin/users/identifiant-inexistant")]
    [InlineData("/api/admin/players/compte-inexistant")]
    public async Task Administration_RefuseLesIdentifiantsInexistants(
        string route)
    {
        using var client = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        using var response = await client.GetAsync(route);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>Scénario de test : SuppressionArchive InterditeAuPlayer.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, PostAsJsonAsync, ToString, NewGuid, AddDays, ReadId, CreateAsyncScope, GetRequiredService, SingleAsync, Equal, SaveChangesAsync, DeleteAsync, Contains, AsNoTracking.</remarks>
    [Fact]
    public async Task SuppressionArchive_InterditeAuPlayer()
    {
        // Player2 crée un événement : Player1 ne doit pas pouvoir
        // supprimer son archive.
        using var owner = await TestApi.LoginAsync(
            _fixture, _fixture.Player2);
        using var stranger = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);

        int? id = null;

        try
        {
            using var creation = await owner.PostAsJsonAsync(
                "/api/community-events",
                new
                {
                    name = "Archive test " + Guid.NewGuid().ToString("N")[..8],
                    description = "Evenement temporaire pour tester les droits sur les archives.",
                    category = "Classic",
                    startDate = DateTime.UtcNow.AddDays(9),
                    endDate = DateTime.UtcNow.AddDays(10),
                    isOfficial = false,
                    isSimulated = false
                });

            id = await ReadId(creation);

            // Préparer un événement terminé uniquement dans la base
            // de test : aucune opération d'archivage en production.
            await using (var scope =
                _fixture.Factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                var item = await db.CommunityEvents
                    .SingleAsync(e => e.Id == id.Value);

                Assert.Equal(_fixture.Player2.Id, item.CreatorId);

                item.StartDate = DateTime.UtcNow.AddDays(-2);
                item.EndDate = DateTime.UtcNow.AddDays(-1);
                item.IsCompleted = true;
                item.CompletedAt = DateTime.UtcNow;
                item.IsVisible = true;

                await db.SaveChangesAsync();
            }

            using var response = await stranger.DeleteAsync(
                $"/api/community-events/{id.Value}/archive");

            // Le contrôleur peut refuser explicitement (403) ou
            // masquer l'existence de l'archive au non-propriétaire (404).
            Assert.Contains(response.StatusCode, new[]
            {
                HttpStatusCode.Forbidden,
                HttpStatusCode.NotFound
            });

            await using var verificationScope =
                _fixture.Factory.Services.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var archived = await verificationDb.CommunityEvents
                .AsNoTracking()
                .SingleAsync(e => e.Id == id.Value);

            Assert.Equal(_fixture.Player2.Id, archived.CreatorId);
            Assert.True(archived.IsCompleted);
        }
        finally
        {
            if (id.HasValue)
            {
                // Nettoyer seulement l'événement créé par ce test.
                await using var scope =
                    _fixture.Factory.Services.CreateAsyncScope();
                var db = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                var item = await db.CommunityEvents.FindAsync(id.Value);
                if (item is not null)
                {
                    db.CommunityEvents.Remove(item);
                    await db.SaveChangesAsync();
                }
            }
        }
    }

    /// <summary>Scénario de test : CreationTournoi CsrfObligatoire.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, Remove, PostAsJsonAsync, AddDays, Equal.</remarks>
    [Fact]
    public async Task CreationTournoi_CsrfObligatoire()
    {
        using var client = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");

        using var response = await client.PostAsJsonAsync(
            "/api/tournaments",
            new
            {
                name = "Test sans CSRF",
                description = "Tentative volontairement refusee.",
                startDate = DateTime.UtcNow.AddDays(10),
                maxPlayers = 4,
                isSimulated = false
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>Scénario de test : Tournoi CreationLectureEtSuppression.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, CreateTournamentAsync, CreateAsyncScope, GetRequiredService, SingleAsync, AsNoTracking, Equal, False, GetAsync, DeleteTournamentAsync, AnyAsync.</remarks>
    [Fact]
    public async Task Tournoi_CreationLectureEtSuppression()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var id = await TestApi.CreateTournamentAsync(admin, 4);

        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        try
        {
            var stored = await db.Tournaments.AsNoTracking()
                .SingleAsync(t => t.Id == id);
            Assert.Equal(_fixture.Admin.Id, stored.AdminId);
            Assert.Equal(4, stored.MaxPlayers);
            Assert.False(stored.IsCompleted);

            using var player = await TestApi.LoginAsync(
                _fixture, _fixture.Player1);

            using var response = await player.GetAsync(
                $"/api/tournaments/{id}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        finally
        {
            await TestApi.DeleteTournamentAsync(admin, id);
            Assert.False(await db.Tournaments.AsNoTracking()
                .AnyAsync(t => t.Id == id));
            Assert.False(await db.TournamentRegistrations.AsNoTracking()
                .AnyAsync(r => r.TournamentId == id));
        }
    }

    /// <summary>Scénario de test : MatchAmical CycleDeVieEtParticipation.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, PostAsJsonAsync, ToString, NewGuid, AddDays, ReadId, CreateAsyncScope, GetRequiredService, SingleAsync, AsNoTracking, Equal, True, AnyAsync, GetAsync.</remarks>
    [Fact]
    public async Task MatchAmical_CycleDeVieEtParticipation()
    {
        using var creator = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);

        using var participant = await TestApi.LoginAsync(
            _fixture, _fixture.Player2);

        using var created = await creator.PostAsJsonAsync(
            "/api/friendly-matches",
            new
            {
                name = "Fiabilite " + Guid.NewGuid().ToString("N")[..8],
                description = "Match temporaire pour validation du parcours complet.",
                gameName = "Jeu de test",
                startDate = DateTime.UtcNow.AddDays(8),
                maxPlayers = 3
            });

        var id = await ReadId(created);

        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        try
        {
            var stored = await db.FriendlyMatches.AsNoTracking()
                .SingleAsync(m => m.Id == id);
            Assert.Equal(_fixture.Player1.Id, stored.CreatorId);
            Assert.Equal(3, stored.MaxPlayers);
            Assert.True(await db.FriendlyMatchRegistrations.AsNoTracking()
                .AnyAsync(r => r.FriendlyMatchId == id &&
                    r.PlayerId == _fixture.Player1.Id));

            using var read = await participant.GetAsync(
                $"/api/friendly-matches/{id}");

            Assert.Equal(HttpStatusCode.OK, read.StatusCode);

            using var joined = await participant.PostAsync(
                $"/api/friendly-matches/{id}/join", null);

            Assert.Equal(HttpStatusCode.Created, joined.StatusCode);
            Assert.True(await db.FriendlyMatchRegistrations.AsNoTracking()
                .AnyAsync(r => r.FriendlyMatchId == id &&
                    r.PlayerId == _fixture.Player2.Id));
            Assert.Equal(2, await db.FriendlyMatchRegistrations
                .CountAsync(r => r.FriendlyMatchId == id));

            using var duplicate = await participant.PostAsync(
                $"/api/friendly-matches/{id}/join", null);

            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
            Assert.Equal(2, await db.FriendlyMatchRegistrations
                .CountAsync(r => r.FriendlyMatchId == id));

            using var mine = await participant.GetAsync(
                $"/api/friendly-matches/{id}/participants/mine");

            Assert.Equal(HttpStatusCode.OK, mine.StatusCode);

            using var left = await participant.DeleteAsync(
                $"/api/friendly-matches/{id}/leave");

            Assert.Equal(HttpStatusCode.NoContent, left.StatusCode);
            Assert.False(await db.FriendlyMatchRegistrations.AsNoTracking()
                .AnyAsync(r => r.FriendlyMatchId == id &&
                    r.PlayerId == _fixture.Player2.Id));
            Assert.Equal(1, await db.FriendlyMatchRegistrations
                .CountAsync(r => r.FriendlyMatchId == id));
        }
        finally
        {
            using var removed = await creator.DeleteAsync(
                $"/api/friendly-matches/{id}");

            Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
            Assert.False(await db.FriendlyMatches.AsNoTracking()
                .AnyAsync(m => m.Id == id));
            Assert.False(await db.FriendlyMatchRegistrations.AsNoTracking()
                .AnyAsync(r => r.FriendlyMatchId == id));
        }
    }

    /// <summary>Scénario de test : EvenementCommunautaire CreationParticipationRetrait.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : LoginAsync, PostAsJsonAsync, ToString, NewGuid, AddDays, ReadId, CreateAsyncScope, GetRequiredService, SingleAsync, AsNoTracking, Equal, False, GetAsync, PostAsync.</remarks>
    [Fact]
    public async Task EvenementCommunautaire_CreationParticipationRetrait()
    {
        using var creator = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);

        using var participant = await TestApi.LoginAsync(
            _fixture, _fixture.Player2);

        using var created = await creator.PostAsJsonAsync(
            "/api/community-events",
            new
            {
                name = "Fiabilite " + Guid.NewGuid().ToString("N")[..8],
                description = "Evenement temporaire pour valider les inscriptions.",
                category = "Classic",
                startDate = DateTime.UtcNow.AddDays(9),
                endDate = DateTime.UtcNow.AddDays(10),
                isOfficial = false,
                isSimulated = false
            });

        var id = await ReadId(created);

        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        try
        {
            var stored = await db.CommunityEvents.AsNoTracking()
                .SingleAsync(e => e.Id == id);
            Assert.Equal(_fixture.Player1.Id, stored.CreatorId);
            Assert.Equal(CommunityEventCategory.Classic, stored.Category);
            Assert.False(stored.IsOfficial);
            Assert.False(stored.IsCompleted);

            using var read = await participant.GetAsync(
                $"/api/community-events/{id}");

            Assert.Equal(HttpStatusCode.OK, read.StatusCode);

            using var joined = await participant.PostAsync(
                $"/api/community-events/{id}/participants", null);

            Assert.Equal(HttpStatusCode.Created, joined.StatusCode);
            Assert.True(await db.CommunityEventRegistrations.AsNoTracking()
                .AnyAsync(r => r.CommunityEventId == id &&
                    r.PlayerId == _fixture.Player2.Id));

            using var duplicate = await participant.PostAsync(
                $"/api/community-events/{id}/participants", null);

            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
            Assert.Equal(1, await db.CommunityEventRegistrations
                .CountAsync(r => r.CommunityEventId == id &&
                    r.PlayerId == _fixture.Player2.Id));

            using var mine = await participant.GetAsync(
                $"/api/community-events/{id}/participants/mine");

            Assert.Equal(HttpStatusCode.OK, mine.StatusCode);

            using var left = await participant.DeleteAsync(
                $"/api/community-events/{id}/participants");

            Assert.Equal(HttpStatusCode.NoContent, left.StatusCode);
            Assert.False(await db.CommunityEventRegistrations.AsNoTracking()
                .AnyAsync(r => r.CommunityEventId == id &&
                    r.PlayerId == _fixture.Player2.Id));
        }
        finally
        {
            using var removed = await creator.DeleteAsync(
                $"/api/community-events/{id}");

            Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
            Assert.False(await db.CommunityEvents.AsNoTracking()
                .AnyAsync(e => e.Id == id));
            Assert.False(await db.CommunityEventRegistrations.AsNoTracking()
                .AnyAsync(r => r.CommunityEventId == id));
            Assert.False(await db.CommunityEventActivities.AsNoTracking()
                .AnyAsync(a => a.CommunityEventId == id));
        }
    }
}