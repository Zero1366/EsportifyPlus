using System.Net;
using System.Security.Claims;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Esportify.Api.Pages;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : EvenementsPageTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public sealed class EvenementsPageTests
{
    // Pages réellement accessibles sans authentification.
    /// <summary>Scénario de test : PagesPubliques SontAccessiblesSansPostgreSql.</summary>
    /// <param name="path">Paramètre path de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : CreateAnonymousClient, GetAsync, Equal.</remarks>
    [Theory]
    [InlineData("/")]
    [InlineData("/a-propos")]
    [InlineData("/Connexion")]
    [InlineData("/Inscription")]
    public async Task PagesPubliques_SontAccessiblesSansPostgreSql(string path)
    {
        await using var factory = new EventPageWebApplicationFactory();
        using var client = CreateAnonymousClient(factory);

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    // P0.2 : les visiteurs anonymes ne peuvent pas ouvrir les compétitions.
    /// <summary>Scénario de test : PagesCompetitions RedirigentVisiteurVersConnexion.</summary>
    /// <param name="path">Paramètre path de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : CreateAnonymousClient, GetAsync, Equal.</remarks>
    [Theory]
    [InlineData("/Tournois")]
    [InlineData("/Evenements")]
    [InlineData("/Evenements/official")]
    [InlineData("/Evenements/community")]
    public async Task PagesCompetitions_RedirigentVisiteurVersConnexion(string path)
    {
        await using var factory = new EventPageWebApplicationFactory();
        using var client = CreateAnonymousClient(factory);

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Connexion", response.Headers.Location?.AbsolutePath);
    }

    // La pagination filtre côté serveur : un onglet à la fois.
    /// <summary>Scénario de test : EvenementsModel ChargeActivitesEtInscriptionsDuJoueur.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateInMemoryContext, SeedEventsAsync, CreatePageModel, OnGetAsync, Equal, True, False, Single, Contains.</remarks>
    [Fact]
    public async Task EvenementsModel_ChargeActivitesEtInscriptionsDuJoueur()
    {
        await using var db = CreateInMemoryContext();
        var (officialId, communityId) = await SeedEventsAsync(db);

        var communityPage = CreatePageModel(db);
        await communityPage.OnGetAsync(
            filter: null,
            tab: "community",
            cancellationToken: CancellationToken.None);

        Assert.Equal("all", communityPage.CurrentFilter);
        Assert.Equal("community", communityPage.CurrentTab);
        Assert.True(communityPage.IsPlayer);
        Assert.False(communityPage.IsAdmin);
        Assert.Equal("player-test", communityPage.CurrentUserId);
        Assert.Equal(1, communityPage.TotalCount);
        Assert.Equal(1, communityPage.CurrentPage);
        Assert.Equal(20, communityPage.PageSize);
        Assert.Equal(communityId, Assert.Single(communityPage.Events).Id);
        Assert.Equal(1, communityPage.RegistrationCounts[communityId]);
        Assert.Contains(communityId, communityPage.RegisteredEventIds);

        var officialPage = CreatePageModel(db);
        await officialPage.OnGetAsync(
            filter: null,
            tab: "official",
            cancellationToken: CancellationToken.None);

        Assert.Equal("official", officialPage.CurrentTab);
        Assert.Equal(1, officialPage.TotalCount);
        Assert.Equal(officialId, Assert.Single(officialPage.Events).Id);
        Assert.Contains(officialPage.RecentActivity[officialId], activity =>
            activity.Description == "A persisted fictional session.");
    }

    /// <summary>Scénario de test : EvenementsModel FiltreSelonType.</summary>
    /// <param name="filter">Paramètre filter de type string.</param>
    /// <param name="official">Paramètre official de type bool.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : CreateInMemoryContext, SeedEventsAsync, CreatePageModel, OnGetAsync, Equal, Single.</remarks>
    [Theory]
    [InlineData("official", true)]
    [InlineData("community", false)]
    public async Task EvenementsModel_FiltreSelonType(string filter, bool official)
    {
        await using var db = CreateInMemoryContext();
        await SeedEventsAsync(db);
        var page = CreatePageModel(db);

        // Les anciennes routes filtrées restent prises en charge.
        await page.OnGetAsync(
            filter: filter,
            tab: null,
            cancellationToken: CancellationToken.None);

        Assert.Equal(filter, page.CurrentFilter);
        Assert.Equal(filter, page.CurrentTab);
        Assert.Equal(1, page.TotalCount);
        var selected = Assert.Single(page.Events);
        Assert.Equal(official, selected.IsOfficial);
    }

    /// <summary>Création : CreateAnonymousClient (EvenementsPageTests).</summary>
    /// <param name="factory">Paramètre factory de type EventPageWebApplicationFactory.</param>
    /// <returns>Résultat de type HttpClient.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateClient.</remarks>
    private static HttpClient CreateAnonymousClient(
        EventPageWebApplicationFactory factory)
    {
        return factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    /// <summary>Création : CreateInMemoryContext (EvenementsPageTests).</summary>
    /// <returns>Résultat de type AppDbContext.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : UseInMemoryDatabase, NewGuid.</remarks>
    private static AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"events-page-{Guid.NewGuid():N}")
            .Options;

        return new AppDbContext(options);
    }

    /// <summary>Création : CreatePageModel (EvenementsPageTests).</summary>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <returns>Résultat de type EvenementsModel.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static EvenementsModel CreatePageModel(AppDbContext db)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "player-test"),
            new Claim(ClaimTypes.Role, "Player")
        };

        return new EvenementsModel(db)
        {
            PageContext = new PageContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(
                        new ClaimsIdentity(claims, "UnitTest"))
                }
            }
        };
    }

    /// <summary>Opération : SeedEventsAsync (EvenementsPageTests).</summary>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <returns>Résultat de type Task&lt;(int OfficialId, int CommunityId)&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : AddDays, AddRange, SaveChangesAsync, Add.</remarks>
    private static async Task<(int OfficialId, int CommunityId)>
        SeedEventsAsync(AppDbContext db)
    {
        var now = DateTime.UtcNow;
        var officialEvent = new CommunityEvent
        {
            Name = "Official test event",
            Description = "Official event test description.",
            Category = CommunityEventCategory.Classic,
            StartDate = now.AddDays(1),
            EndDate = now.AddDays(2),
            IsOfficial = true,
            CreatorId = "admin-test"
        };

        var communityEvent = new CommunityEvent
        {
            Name = "Community test event",
            Description = "Community event test description.",
            Category = CommunityEventCategory.Classic,
            StartDate = now.AddDays(3),
            EndDate = now.AddDays(4),
            CreatorId = "player-test"
        };

        db.CommunityEvents.AddRange(officialEvent, communityEvent);
        await db.SaveChangesAsync();

        db.CommunityEventRegistrations.Add(new CommunityEventRegistration
        {
            CommunityEventId = communityEvent.Id,
            PlayerId = "player-test",
            RegisteredAt = now
        });

        db.CommunityEventActivities.Add(new CommunityEventActivity
        {
            CommunityEventId = officialEvent.Id,
            SequenceNumber = 0,
            ActivityType = "simulation_session",
            Description = "A persisted fictional session.",
            OccurredAt = now
        });

        await db.SaveChangesAsync();
        return (officialEvent.Id, communityEvent.Id);
    }

    // Factory HTTP isolée : remplace le DbContext par EF InMemory.
    /// <summary>Classe de tests ou de support des tests : EventPageWebApplicationFactory.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : WebApplicationFactory&lt;Program&gt;.</remarks>
    private sealed class EventPageWebApplicationFactory
        : WebApplicationFactory<Program>
    {
        /// <summary>Opération : ConfigureWebHost (EvenementsPageTests.EventPageWebApplicationFactory).</summary>
        /// <param name="builder">Paramètre builder de type IWebHostBuilder.</param>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : UseEnvironment, NewGuid, ConfigureTestServices, RemoveAll, AddDbContext, UseInMemoryDatabase.</remarks>
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            var databaseName = $"event-http-{Guid.NewGuid():N}";

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<
                    IDbContextOptionsConfiguration<AppDbContext>>();

                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase(databaseName));
            });
        }
    }
}