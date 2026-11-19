using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Esportify.Api.Tests;

public class TournamentPagesTests
{
    [Fact]
    public async Task PlayerPageShowsAndReflectsTournamentRegistration()
    {
        await using var fixture = new TestDatabaseFixture();
        await fixture.InitializeAsync();

        using var admin = await TestApi.LoginAsync(fixture, fixture.Admin);
        using var player = await TestApi.LoginAsync(fixture, fixture.Player1);
        var tournamentId = await TestApi.CreateTournamentAsync(admin, 16);

        try
        {
            var endpoint = TestApi.RegistrationUrl(tournamentId);
            var escapedEndpoint = Regex.Escape(endpoint);

            using var initialPage = await player.GetAsync("/Tournois");
            Assert.Equal(HttpStatusCode.OK, initialPage.StatusCode);

            var initialHtml = await initialPage.Content.ReadAsStringAsync();

            Assert.Contains(
                $"data-endpoint=\"{endpoint}\"",
                initialHtml);

            // Accepter les espaces et retours à la ligne HTML.
            Assert.Matches(
                @"data-registration-count\s*>\s*0\s*</span>",
                initialHtml);

            using var registration = await player.PostAsync(endpoint, null);
            Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

            using var registeredPage = await player.GetAsync("/Tournois");
            Assert.Equal(HttpStatusCode.OK, registeredPage.StatusCode);

            var registeredHtml = await registeredPage.Content.ReadAsStringAsync();

            // Le formulaire de désinscription doit exister.
            Assert.Matches(
                $@"data-method=""DELETE""\s+data-endpoint=""{escapedEndpoint}""",
                registeredHtml);

            using var unregister = await player.DeleteAsync(endpoint);
            Assert.Equal(HttpStatusCode.NoContent, unregister.StatusCode);

            using var unregisteredPage = await player.GetAsync("/Tournois");
            Assert.Equal(HttpStatusCode.OK, unregisteredPage.StatusCode);

            var unregisteredHtml = await unregisteredPage.Content.ReadAsStringAsync();

            // Le formulaire d'inscription doit toujours exister.
            Assert.Matches(
                $@"data-method=""POST""\s+data-endpoint=""{escapedEndpoint}""",
                unregisteredHtml);
        }
        finally
        {
            await TestApi.DeleteTournamentAsync(admin, tournamentId);
        }
    }

    [Fact]
    public async Task AdminPageExposesOfficialTournamentAndLiteDbNoteActions()
    {
        await using var fixture = new TestDatabaseFixture();
        await fixture.InitializeAsync();

        using var admin = await TestApi.LoginAsync(fixture, fixture.Admin);
        var tournamentId = await TestApi.CreateTournamentAsync(admin, 16);
        Guid? noteId = null;

        try
        {
            using var noteResponse = await admin.PostAsJsonAsync(
                "/api/project-notes",
                new
                {
                    title = "Admin page integration test",
                    content = "Temporary note for an isolated integration test."
                });

            Assert.Equal(HttpStatusCode.Created, noteResponse.StatusCode);

            using var noteJson = await JsonDocument.ParseAsync(
                await noteResponse.Content.ReadAsStreamAsync());

            noteId = noteJson.RootElement.GetProperty("id").GetGuid();

            // Les formulaires de gestion des tournois se trouvent désormais
            // sur /Tournois, et non sur /Administration.
            using var tournamentPage = await admin.GetAsync("/Tournois");
            Assert.Equal(HttpStatusCode.OK, tournamentPage.StatusCode);

            var tournamentHtml = await tournamentPage.Content.ReadAsStringAsync();

            AssertFormAction(
                tournamentHtml,
                "POST",
                "/api/tournaments");

            // Un tournoi officiel créé par Admin doit apparaître sur la page.
            // Le formulaire PUT appartient aux tournois communautaires
            // et n'est pas attendu pour ce tournoi officiel.
            Assert.Contains(
                $"data-tournament-id=\"{tournamentId}\"",
                tournamentHtml);
            Assert.Contains("data-tournament-panel=\"official\"", tournamentHtml);

            // L'administration conserve les comptes et les notes LiteDB.
            using var adminPage = await admin.GetAsync("/Administration");
            Assert.Equal(HttpStatusCode.OK, adminPage.StatusCode);

            var adminHtml = await adminPage.Content.ReadAsStringAsync();

            Assert.Contains("data-admin-users", adminHtml);
            Assert.Contains("Admin page integration test", adminHtml);
            Assert.Contains($"/api/project-notes/{noteId}", adminHtml);
        }
        finally
        {
            try
            {
                if (noteId.HasValue)
                {
                    using var deleteNote = await admin.DeleteAsync(
                        $"/api/project-notes/{noteId}");

                    Assert.Equal(HttpStatusCode.NoContent, deleteNote.StatusCode);
                }
            }
            finally
            {
                await TestApi.DeleteTournamentAsync(admin, tournamentId);
            }
        }
    }

    private static void AssertFormAction(
        string html,
        string method,
        string endpoint)
    {
        // Vérifier les deux attributs sur une même balise <form>,
        // sans dépendre de leur ordre ou des retours à la ligne.
        var pattern =
            @"<form\b" +
            @"(?=[^>]*\bdata-method\s*=\s*""" + Regex.Escape(method) + @""")" +
            @"(?=[^>]*\bdata-endpoint\s*=\s*""" + Regex.Escape(endpoint) + @""")" +
            @"[^>]*>";

        Assert.Matches(pattern, html);
    }
}