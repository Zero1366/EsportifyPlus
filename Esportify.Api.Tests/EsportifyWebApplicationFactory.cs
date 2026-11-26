using System.Data.Common;
using Esportify.Api.Data;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : EsportifyWebApplicationFactory.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : WebApplicationFactory&lt;AppDbContext&gt;.</remarks>
public class EsportifyWebApplicationFactory
    : WebApplicationFactory<AppDbContext>
{
    /// <summary>Constante TestDatabaseName de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string TestDatabaseName = "esportify_test";
    /// <summary>Constante TestDatabaseUserName de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string TestDatabaseUserName = "esportify_app";
    /// <summary>Constante TestDatabasePort de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 5432.</remarks>
    private const int TestDatabasePort = 5432;

    /// <summary>Propriété TestLiteDbDirectory de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get.</remarks>
    public string TestLiteDbDirectory { get; } =
        Path.Combine(
            Path.GetTempPath(),
            "Esportify.Api.Tests",
            Guid.NewGuid().ToString("N"));

    /// <summary>Propriété TestLiteDbPath de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : expression.</remarks>
    public string TestLiteDbPath =>
        Path.Combine(
            TestLiteDbDirectory,
            "project_notes.db");

    /// <summary>Opération : ConfigureWebHost (EsportifyWebApplicationFactory).</summary>
    /// <param name="builder">Paramètre builder de type IWebHostBuilder.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : UseEnvironment, ConfigureAppConfiguration, AddUserSecrets, Build, GetEnvironmentVariable, ValidateTestConnection, AddInMemoryCollection, ConfigureTestServices, IsNullOrWhiteSpace, RemoveAll, AddSingleton, GetRequiredService, AddDbContext, UseNpgsql.</remarks>
    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        string? testConnection = null;

        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddUserSecrets<EsportifyWebApplicationFactory>(
                optional: true);

            var settings = config.Build();

            testConnection =
                Environment.GetEnvironmentVariable(
                    "ESPORTIFY_TEST_CONNECTION")
                ?? settings["ConnectionStrings:IntegrationTest"];

            ValidateTestConnection(testConnection);

            config.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                        testConnection,

                    ["ConnectionStrings:MigrationConnection"] =
                        "Host=invalid;Database=blocked",

                    // Une base LiteDB indépendante pour chaque factory.
                    ["ProjectNotes:DatabasePath"] =
                        TestLiteDbPath,

                    // Les tests interceptent les liens de confirmation : pas de SMTP.
                    ["Email:PublicBaseUrl"] =
                        "https://localhost"
                });
        });

        builder.ConfigureTestServices(services =>
        {
            if (string.IsNullOrWhiteSpace(testConnection))
            {
                throw new InvalidOperationException(
                    "Connexion PostgreSQL de test absente.");
            }

            ValidateTestConnection(testConnection);

            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<
                IDbContextOptionsConfiguration<AppDbContext>>();

            services.RemoveAll<IEmailSender>();
            services.AddSingleton<TestEmailSender>();
            services.AddSingleton<IEmailSender>(provider =>
                provider.GetRequiredService<TestEmailSender>());

            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseNpgsql(testConnection);
            });

            services.AddControllers()
                .AddApplicationPart(
                    typeof(TestErrorController).Assembly);

            services.PostConfigure<SecurityStampValidatorOptions>(
                options =>
                {
                    options.ValidationInterval = TimeSpan.Zero;
                });
        });
    }

    /// <summary>Opération : VerifierBaseTest (EsportifyWebApplicationFactory).</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateScope, GetRequiredService, IsNpgsql, ValidateTestConnection, GetDbConnection, Equals, GetFullPath.</remarks>
    public void VerifierBaseTest()
    {
        using var scope = Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        if (!db.Database.IsNpgsql())
        {
            throw new InvalidOperationException(
                "Sécurité : PostgreSQL est obligatoire.");
        }

        ValidateTestConnection(
            db.Database.GetDbConnection().ConnectionString);

        var config = scope.ServiceProvider
            .GetRequiredService<IConfiguration>();

        var configuredLiteDbPath = config[
            "ProjectNotes:DatabasePath"];

        if (!string.Equals(
                Path.GetFullPath(configuredLiteDbPath ?? ""),
                Path.GetFullPath(TestLiteDbPath),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Sécurité : chemin LiteDB de test incorrect.");
        }
    }

    /// <summary>Opération : NettoyerLiteDbTest (EsportifyWebApplicationFactory).</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Exists, Delete.</remarks>
    public void NettoyerLiteDbTest()
    {
        if (Directory.Exists(TestLiteDbDirectory))
        {
            Directory.Delete(
                TestLiteDbDirectory,
                recursive: true);
        }
    }

    /// <summary>Validation : ValidateTestConnection (EsportifyWebApplicationFactory).</summary>
    /// <param name="connectionString">Paramètre connectionString de type string?.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : IsNullOrWhiteSpace, Equals, ContainsKey, Trim, Contains.</remarks>
    internal static void ValidateTestConnection(
        string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "La connexion PostgreSQL de test est absente.");
        }

        var suppliedOptions = new DbConnectionStringBuilder();
        NpgsqlConnectionStringBuilder connection;

        try
        {
            suppliedOptions.ConnectionString = connectionString;
            connection = new NpgsqlConnectionStringBuilder(
                connectionString);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException(
                "Chaîne de connexion de test invalide.",
                ex);
        }

        if (!string.Equals(
                connection.Database,
                TestDatabaseName,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Sécurité : seule la base esportify_test " +
                "est autorisée pour les tests.");
        }

        if (!suppliedOptions.ContainsKey("Host") ||
            !suppliedOptions.ContainsKey("Port") ||
            connection.Port != TestDatabasePort)
        {
            throw new InvalidOperationException(
                "Sécurité : les tests exigent un hôte explicite et le port PostgreSQL local 5432.");
        }

        if (!string.Equals(
                connection.Username,
                TestDatabaseUserName,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Sécurité : les tests doivent utiliser le rôle applicatif esportify_app.");
        }

        var host = (connection.Host ?? string.Empty)
            .Trim('[', ']');

        if (host.Contains(',', StringComparison.Ordinal) ||
            (host != "localhost" &&
             host != "127.0.0.1" &&
             host != "::1"))
        {
            throw new InvalidOperationException(
                "Sécurité : PostgreSQL de test " +
                "doit être exécuté localement.");
        }
    }
}