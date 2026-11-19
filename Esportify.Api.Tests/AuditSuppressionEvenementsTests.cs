
using System.Net;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

public sealed class AuditSuppressionEvenementsTests
    : IClassFixture<TestDatabaseFixture>
{
    private readonly TestDatabaseFixture _fixture;

    public AuditSuppressionEvenementsTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    private static DateTime GetEndDate(
        DateTime now,
        bool started,
        bool completed)
    {
        if (completed)
        {
            return now.AddHours(-1);
        }

        if (started)
        {
            return now.AddHours(2);
        }

        return now.AddDays(8);
    }

    private async Task<int> CreateAsync(
        string creatorId,
        bool started = false,
        bool completed = false)
    {
        await using var scope = _fixture.Factory.Services
            .CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var now = DateTime.UtcNow;

        var item = new CommunityEvent
        {
            Name = "Audit suppression",
            Description = "Evenement temporaire de test de suppression.",
            CreatorId = creatorId,
            Category = CommunityEventCategory.Classic,
            StartDate = (started || completed)
                ? now.AddHours(-2)
                : now.AddDays(7),
            EndDate = GetEndDate(now, started, completed),
            IsOfficial = false,
            IsSimulated = false,
            IsCompleted = completed,
            CompletedAt = completed ? now.AddMinutes(-30) : null
        };

        db.CommunityEvents.Add(item);
        await db.SaveChangesAsync();

        return item.Id;
    }

    private async Task RemoveOwnEventAsync(int id)
    {
        await using var scope = _fixture.Factory.Services
            .CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var item = await db.CommunityEvents.FindAsync(id);

        if (item is not null)
        {
            db.CommunityEvents.Remove(item);
            await db.SaveChangesAsync();
        }
    }

    private async Task<bool> ExistsAsync(int id)
    {
        await using var scope = _fixture.Factory.Services
            .CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        return await db.CommunityEvents
            .AsNoTracking()
            .AnyAsync(e => e.Id == id);
    }

    // Capture les valeurs persistées pour vérifier qu'un refus HTTP
    // ne modifie pas silencieusement l'événement.
    private async Task<(
        string CreatorId,
        DateTime StartDate,
        DateTime EndDate,
        bool IsCompleted,
        DateTime? CompletedAt)> ReadStateAsync(int id)
    {
        await using var scope = _fixture.Factory.Services
            .CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var item = await db.CommunityEvents
            .AsNoTracking()
            .SingleAsync(e => e.Id == id);

        return (
            item.CreatorId,
            item.StartDate,
            item.EndDate,
            item.IsCompleted,
            item.CompletedAt
        );
    }

    [Fact]
    public async Task Createur_PeutSupprimerEvenementFutur()
    {
        using var creator = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);

        var id = await CreateAsync(_fixture.Player1.Id);

        try
        {
            using var response = await creator.DeleteAsync(
                $"/api/community-events/{id}");

            Assert.Equal(
                HttpStatusCode.NoContent,
                response.StatusCode);

            Assert.False(await ExistsAsync(id));
        }
        finally
        {
            await RemoveOwnEventAsync(id);
        }
    }

    [Fact]
    public async Task AutreJoueur_NePeutPasSupprimer()
    {
        using var stranger = await TestApi.LoginAsync(
            _fixture, _fixture.Player2);

        var id = await CreateAsync(_fixture.Player1.Id);

        try
        {
            var before = await ReadStateAsync(id);

            using var response = await stranger.DeleteAsync(
                $"/api/community-events/{id}");

            Assert.Equal(
                HttpStatusCode.Forbidden,
                response.StatusCode);

            Assert.Equal(before, await ReadStateAsync(id));
        }
        finally
        {
            await RemoveOwnEventAsync(id);
        }
    }

    [Fact]
    public async Task EvenementDemarre_SuppressionRefusee()
    {
        using var creator = await TestApi.LoginAsync(
            _fixture, _fixture.Player1);

        var id = await CreateAsync(
            _fixture.Player1.Id,
            started: true);

        try
        {
            var before = await ReadStateAsync(id);

            using var response = await creator.DeleteAsync(
                $"/api/community-events/{id}");

            Assert.Equal(
                HttpStatusCode.Conflict,
                response.StatusCode);

            Assert.Equal(before, await ReadStateAsync(id));
        }
        finally
        {
            await RemoveOwnEventAsync(id);
        }
    }

    [Fact]
    public async Task Archive_RefuseEvenementNonCloture()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var id = await CreateAsync(_fixture.Player1.Id);

        try
        {
            var before = await ReadStateAsync(id);

            using var response = await admin.DeleteAsync(
                $"/api/community-events/{id}/archive");

            Assert.Equal(
                HttpStatusCode.Conflict,
                response.StatusCode);

            Assert.Equal(before, await ReadStateAsync(id));
        }
        finally
        {
            await RemoveOwnEventAsync(id);
        }
    }

    [Fact]
    public async Task Archive_AdminSupprimeEvenementCloture()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture, _fixture.Admin);

        var id = await CreateAsync(
            _fixture.Player1.Id,
            completed: true);

        try
        {
            using var response = await admin.DeleteAsync(
                $"/api/community-events/{id}/archive");

            Assert.Equal(
                HttpStatusCode.NoContent,
                response.StatusCode);

            Assert.False(await ExistsAsync(id));
        }
        finally
        {
            await RemoveOwnEventAsync(id);
        }
    }
}
