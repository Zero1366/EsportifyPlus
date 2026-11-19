using Esportify.Api.Data;
using Esportify.Api.Models;
using Esportify.Api.Pages;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Esportify.Api.Tests;

public sealed class IndexPageP01Tests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"index-p01-{Guid.NewGuid():N}")
            .Options;

        return new AppDbContext(options);
    }

    // Comme dans une requête anonyme réelle, IndexModel doit disposer
    // d'un HttpContext pour accéder à User.Identity.
    private static IndexModel CreatePage(AppDbContext db)
    {
        return new IndexModel(db)
        {
            PageContext = new PageContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
    }

    private static Tournament CreateTournament(
        DateTime startDate,
        bool isCompleted = false,
        bool isSimulated = false)
    {
        return new Tournament
        {
            Name = "Tournoi de test",
            Description = "Tournoi utilisé uniquement dans les tests de la page d'accueil.",
            StartDate = startDate,
            MaxPlayers = 8,
            AdminId = "test-only",
            IsCompleted = isCompleted,
            IsSimulated = isSimulated
        };
    }

    [Fact]
    public async Task AucunTournoiEligible_NAfficheAucunTournoiEnCours()
    {
        await using var db = CreateContext();
        var now = DateTime.UtcNow;

        db.Tournaments.AddRange(
            CreateTournament(now.AddHours(-3), isCompleted: true),
            CreateTournament(now.AddHours(-2), isSimulated: true),
            CreateTournament(now.AddHours(2)));
        await db.SaveChangesAsync();

        var page = CreatePage(db);
        await page.OnGetAsync(CancellationToken.None);

        Assert.Null(page.DernierTournoiEnCours);
    }

    [Fact]
    public async Task UnTournoiEligible_AfficheCeTournoi()
    {
        await using var db = CreateContext();
        var tournoi = CreateTournament(DateTime.UtcNow.AddHours(-1));
        db.Tournaments.Add(tournoi);
        await db.SaveChangesAsync();

        var page = CreatePage(db);
        await page.OnGetAsync(CancellationToken.None);

        Assert.NotNull(page.DernierTournoiEnCours);
        Assert.Equal(tournoi.Id, page.DernierTournoiEnCours.Id);
    }

    [Fact]
    public async Task PlusieursTournoisEligibles_AfficheLePlusRecent()
    {
        await using var db = CreateContext();
        var now = DateTime.UtcNow;
        var ancien = CreateTournament(now.AddHours(-4));
        var recent = CreateTournament(now.AddMinutes(-20));
        var simule = CreateTournament(now.AddMinutes(-5), isSimulated: true);
        var futur = CreateTournament(now.AddHours(1));

        db.Tournaments.AddRange(ancien, recent, simule, futur);
        await db.SaveChangesAsync();

        var page = CreatePage(db);
        await page.OnGetAsync(CancellationToken.None);

        Assert.NotNull(page.DernierTournoiEnCours);
        Assert.Equal(recent.Id, page.DernierTournoiEnCours.Id);
    }
}