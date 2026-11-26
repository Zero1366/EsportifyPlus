using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : ProjectNotesTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public class ProjectNotesTests
{
    /// <summary>Scénario de test : Admin Can Create Read And Delete Note.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : InitializeAsync, LoginAsync, ToString, NewGuid, PostAsJsonAsync, Equal, ParseAsync, ReadAsStreamAsync, GetGuid, GetProperty, GetAsync, Contains, EnumerateArray, DeleteAsync.</remarks>
    [Fact]
    public async Task Admin_Can_Create_Read_And_Delete_Note()
    {
        await using var fixture = new TestDatabaseFixture();
        await fixture.InitializeAsync();

        using var admin = await TestApi.LoginAsync(
            fixture,
            fixture.Admin);

        var title = "Note " + Guid.NewGuid().ToString("N")[..8];

        using var create = await admin.PostAsJsonAsync(
            "/api/project-notes",
            new
            {
                title,
                content = "Verification du stockage documentaire LiteDB."
            });

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        using var json = await JsonDocument.ParseAsync(
            await create.Content.ReadAsStreamAsync());

        var noteId = json.RootElement
            .GetProperty("id")
            .GetGuid();

        try
        {
            using var read = await admin.GetAsync("/api/project-notes");
            Assert.Equal(HttpStatusCode.OK, read.StatusCode);

            using var notes = await JsonDocument.ParseAsync(
                await read.Content.ReadAsStreamAsync());

            Assert.Contains(
                notes.RootElement.EnumerateArray(),
                note => note.GetProperty("id").GetGuid() == noteId);
        }
        finally
        {
            using var delete = await admin.DeleteAsync(
                $"/api/project-notes/{noteId}");

            Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        }

        using var finalRead = await admin.GetAsync("/api/project-notes");
        Assert.Equal(HttpStatusCode.OK, finalRead.StatusCode);

        using var finalJson = await JsonDocument.ParseAsync(
            await finalRead.Content.ReadAsStreamAsync());

        Assert.DoesNotContain(
            finalJson.RootElement.EnumerateArray(),
            note => note.GetProperty("id").GetGuid() == noteId);
    }
}