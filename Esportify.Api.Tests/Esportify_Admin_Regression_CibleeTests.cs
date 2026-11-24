using System.Net;
using System.Text.Json;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

public sealed class EsportifyAdminRegressionCibleeTests
    : IClassFixture<TestDatabaseFixture>
{
    private const int LegacyMaximumUsers = 300;

    private readonly TestDatabaseFixture _fixture;

    public EsportifyAdminRegressionCibleeTests(
        TestDatabaseFixture fixture)
        => _fixture = fixture;

    private async Task<AppUser> ReadUserAsync(string id)
    {
        await using var scope =
            _fixture.Factory.Services.CreateAsyncScope();

        var users = scope.ServiceProvider
            .GetRequiredService<UserManager<AppUser>>();

        return await users.FindByIdAsync(id)
            ?? throw new InvalidOperationException(
                "Compte de test manquant.");
    }

    // Les joueurs de la fixture sont partagés.
    // Une assertion ne doit pas laisser un compte suspendu.
    private async Task ReactivateIfLockedAsync(
        HttpClient admin,
        string id)
    {
        await using var scope =
            _fixture.Factory.Services.CreateAsyncScope();

        var users = scope.ServiceProvider
            .GetRequiredService<UserManager<AppUser>>();

        var user = await users.FindByIdAsync(id)
            ?? throw new InvalidOperationException(
                "Compte de test manquant.");

        var lockoutEnd =
            await users.GetLockoutEndDateAsync(user);

        if (lockoutEnd is not null &&
            lockoutEnd > DateTimeOffset.UtcNow)
        {
            using var response = await admin.PostAsync(
                $"/api/admin/users/{id}/reactivate",
                null);

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);
        }
    }

    [Fact]
    public async Task Suspension_EnregistreVerrouillageEtChangeSecurityStamp()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture,
            _fixture.Admin);

        var id = _fixture.Player1.Id;
        var before = await ReadUserAsync(id);
        var oldStamp = before.SecurityStamp;
        var start = DateTimeOffset.UtcNow;

        try
        {
            using var response = await admin.PostAsync(
                $"/api/admin/users/{id}/suspend",
                null);

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var after = await ReadUserAsync(id);

            Assert.True(after.LockoutEnabled);
            Assert.NotNull(after.LockoutEnd);

            Assert.True(
                after.LockoutEnd >=
                start.AddDays(7).AddMinutes(-1));

            Assert.NotEqual(
                oldStamp,
                after.SecurityStamp);

            using var reactivate = await admin.PostAsync(
                $"/api/admin/users/{id}/reactivate",
                null);

            Assert.Equal(
                HttpStatusCode.OK,
                reactivate.StatusCode);

            var active = await ReadUserAsync(id);

            Assert.True(
                active.LockoutEnd is null ||
                active.LockoutEnd <= DateTimeOffset.UtcNow);
        }
        finally
        {
            await ReactivateIfLockedAsync(admin, id);
        }
    }

    [Fact]
    public async Task Reactivation_ReinitialiseLeCompteurDEchecs()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture,
            _fixture.Admin);

        var id = _fixture.Player2.Id;

        try
        {
            await using (
                var scope =
                    _fixture.Factory.Services.CreateAsyncScope())
            {
                var users = scope.ServiceProvider
                    .GetRequiredService<UserManager<AppUser>>();

                var player = await users.FindByIdAsync(id)
                    ?? throw new InvalidOperationException(
                        "Compte de test manquant.");

                Assert.Equal(
                    0,
                    await users.GetAccessFailedCountAsync(player));

                Assert.True(
                    (await users.AccessFailedAsync(player)).Succeeded);

                Assert.True(
                    await users.GetAccessFailedCountAsync(player) > 0);
            }

            using var suspend = await admin.PostAsync(
                $"/api/admin/users/{id}/suspend",
                null);

            Assert.Equal(
                HttpStatusCode.OK,
                suspend.StatusCode);

            using var reactivate = await admin.PostAsync(
                $"/api/admin/users/{id}/reactivate",
                null);

            Assert.Equal(
                HttpStatusCode.OK,
                reactivate.StatusCode);

            var after = await ReadUserAsync(id);

            Assert.Equal(0, after.AccessFailedCount);

            Assert.True(
                after.LockoutEnd is null ||
                after.LockoutEnd <= DateTimeOffset.UtcNow);
        }
        finally
        {
            await ReactivateIfLockedAsync(admin, id);

            // Nettoyer le compteur modifié par ce scénario.
            await using var scope =
                _fixture.Factory.Services.CreateAsyncScope();

            var users = scope.ServiceProvider
                .GetRequiredService<UserManager<AppUser>>();

            var user = await users.FindByIdAsync(id)
                ?? throw new InvalidOperationException(
                    "Compte de test manquant.");

            var reset =
                await users.ResetAccessFailedCountAsync(user);

            Assert.True(reset.Succeeded);
        }
    }

    [Fact]
    public async Task RefusSuspensionAdmin_PreserveLeSecurityStamp()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture,
            _fixture.Admin);

        var id = _fixture.Admin.Id;
        var before = await ReadUserAsync(id);

        using var response = await admin.PostAsync(
            $"/api/admin/users/{id}/suspend",
            null);

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);

        var after = await ReadUserAsync(id);

        Assert.Equal(
            before.SecurityStamp,
            after.SecurityStamp);

        Assert.Equal(
            before.LockoutEnd,
            after.LockoutEnd);
    }

    [Fact]
    public async Task ReactivationCompteActif_EstRefuseeSansMutation()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture,
            _fixture.Admin);

        var id = _fixture.Player3.Id;
        var before = await ReadUserAsync(id);

        using var response = await admin.PostAsync(
            $"/api/admin/users/{id}/reactivate",
            null);

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);

        var after = await ReadUserAsync(id);

        Assert.Equal(
            before.SecurityStamp,
            after.SecurityStamp);

        Assert.Equal(
            before.AccessFailedCount,
            after.AccessFailedCount);

        Assert.Equal(
            before.LockoutEnd,
            after.LockoutEnd);
    }

    [Fact]
    public async Task ListeHistoriqueEtPagee_RestentCompatibles()
    {
        using var admin = await TestApi.LoginAsync(
            _fixture,
            _fixture.Admin);

        using var paged = await admin.GetAsync(
            "/api/admin/users/paged?page=1&pageSize=100");

        Assert.Equal(
            HttpStatusCode.OK,
            paged.StatusCode);

        using var pagedJson = JsonDocument.Parse(
            await paged.Content.ReadAsStringAsync());

        var pagedRoot = pagedJson.RootElement;
        var items = pagedRoot.GetProperty("items");
        var total = pagedRoot.GetProperty("total").GetInt32();

        Assert.Equal(JsonValueKind.Array, items.ValueKind);
        Assert.True(total >= 4);

        Assert.Equal(
            Math.Min(total, 100),
            items.GetArrayLength());

        Assert.Equal(
            1,
            pagedRoot.GetProperty("page").GetInt32());

        Assert.Equal(
            100,
            pagedRoot.GetProperty("pageSize").GetInt32());

        using var legacy = await admin.GetAsync(
            "/api/admin/users");

        if (total > LegacyMaximumUsers)
        {
            await AssertLegacyLimitAsync(legacy);
        }
        else
        {
            await AssertLegacyListAsync(legacy, total);
        }
    }

    private static async Task AssertLegacyLimitAsync(
        HttpResponseMessage response)
    {
        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);

        using var json = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var message = json.RootElement
            .GetProperty("message")
            .GetString() ?? string.Empty;

        Assert.Contains("300", message);
        Assert.Contains("/api/admin/users/paged", message);
    }

    private async Task AssertLegacyListAsync(
        HttpResponseMessage response,
        int expectedTotal)
    {
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        using var json = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Equal(
            JsonValueKind.Array,
            json.RootElement.ValueKind);

        Assert.Equal(
            expectedTotal,
            json.RootElement.GetArrayLength());

        var ids = json.RootElement
            .EnumerateArray()
            .Select(item => item.GetProperty("id").GetString())
            .ToHashSet();

        Assert.Contains(_fixture.Admin.Id, ids);
        Assert.Contains(_fixture.Player1.Id, ids);
    }
}