
using System.Net;
using System.Text.Json;
using Esportify.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : TournamentConcurrencyTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public class TournamentConcurrencyTests
{
    /// <summary>Scénario de test : Tournament Must Not Exceed Capacity.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : InitializeAsync, LoginAsync, CreateTournamentAsync, RegistrationUrl, PostAsync, WhenAll, Equal, Count, GetAsync, ParseAsync, ReadAsStreamAsync, GetInt32, GetProperty, CreateAsyncScope.</remarks>
    [Fact]
    public async Task Tournament_Must_Not_Exceed_Capacity()
    {
        await using var fixture = new TestDatabaseFixture();
        await fixture.InitializeAsync();

        using var admin = await TestApi.LoginAsync(fixture, fixture.Admin);
        using var player1 = await TestApi.LoginAsync(fixture, fixture.Player1);
        using var player2 = await TestApi.LoginAsync(fixture, fixture.Player2);
        using var player3 = await TestApi.LoginAsync(fixture, fixture.Player3);

        var tournamentId = await TestApi.CreateTournamentAsync(admin, 2);

        try
        {
            var url = TestApi.RegistrationUrl(tournamentId);

            // Trois joueurs distincts tentent simultanement
            // de prendre deux places.
            var requests = new[]
            {
                player1.PostAsync(url, null),
                player2.PostAsync(url, null),
                player3.PostAsync(url, null)
            };

            var responses = await Task.WhenAll(requests);

            try
            {
                Assert.Equal(
                    2,
                    responses.Count(response =>
                        response.StatusCode == HttpStatusCode.Created));

                Assert.Equal(
                    1,
                    responses.Count(response =>
                        response.StatusCode == HttpStatusCode.Conflict));

                using var countResponse = await admin.GetAsync(url + "/count");

                Assert.Equal(
                    HttpStatusCode.OK,
                    countResponse.StatusCode);

                using var json = await JsonDocument.ParseAsync(
                    await countResponse.Content.ReadAsStreamAsync());

                Assert.Equal(
                    2,
                    json.RootElement.GetProperty("count").GetInt32());

                // Verifier les inscriptions reellement enregistrees
                // dans la base PostgreSQL de test.
                await using var scope =
                    fixture.Factory.Services.CreateAsyncScope();

                var db = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                var registeredPlayerIds = await db.TournamentRegistrations
                    .AsNoTracking()
                    .Where(registration =>
                        registration.TournamentId == tournamentId)
                    .Select(registration => registration.PlayerId)
                    .ToListAsync();

                Assert.Equal(2, registeredPlayerIds.Count);
                Assert.Equal(2, registeredPlayerIds.Distinct().Count());

                var expectedPlayerIds = new HashSet<string>
                {
                    fixture.Player1.Id,
                    fixture.Player2.Id,
                    fixture.Player3.Id
                };

                Assert.All(registeredPlayerIds, id =>
                    Assert.Contains(id, expectedPlayerIds));
            }
            finally
            {
                foreach (var response in responses)
                {
                    response.Dispose();
                }
            }
        }
        finally
        {
            // Nettoyer les inscriptions creees par ce test
            // avant de supprimer le tournoi.
            await using (var scope =
                fixture.Factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                await db.TournamentRegistrations
                    .Where(registration =>
                        registration.TournamentId == tournamentId)
                    .ExecuteDeleteAsync();
            }

            // Le tournoi ne possede plus d'inscriptions :
            // la suppression normale peut etre effectuee.
            await TestApi.DeleteTournamentAsync(admin, tournamentId);
        }
    }
}
