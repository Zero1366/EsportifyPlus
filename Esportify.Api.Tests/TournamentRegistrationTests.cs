
using System.Net;
using Esportify.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : TournamentRegistrationTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public sealed class TournamentRegistrationTests
{
    /// <summary>Scénario de test : InscriptionEnDouble EstRefuseeSansDoublonEnBase.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : InitializeAsync, LoginAsync, CreateTournamentAsync, RegistrationUrl, PostAsync, Equal, CreateAsyncScope, GetRequiredService, ToListAsync, Select, Where, AsNoTracking, Single, ExecuteDeleteAsync.</remarks>
    [Fact]
    public async Task InscriptionEnDouble_EstRefuseeSansDoublonEnBase()
    {
        await using var fixture = new TestDatabaseFixture();
        await fixture.InitializeAsync();

        using var admin = await TestApi.LoginAsync(
            fixture, fixture.Admin);
        using var player = await TestApi.LoginAsync(
            fixture, fixture.Player1);

        var tournamentId = await TestApi.CreateTournamentAsync(admin, 16);

        try
        {
            var url = TestApi.RegistrationUrl(tournamentId);

            using (var first = await player.PostAsync(url, null))
            {
                Assert.Equal(HttpStatusCode.Created, first.StatusCode);
            }

            using (var duplicate = await player.PostAsync(url, null))
            {
                Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
            }

            await using var scope =
                fixture.Factory.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var registrations = await db.TournamentRegistrations
                .AsNoTracking()
                .Where(r => r.TournamentId == tournamentId)
                .Select(r => r.PlayerId)
                .ToListAsync();

            Assert.Equal(
                fixture.Player1.Id,
                Assert.Single(registrations));
        }
        finally
        {
            // Nettoyer uniquement les inscriptions du tournoi
            // créé par ce test dans la base de tests isolée.
            await using (var scope =
                fixture.Factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                await db.TournamentRegistrations
                    .Where(r => r.TournamentId == tournamentId)
                    .ExecuteDeleteAsync();
            }

            // Le tournoi ne possède plus d'inscriptions.
            await TestApi.DeleteTournamentAsync(admin, tournamentId);
        }
    }
}
