using System.Net;
using System.Text.Json;
using Esportify.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

public sealed class AuditInscriptionsComplementairesTests
{
    private static async Task<int> CountRegistrationsAsync(
        TestDatabaseFixture fixture,
        int tournamentId,
        string playerId)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await db.TournamentRegistrations
            .AsNoTracking()
            .CountAsync(r => r.TournamentId == tournamentId &&
                             r.PlayerId == playerId);
    }

    [Fact]
    public async Task Mine_RetourneInscriptionDuJoueurPuisTableauVide()
    {
        await using var fixture = new TestDatabaseFixture();
        await fixture.InitializeAsync();

        using var admin = await TestApi.LoginAsync(fixture, fixture.Admin);
        using var player = await TestApi.LoginAsync(fixture, fixture.Player1);

        var id = await TestApi.CreateTournamentAsync(admin, 4);

        try
        {
            var url = TestApi.RegistrationUrl(id);

            using (var before = await player.GetAsync(url + "/mine"))
            {
                Assert.Equal(HttpStatusCode.OK, before.StatusCode);
                using var json = JsonDocument.Parse(
                    await before.Content.ReadAsStringAsync());
                Assert.Equal(0, json.RootElement.GetArrayLength());
            }

            Assert.Equal(0, await CountRegistrationsAsync(
                fixture, id, fixture.Player1.Id));

            using (var register = await player.PostAsync(url, null))
            {
                Assert.Equal(HttpStatusCode.Created, register.StatusCode);
            }

            using (var after = await player.GetAsync(url + "/mine"))
            {
                Assert.Equal(HttpStatusCode.OK, after.StatusCode);
                using var json = JsonDocument.Parse(
                    await after.Content.ReadAsStringAsync());

                Assert.Equal(1, json.RootElement.GetArrayLength());
                Assert.Equal(
                    id,
                    json.RootElement[0]
                        .GetProperty("tournamentId").GetInt32());
            }

            Assert.Equal(1, await CountRegistrationsAsync(
                fixture, id, fixture.Player1.Id));

            using (var delete = await player.DeleteAsync(url))
            {
                Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
            }

            using (var empty = await player.GetAsync(url + "/mine"))
            {
                Assert.Equal(HttpStatusCode.OK, empty.StatusCode);
                using var json = JsonDocument.Parse(
                    await empty.Content.ReadAsStringAsync());
                Assert.Equal(0, json.RootElement.GetArrayLength());
            }

            Assert.Equal(0, await CountRegistrationsAsync(
                fixture, id, fixture.Player1.Id));
        }
        finally
        {
            await TestApi.DeleteTournamentAsync(admin, id);
        }
    }

    [Fact]
    public async Task TournoiInexistant_CountEtMineRetournent404()
    {
        await using var fixture = new TestDatabaseFixture();
        await fixture.InitializeAsync();

        using var player = await TestApi.LoginAsync(
            fixture, fixture.Player1);

        var url = TestApi.RegistrationUrl(int.MaxValue);

        using var count = await player.GetAsync(url + "/count");
        using var mine = await player.GetAsync(url + "/mine");

        Assert.Equal(HttpStatusCode.NotFound, count.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, mine.StatusCode);
    }

    [Fact]
    public async Task DesinscriptionSansInscriptionRetourne404()
    {
        await using var fixture = new TestDatabaseFixture();
        await fixture.InitializeAsync();

        using var admin = await TestApi.LoginAsync(
            fixture, fixture.Admin);
        using var player = await TestApi.LoginAsync(
            fixture, fixture.Player1);

        var id = await TestApi.CreateTournamentAsync(admin, 4);

        try
        {
            Assert.Equal(0, await CountRegistrationsAsync(
                fixture, id, fixture.Player1.Id));

            using var response = await player.DeleteAsync(
                TestApi.RegistrationUrl(id));

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal(0, await CountRegistrationsAsync(
                fixture, id, fixture.Player1.Id));
        }
        finally
        {
            await TestApi.DeleteTournamentAsync(admin, id);
        }
    }

    [Fact]
    public async Task AdministrateurNePeutPasSInscrireCommeJoueur()
    {
        await using var fixture = new TestDatabaseFixture();
        await fixture.InitializeAsync();

        using var admin = await TestApi.LoginAsync(
            fixture, fixture.Admin);

        var id = await TestApi.CreateTournamentAsync(admin, 4);

        try
        {
            using var registration = await admin.PostAsync(
                TestApi.RegistrationUrl(id), null);

            Assert.Equal(HttpStatusCode.Forbidden, registration.StatusCode);
            Assert.Equal(0, await CountRegistrationsAsync(
                fixture, id, fixture.Admin.Id));
        }
        finally
        {
            await TestApi.DeleteTournamentAsync(admin, id);
        }
    }
}