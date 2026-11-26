using Esportify.Api.Data;
using Esportify.Api.Models;
using Esportify.Api.Pages;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : CommunityEventP04IntegrationTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public sealed class CommunityEventP04IntegrationTests
{
    /// <summary>Constante ExplicitApproval de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string ExplicitApproval = "YES_TEST_DB_ONLY";

    /// <summary>Scénario de test : EvenementReelEstClotureArchiveUneSeuleFois.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : GetEnvironmentVariable, VerifierBaseTest, CreateAsyncScope, GetRequiredService, Any, GetPendingMigrationsAsync, AnyAsync, AsNoTracking, FirstOrDefaultAsync, Select, IsNullOrWhiteSpace, ToString, NewGuid, AddMinutes.</remarks>
    [Fact]
    public async Task EvenementReelEstClotureArchiveUneSeuleFois()
    {
        // Ce test ecrit dans esportify_test : execution volontaire uniquement.
        if (Environment.GetEnvironmentVariable("ESPORTIFY_P04_WRITE_TEST")
            != ExplicitApproval)
        {
            throw new InvalidOperationException(
                "Test P0.4 non autorise : definir " +
                "ESPORTIFY_P04_WRITE_TEST=YES_TEST_DB_ONLY.");
        }

        await using var factory = new EsportifyWebApplicationFactory();
        factory.VerifierBaseTest();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider
            .GetRequiredService<CommunityEventSimulationService>();

        // Ne jamais creer ni mettre a jour le schema.
        if ((await db.Database.GetPendingMigrationsAsync()).Any())
        {
            throw new InvalidOperationException(
                "Migrations manquantes dans esportify_test : test annule.");
        }

        // Le service traite TOUS les evenements dus : refuser de toucher
        // a des evenements deja presents dans la base de test.
        var now = DateTime.UtcNow;
        var otherDueEvents = await db.CommunityEvents
            .AsNoTracking()
            .AnyAsync(e => !e.IsCompleted && e.StartDate <= now &&
                ((e.IsOfficial && e.IsSimulated) || e.EndDate <= now));

        if (otherDueEvents)
        {
            throw new InvalidOperationException(
                "Des evenements existants sont en attente de traitement " +
                "dans esportify_test. Test annule sans ecriture.");
        }

        // Reutiliser uniquement un compte deja present : aucun compte cree.
        var creatorId = await db.Users.AsNoTracking()
            .Select(u => u.Id)
            .FirstOrDefaultAsync();

        if (string.IsNullOrWhiteSpace(creatorId))
        {
            throw new InvalidOperationException(
                "Aucun compte existant dans esportify_test. " +
                "Test annule sans creation de compte.");
        }

        var eventName = "P04-INTEGRATION-" + Guid.NewGuid().ToString("N");
        var testEventId = 0;

        try
        {
            var testEvent = new CommunityEvent
            {
                Name = eventName,
                Description = "Evenement ephemere reserve au test P0.4.",
                Category = CommunityEventCategory.Classic,
                CreatorId = creatorId,
                IsOfficial = false,
                IsSimulated = false,
                StartDate = now.AddMinutes(-10),
                EndDate = now.AddMinutes(-5),
                IsCompleted = false,
                CompletedAt = null
            };

            db.CommunityEvents.Add(testEvent);
            await db.SaveChangesAsync();
            testEventId = testEvent.Id;

            // Premiere passe : cloture, horodatage et rapport.
            var firstPass = await service.ProcessDueEventsAsync(
                CancellationToken.None);
            Assert.Equal(1, firstPass);

            db.ChangeTracker.Clear();
            var closedEvent = await db.CommunityEvents
                .AsNoTracking()
                .SingleAsync(e => e.Id == testEventId);

            Assert.True(closedEvent.IsCompleted);
            Assert.NotNull(closedEvent.CompletedAt);
            Assert.True(closedEvent.CompletedAt >= closedEvent.EndDate);

            var activities = await db.CommunityEventActivities
                .AsNoTracking()
                .Where(a => a.CommunityEventId == testEventId &&
                            a.ActivityType == "completed")
                .ToListAsync();

            var report = Assert.Single(activities);
            Assert.Equal(long.MaxValue, report.SequenceNumber);
            Assert.Contains("participation(s) enregistrée(s)", report.Description);

            // Fournir a la PageModel son contexte HTTP anonyme de test.
            // Sans ce contexte, IndexModel.User est indisponible.
            var home = new IndexModel(db)
            {
                PageContext = new PageContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };

            // La page d'accueil doit ranger cet evenement dans les archives.
            await home.OnGetAsync(CancellationToken.None);
            Assert.Contains(home.EvenementsArchives,
                e => e.Id == testEventId);
            Assert.True(home.RapportsEvenements.ContainsKey(testEventId));

            // Deuxieme passe : ne doit ni retraiter, ni dupliquer le rapport.
            var secondPass = await service.ProcessDueEventsAsync(
                CancellationToken.None);
            Assert.Equal(0, secondPass);

            var reportCount = await db.CommunityEventActivities
                .AsNoTracking()
                .CountAsync(a => a.CommunityEventId == testEventId &&
                                 a.ActivityType == "completed");
            Assert.Equal(1, reportCount);
        }
        finally
        {
            // Nettoyage uniquement de l'evenement cree par CE test.
            // Les activites sont supprimees par la cascade existante.
            if (testEventId > 0)
            {
                db.ChangeTracker.Clear();
                var createdEvent = await db.CommunityEvents
                    .SingleOrDefaultAsync(e => e.Id == testEventId &&
                                           e.Name == eventName);
                if (createdEvent is not null)
                {
                    db.CommunityEvents.Remove(createdEvent);
                    await db.SaveChangesAsync();
                }
            }
        }
    }
}