using Esportify.Api.Data;
using Esportify.Api.Models;
using Esportify.Api.Pages;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : IndexPageP01Tests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public sealed class IndexPageP01Tests
{
    /// <summary>Création : CreateContext (IndexPageP01Tests).</summary>
    /// <returns>Résultat de type AppDbContext.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : UseInMemoryDatabase, NewGuid.</remarks>
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"index-p01-{Guid.NewGuid():N}")
            .Options;

        return new AppDbContext(options);
    }

    // Comme dans une requête anonyme réelle, IndexModel doit disposer
    // d'un HttpContext pour accéder à User.Identity.
    /// <summary>Création : CreatePage (IndexPageP01Tests).</summary>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <returns>Résultat de type IndexModel.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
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

    /// <summary>Création : CreateTournament (IndexPageP01Tests).</summary>
    /// <param name="startDate">Paramètre startDate de type DateTime.</param>
    /// <param name="isCompleted">Paramètre isCompleted de type bool.</param>
    /// <param name="isSimulated">Paramètre isSimulated de type bool.</param>
    /// <returns>Résultat de type Tournament.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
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

    /// <summary>Scénario de test : AucunTournoiEligible NAfficheAucunTournoiEnCours.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateContext, AddRange, CreateTournament, AddHours, SaveChangesAsync, CreatePage, OnGetAsync, Null.</remarks>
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

    /// <summary>Scénario de test : UnTournoiEligible AfficheCeTournoi.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateContext, CreateTournament, AddHours, Add, SaveChangesAsync, CreatePage, OnGetAsync, NotNull, Equal.</remarks>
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

    /// <summary>Scénario de test : PlusieursTournoisEligibles AfficheLePlusRecent.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateContext, CreateTournament, AddHours, AddMinutes, AddRange, SaveChangesAsync, CreatePage, OnGetAsync, NotNull, Equal.</remarks>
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