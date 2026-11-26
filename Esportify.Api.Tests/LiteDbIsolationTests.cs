
using Esportify.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : LiteDbIsolationTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public class LiteDbIsolationTests
{
    /// <summary>Scénario de test : LiteDb DoitUtiliserUnFichierTemporaire.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : VerifierBaseTest, GetFullPath, Combine, GetRequiredService, NotEqual, False, Exists, CreateScope, Create, True, Delete, NettoyerLiteDbTest.</remarks>
    [Fact]
    public async Task LiteDb_DoitUtiliserUnFichierTemporaire()
    {
        await using var factory =
            new EsportifyWebApplicationFactory();

        try
        {
            factory.VerifierBaseTest();

            var cheminPrincipal = Path.GetFullPath(
                Path.Combine(
                    factory.Services
                        .GetRequiredService<IHostEnvironment>()
                        .ContentRootPath,
                    "App_Data",
                    "nosql",
                    "project_notes.db"));

            var cheminTest = Path.GetFullPath(
                factory.TestLiteDbPath);

            Assert.NotEqual(
                cheminPrincipal,
                cheminTest);

            Assert.False(File.Exists(cheminTest));

            using (var scope = factory.Services.CreateScope())
            {
                var service = scope.ServiceProvider
                    .GetRequiredService<ProjectNotesService>();

                var note = service.Create(
                    "Test isolation LiteDB",
                    "Cette note ne doit jamais etre " +
                    "enregistree dans la base principale.");

                Assert.True(File.Exists(cheminTest));

                Assert.True(service.Delete(note.Id));
            }
        }
        finally
        {
            // Nettoyage de la base LiteDB temporaire.
            // La factory sera libérée par await using.
            factory.NettoyerLiteDbTest();
        }
    }
}
