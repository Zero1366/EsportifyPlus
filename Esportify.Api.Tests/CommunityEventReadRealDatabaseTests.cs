using Esportify.Api.Data;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Esportify.Api.Tests;

// Vérifie la lecture des événements sur le vrai fournisseur PostgreSQL de test.
// Aucune migration, aucune suppression globale et aucun serveur SMTP réel.
/// <summary>Classe de tests ou de support des tests : CommunityEventReadRealDatabaseTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IClassFixture&lt;TestDatabaseFixture&gt;.</remarks>
public sealed class CommunityEventReadRealDatabaseTests : IClassFixture<TestDatabaseFixture>
{
    /// <summary>Champ _fixture de type TestDatabaseFixture.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly TestDatabaseFixture _fixture;

    /// <summary>Initialise une instance de CommunityEventReadRealDatabaseTests avec les dépendances indiquées par la signature.</summary>
    /// <param name="fixture">Paramètre fixture de type TestDatabaseFixture.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public CommunityEventReadRealDatabaseTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Scénario de test : GetVisibleEventsAsync FiltreLesCategoriesEtRespecteLeTri.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, NewGuid, CreateEvent, AddDays, AddRange, SaveChangesAsync, GetVisibleEventsAsync, Contains, True, FindIndex, DoesNotContain, DeleteCreatedEventsAsync.</remarks>
    [Fact]
    public async Task GetVisibleEventsAsync_FiltreLesCategoriesEtRespecteLeTri()
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<CommunityEventService>();
        var prefix = $"ValidationLecture-{Guid.NewGuid():N}";
        var now = DateTime.UtcNow;

        var official = CreateEvent(prefix + "-officiel", true, now.AddDays(2));
        var community = CreateEvent(prefix + "-communautaire", false, now.AddDays(1));
        var ids = new List<int>();

        try
        {
            db.CommunityEvents.AddRange(official, community);
            await db.SaveChangesAsync();
            ids.AddRange([official.Id, community.Id]);

            var all = await service.GetVisibleEventsAsync();
            var officials = await service.GetVisibleEventsAsync(" OFFICIAL ");
            var communities = await service.GetVisibleEventsAsync("community");

            Assert.Contains(all, item => item.Id == official.Id);
            Assert.Contains(all, item => item.Id == community.Id);
            Assert.True(all.FindIndex(item => item.Id == community.Id) <
                        all.FindIndex(item => item.Id == official.Id));

            Assert.Contains(officials, item => item.Id == official.Id);
            Assert.DoesNotContain(officials, item => item.Id == community.Id);
            Assert.Contains(communities, item => item.Id == community.Id);
            Assert.DoesNotContain(communities, item => item.Id == official.Id);
        }
        finally
        {
            await DeleteCreatedEventsAsync(db, ids);
        }
    }

    /// <summary>Scénario de test : GetByIdAsync RetrouveUnEvenementEtRejetteUnIdentifiantAbsent.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, CreateEvent, NewGuid, AddDays, Add, SaveChangesAsync, GetByIdAsync, NotNull, Equal, Null, DeleteCreatedEventsAsync.</remarks>
    [Fact]
    public async Task GetByIdAsync_RetrouveUnEvenementEtRejetteUnIdentifiantAbsent()
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<CommunityEventService>();
        var item = CreateEvent(
            $"ValidationRecherche-{Guid.NewGuid():N}",
            false,
            DateTime.UtcNow.AddDays(1));

        var id = 0;
        try
        {
            db.CommunityEvents.Add(item);
            await db.SaveChangesAsync();
            id = item.Id;

            var found = await service.GetByIdAsync(id);
            var absent = await service.GetByIdAsync(-1);

            Assert.NotNull(found);
            Assert.Equal(id, found.Id);
            Assert.Equal(item.Name, found.Name);
            Assert.Null(absent);
        }
        finally
        {
            if (id > 0)
            {
                await DeleteCreatedEventsAsync(db, [id]);
            }
        }
    }

    /// <summary>Création : CreateEvent (CommunityEventReadRealDatabaseTests).</summary>
    /// <param name="name">Paramètre name de type string.</param>
    /// <param name="isOfficial">Paramètre isOfficial de type bool.</param>
    /// <param name="start">Paramètre start de type DateTime.</param>
    /// <returns>Résultat de type CommunityEvent.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : AddHours.</remarks>
    private CommunityEvent CreateEvent(string name, bool isOfficial, DateTime start)
    {
        return new CommunityEvent
        {
            Name = name,
            Description = "Événement temporaire destiné à la validation PostgreSQL.",
            CreatorId = _fixture.Admin.Id,
            Category = CommunityEventCategory.Classic,
            IsOfficial = isOfficial,
            IsSimulated = false,
            StartDate = start,
            EndDate = start.AddHours(1)
        };
    }

    /// <summary>Suppression : DeleteCreatedEventsAsync (CommunityEventReadRealDatabaseTests).</summary>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <param name="ids">Paramètre ids de type IReadOnlyCollection&lt;int&gt;.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToListAsync, Where, Contains, RemoveRange, SaveChangesAsync.</remarks>
    private static async Task DeleteCreatedEventsAsync(AppDbContext db, IReadOnlyCollection<int> ids)
    {
        if (ids.Count == 0)
        {
            return;
        }

        // Supprimer uniquement les entités créées par ce test.
        var created = await db.CommunityEvents
            .Where(item => ids.Contains(item.Id))
            .ToListAsync();

        db.CommunityEvents.RemoveRange(created);
        await db.SaveChangesAsync();
    }
}