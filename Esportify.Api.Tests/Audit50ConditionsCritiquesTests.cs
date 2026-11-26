using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

// Scenarios HTTP et PostgreSQL utiles : validations, limites et filtres.
// La pagination deja verifiee dans AuditMetierRealisteTests n'est pas repetee.
/// <summary>Classe de tests ou de support des tests : Audit50ConditionsCritiquesTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IClassFixture&lt;TestDatabaseFixture&gt;.</remarks>
public sealed class Audit50ConditionsCritiquesTests : IClassFixture<TestDatabaseFixture>
{
    /// <summary>Champ _fixture de type TestDatabaseFixture.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly TestDatabaseFixture _fixture;

    /// <summary>Initialise une instance de Audit50ConditionsCritiquesTests avec les dépendances indiquées par la signature.</summary>
    /// <param name="fixture">Paramètre fixture de type TestDatabaseFixture.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public Audit50ConditionsCritiquesTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Scénario de test : Tournois PaginationInvalide Retourne400.</summary>
    /// <param name="page">Paramètre page de type int.</param>
    /// <param name="pageSize">Paramètre pageSize de type int.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal.</remarks>
    [Theory]
    [InlineData(1, -1)]
    [InlineData(1, 101)]
    [InlineData(2147483647, 2)]
    [InlineData(1073741825, 3)]
    public async Task Tournois_PaginationInvalide_Retourne400(
        int page, int pageSize)
    {
        using var player = await TestApi.LoginAsync(_fixture, _fixture.Player1);
        using var response = await player.GetAsync(
            $"/api/tournaments?page={page}&pageSize={pageSize}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>Scénario de test : Administration PaginationInvalide Retourne400.</summary>
    /// <param name="page">Paramètre page de type int.</param>
    /// <param name="pageSize">Paramètre pageSize de type int.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : LoginAsync, GetAsync, Equal.</remarks>
    [Theory]
    [InlineData(1, -1)]
    [InlineData(1, 1000)]
    [InlineData(2147483647, 2)]
    [InlineData(30000000, 100)]
    public async Task Administration_PaginationInvalide_Retourne400(
        int page, int pageSize)
    {
        using var admin = await TestApi.LoginAsync(_fixture, _fixture.Admin);
        using var response = await admin.GetAsync(
            $"/api/admin/users/paged?page={page}&pageSize={pageSize}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>Opération : AssertAucuneCreationAsync (Audit50ConditionsCritiquesTests).</summary>
    /// <param name="marker">Paramètre marker de type string.</param>
    /// <param name="tournament">Paramètre tournament de type bool.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, False, AnyAsync, AsNoTracking, Contains.</remarks>
    private async Task AssertAucuneCreationAsync(
        string marker,
        bool tournament)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (tournament)
        {
            Assert.False(await db.Tournaments.AsNoTracking().AnyAsync(
                item => item.Name.Contains(marker) ||
                    item.Description.Contains(marker)));
        }
        else
        {
            Assert.False(await db.FriendlyMatches.AsNoTracking().AnyAsync(
                item => item.Name.Contains(marker) ||
                    item.Description.Contains(marker)));
        }
    }

    /// <summary>Scénario de test : Tournoi CreationInvalide Retourne400SansPersistance.</summary>
    /// <param name="scenario">Paramètre scenario de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : LoginAsync, ToString, NewGuid, AddDays, nameof, AssertAucuneCreationAsync, PostAsJsonAsync, Equal.</remarks>
    [Theory]
    [InlineData("NameEmpty")]
    [InlineData("NameSpaces")]
    [InlineData("NameShort")]
    [InlineData("NameLong")]
    [InlineData("DescEmpty")]
    [InlineData("DescSpaces")]
    [InlineData("DescShort")]
    [InlineData("DescLong")]
    [InlineData("Capacity1")]
    [InlineData("Capacity129")]
    [InlineData("DateMissing")]
    [InlineData("DatePast")]
    public async Task Tournoi_CreationInvalide_Retourne400SansPersistance(
        string scenario)
    {
        using var admin = await TestApi.LoginAsync(_fixture, _fixture.Admin);
        var marker = Guid.NewGuid().ToString("N");
        var name = "Tournoi audit " + marker;
        var description = "Description valide pour le tournoi " + marker;
        var capacity = 4;
        DateTime? date = DateTime.UtcNow.AddDays(7);

        switch (scenario)
        {
            case "NameEmpty": name = ""; break;
            case "NameSpaces": name = "   "; break;
            case "NameShort": name = "AB"; break;
            case "NameLong": name = new string('N', 101); break;
            case "DescEmpty": description = ""; break;
            case "DescSpaces": description = "   "; break;
            case "DescShort": description = "court"; break;
            case "DescLong": description = new string('D', 1001); break;
            case "Capacity1": capacity = 1; break;
            case "Capacity129": capacity = 129; break;
            case "DateMissing": date = null; break;
            case "DatePast": date = DateTime.UtcNow.AddDays(-1); break;
            default: throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        await AssertAucuneCreationAsync(marker, tournament: true);

        using var response = await admin.PostAsJsonAsync(
            "/api/tournaments",
            new
            {
                name,
                description,
                startDate = date,
                maxPlayers = capacity,
                isSimulated = false
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertAucuneCreationAsync(marker, tournament: true);
    }

    /// <summary>Scénario de test : Match CreationInvalide Retourne400SansPersistance.</summary>
    /// <param name="scenario">Paramètre scenario de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : LoginAsync, ToString, NewGuid, AddDays, nameof, AssertAucuneCreationAsync, PostAsJsonAsync, Equal.</remarks>
    [Theory]
    [InlineData("NameEmpty")]
    [InlineData("NameShort")]
    [InlineData("NameLong")]
    [InlineData("DescEmpty")]
    [InlineData("DescShort")]
    [InlineData("DescLong")]
    [InlineData("GameEmpty")]
    [InlineData("GameLong")]
    [InlineData("Capacity1")]
    [InlineData("DatePast")]
    public async Task Match_CreationInvalide_Retourne400SansPersistance(
        string scenario)
    {
        using var player = await TestApi.LoginAsync(_fixture, _fixture.Player1);
        var marker = Guid.NewGuid().ToString("N");
        var name = "Match audit " + marker;
        var description = "Description valide pour le match " + marker;
        var gameName = "Jeu de test";
        var capacity = 4;
        var date = DateTime.UtcNow.AddDays(7);

        switch (scenario)
        {
            case "NameEmpty": name = ""; break;
            case "NameShort": name = "AB"; break;
            case "NameLong": name = new string('N', 101); break;
            case "DescEmpty": description = ""; break;
            case "DescShort": description = "petite"; break;
            case "DescLong": description = new string('D', 1001); break;
            case "GameEmpty": gameName = ""; break;
            case "GameLong": gameName = new string('G', 101); break;
            case "Capacity1": capacity = 1; break;
            case "DatePast": date = DateTime.UtcNow.AddDays(-1); break;
            default: throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        await AssertAucuneCreationAsync(marker, tournament: false);

        using var response = await player.PostAsJsonAsync(
            "/api/friendly-matches",
            new { name, description, gameName, startDate = date, maxPlayers = capacity });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertAucuneCreationAsync(marker, tournament: false);
    }

    /// <summary>Opération : AssertSeededEventsMatchFilters (Audit50ConditionsCritiquesTests).</summary>
    /// <param name="seeded">Paramètre seeded de type IEnumerable&lt;CommunityEvent&gt;.</param>
    /// <param name="returnedIds">Paramètre returnedIds de type HashSet&lt;int&gt;.</param>
    /// <param name="normalizedFilter">Paramètre normalizedFilter de type string.</param>
    /// <param name="status">Paramètre status de type string.</param>
    /// <param name="now">Paramètre now de type DateTime.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Equal, Contains.</remarks>
    private static void AssertSeededEventsMatchFilters(
        IEnumerable<CommunityEvent> seeded,
        HashSet<int> returnedIds,
        string normalizedFilter,
        string status,
        DateTime now)
    {
        foreach (var item in seeded)
        {
            var matchesFilter = normalizedFilter switch
            {
                "official" => item.IsOfficial,
                "community" => !item.IsOfficial,
                _ => true
            };

            var matchesStatus = status switch
            {
                "active" => !item.IsCompleted && item.EndDate > now,
                "archive" => item.IsCompleted || item.EndDate <= now,
                _ => true
            };

            Assert.Equal(matchesFilter && matchesStatus,
                returnedIds.Contains(item.Id));
        }
    }

    /// <summary>Opération : AssertReturnedEventsRespectFilters (Audit50ConditionsCritiquesTests).</summary>
    /// <param name="returned">Paramètre returned de type IEnumerable&lt;JsonElement&gt;.</param>
    /// <param name="normalizedFilter">Paramètre normalizedFilter de type string.</param>
    /// <param name="status">Paramètre status de type string.</param>
    /// <param name="now">Paramètre now de type DateTime.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetBoolean, GetProperty, GetDateTime, True, False.</remarks>
    private static void AssertReturnedEventsRespectFilters(
        IEnumerable<JsonElement> returned,
        string normalizedFilter,
        string status,
        DateTime now)
    {
        foreach (var item in returned)
        {
            var official = item.GetProperty("isOfficial").GetBoolean();
            var completed = item.GetProperty("isCompleted").GetBoolean();
            var endDate = item.GetProperty("endDate").GetDateTime();

            if (normalizedFilter == "official") Assert.True(official);
            if (normalizedFilter == "community") Assert.False(official);
            if (status == "active") Assert.True(!completed && endDate > now);
            if (status == "archive") Assert.True(completed || endDate <= now);
        }
    }

    /// <summary>Scénario de test : Evenements FiltresRetournentLesBonsEnregistrements.</summary>
    /// <param name="filter">Paramètre filter de type string.</param>
    /// <param name="status">Paramètre status de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : LoginAsync, CreateAsyncScope, GetRequiredService, ToString, NewGuid, ToArray, Select, AddDays, AddRange, SaveChangesAsync, EscapeDataString, GetAsync, Equal, Parse.</remarks>
    [Theory]
    [InlineData("official", "active")]
    [InlineData("official", "archive")]
    [InlineData("community", "active")]
    [InlineData("community", "archive")]
    [InlineData("all", "active")]
    [InlineData("all", "archive")]
    [InlineData("OFFICIAL", "all")]
    [InlineData(" community ", "all")]
    public async Task Evenements_FiltresRetournentLesBonsEnregistrements(
        string filter, string status)
    {
        using var player = await TestApi.LoginAsync(_fixture, _fixture.Player1);
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTime.UtcNow;
        var marker = Guid.NewGuid().ToString("N");

        var scenarios = new (bool Official, bool Archived)[]
        {
            (true, false),
            (true, true),
            (false, false),
            (false, true)
        };

        var seeded = scenarios.Select((scenario, index) => new CommunityEvent
        {
            Name = $"Audit filtre {index} {marker}",
            Description = "Evenement temporaire pour tester les filtres.",
            CreatorId = scenario.Official ? _fixture.Admin.Id : _fixture.Player1.Id,
            Category = CommunityEventCategory.Classic,
            StartDate = scenario.Archived ? now.AddDays(-4) : now.AddDays(4),
            EndDate = scenario.Archived ? now.AddDays(-3) : now.AddDays(5),
            IsOfficial = scenario.Official,
            IsSimulated = false,
            IsCompleted = scenario.Archived,
            CompletedAt = scenario.Archived ? now.AddDays(-3) : null
        }).ToArray();

        db.CommunityEvents.AddRange(seeded);

        try
        {
            await db.SaveChangesAsync();
            var query = "/api/community-events?filter=" +
                Uri.EscapeDataString(filter) + "&status=" +
                Uri.EscapeDataString(status);

            using var response = await player.GetAsync(query);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var json = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync());
            Assert.Equal(JsonValueKind.Array, json.RootElement.ValueKind);

            var returned = json.RootElement.EnumerateArray().ToArray();
            var returnedIds = returned.Select(item =>
                item.GetProperty("id").GetInt32()).ToHashSet();
            var normalizedFilter = filter.Trim().ToLowerInvariant();

            AssertSeededEventsMatchFilters(
                seeded, returnedIds, normalizedFilter, status, now);

            // Verifie egalement toutes les autres ressources retournees.
            AssertReturnedEventsRespectFilters(
                returned, normalizedFilter, status, now);
        }
        finally
        {
            db.CommunityEvents.RemoveRange(seeded);
            await db.SaveChangesAsync();
        }
    }
}