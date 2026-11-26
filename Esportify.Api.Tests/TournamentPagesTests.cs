using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : TournamentPagesTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public class TournamentPagesTests
{
    /// <summary>Constante TournamentPageSize de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 50.</remarks>
    private const int TournamentPageSize = 50;

    /// <summary>Scénario de test : PlayerPageShowsAndReflectsTournamentRegistration.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : InitializeAsync, LoginAsync, CreateTournamentAsync, RegistrationUrl, Escape, FindTournamentPageAsync, Contains, Matches, PostAsync, Equal, DeleteAsync, DeleteTournamentAsync.</remarks>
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

            var initialHtml = await FindTournamentPageAsync(
                player,
                tournamentId);

            Assert.Contains(
                $"data-endpoint=\"{endpoint}\"",
                initialHtml);

            Assert.Matches(
                @"data-registration-count\s*>\s*0\s*</span>",
                initialHtml);

            using var registration = await player.PostAsync(
                endpoint,
                null);

            Assert.Equal(
                HttpStatusCode.Created,
                registration.StatusCode);

            var registeredHtml = await FindTournamentPageAsync(
                player,
                tournamentId);

            // Le formulaire de désinscription doit exister.
            Assert.Matches(
                $@"data-method=""DELETE""\s+data-endpoint=""{escapedEndpoint}""",
                registeredHtml);

            using var unregister = await player.DeleteAsync(endpoint);

            Assert.Equal(
                HttpStatusCode.NoContent,
                unregister.StatusCode);

            var unregisteredHtml = await FindTournamentPageAsync(
                player,
                tournamentId);

            // Le formulaire d'inscription doit toujours exister.
            Assert.Matches(
                $@"data-method=""POST""\s+data-endpoint=""{escapedEndpoint}""",
                unregisteredHtml);
        }
        finally
        {
            await TestApi.DeleteTournamentAsync(
                admin,
                tournamentId);
        }
    }

    /// <summary>Scénario de test : AdminPageExposesOfficialTournamentAndLiteDbNoteActions.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : InitializeAsync, LoginAsync, CreateTournamentAsync, PostAsJsonAsync, Equal, ParseAsync, ReadAsStreamAsync, GetGuid, GetProperty, FindTournamentPageAsync, AssertFormAction, Contains, GetAsync, ReadAsStringAsync.</remarks>
    [Fact]
    public async Task AdminPageExposesOfficialTournamentAndLiteDbNoteActions()
    {
        await using var fixture = new TestDatabaseFixture();
        await fixture.InitializeAsync();

        using var admin = await TestApi.LoginAsync(
            fixture,
            fixture.Admin);

        var tournamentId = await TestApi.CreateTournamentAsync(
            admin,
            16);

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

            Assert.Equal(
                HttpStatusCode.Created,
                noteResponse.StatusCode);

            using var noteJson = await JsonDocument.ParseAsync(
                await noteResponse.Content.ReadAsStreamAsync());

            noteId = noteJson.RootElement
                .GetProperty("id")
                .GetGuid();

            // Rechercher le tournoi dans les pages officielles.
            var tournamentHtml = await FindTournamentPageAsync(
                admin,
                tournamentId);

            AssertFormAction(
                tournamentHtml,
                "POST",
                "/api/tournaments");

            // Le tournoi officiel doit rester accessible
            // malgré la pagination.
            Assert.Contains(
                $"data-tournament-id=\"{tournamentId}\"",
                tournamentHtml);

            Assert.Contains(
                "data-tournament-panel=\"official\"",
                tournamentHtml);

            // L'administration conserve les comptes et les notes LiteDB.
            using var adminPage = await admin.GetAsync(
                "/Administration");

            Assert.Equal(
                HttpStatusCode.OK,
                adminPage.StatusCode);

            var adminHtml = await adminPage.Content.ReadAsStringAsync();

            Assert.Contains(
                "data-admin-users",
                adminHtml);

            Assert.Contains(
                "Admin page integration test",
                adminHtml);

            Assert.Contains(
                $"/api/project-notes/{noteId}",
                adminHtml);
        }
        finally
        {
            try
            {
                if (noteId.HasValue)
                {
                    using var deleteNote = await admin.DeleteAsync(
                        $"/api/project-notes/{noteId}");

                    Assert.Equal(
                        HttpStatusCode.NoContent,
                        deleteNote.StatusCode);
                }
            }
            finally
            {
                await TestApi.DeleteTournamentAsync(
                    admin,
                    tournamentId);
            }
        }
    }

    /// <summary>Recherche : FindTournamentPageAsync (TournamentPagesTests).</summary>
    /// <param name="client">Paramètre client de type HttpClient.</param>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <returns>Résultat de type Task&lt;string&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetAsync, Equal, ReadAsStringAsync, Contains, GetOfficialTotalPages.</remarks>
    private static async Task<string> FindTournamentPageAsync(
        HttpClient client,
        int tournamentId)
    {
        var tournamentMarker =
            $"data-tournament-id=\"{tournamentId}\"";

        var currentPage = 1;
        var totalPages = 1;

        do
        {
            var url =
                $"/Tournois?officialPage={currentPage}" +
                $"&pageSize={TournamentPageSize}";

            using var response = await client.GetAsync(url);

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var html = await response.Content.ReadAsStringAsync();

            if (html.Contains(
                    tournamentMarker,
                    StringComparison.Ordinal))
            {
                return html;
            }

            totalPages = GetOfficialTotalPages(html);
            currentPage++;
        }
        while (currentPage <= totalPages);

        throw new InvalidOperationException(
            $"Le tournoi {tournamentId} est introuvable " +
            $"dans les {totalPages} pages officielles.");
    }

    /// <summary>Consultation : GetOfficialTotalPages (TournamentPagesTests).</summary>
    /// <param name="html">Paramètre html de type string.</param>
    /// <returns>Résultat de type int.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Match, FromSeconds, True, TryParse.</remarks>
    private static int GetOfficialTotalPages(string html)
    {
        var navigation = Regex.Match(
            html,
            @"<nav\b[^>]*aria-label=""Pagination des tournois officiels""[^>]*>[\s\S]*?</nav>",
            RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(2));

        Assert.True(
            navigation.Success,
            "La navigation des tournois officiels est introuvable.");

        var pagination = Regex.Match(
            navigation.Value,
            @"Page\s+\d+\s*/\s*(\d+)",
            RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(2));

        Assert.True(
            pagination.Success,
            "Le nombre de pages officielles est introuvable.");

        Assert.True(
            int.TryParse(
                pagination.Groups[1].Value,
                out var totalPages) &&
            totalPages >= 1,
            "Le nombre de pages officielles est invalide.");

        return totalPages;
    }

    /// <summary>Opération : AssertFormAction (TournamentPagesTests).</summary>
    /// <param name="html">Paramètre html de type string.</param>
    /// <param name="method">Paramètre method de type string.</param>
    /// <param name="endpoint">Paramètre endpoint de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Escape, Matches.</remarks>
    private static void AssertFormAction(
        string html,
        string method,
        string endpoint)
    {
        // Vérifier les deux attributs sur une même balise <form>,
        // sans dépendre de leur ordre ou des retours à la ligne.
        var pattern =
            @"<form\b" +
            @"(?=[^>]*\bdata-method\s*=\s*""" +
            Regex.Escape(method) + @""")" +
            @"(?=[^>]*\bdata-endpoint\s*=\s*""" +
            Regex.Escape(endpoint) + @""")" +
            @"[^>]*>";

        Assert.Matches(pattern, html);
    }
}