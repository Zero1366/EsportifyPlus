using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql;

namespace Esportify.Api.Data;

/// <summary>Construit le contexte EF Core au moment des opérations de migration.</summary>
/// <remarks>Types de base ou interfaces : IDesignTimeDbContextFactory&lt;AppDbContext&gt;.</remarks>
public sealed class AppDbContextDesignTimeFactory
    : IDesignTimeDbContextFactory<AppDbContext>
{
    /// <summary>Constante TestDatabaseName de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string TestDatabaseName = "esportify_test";
    /// <summary>Constante MainDatabaseName de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string MainDatabaseName = "esportify";
    /// <summary>Constante MigrationUserName de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string MigrationUserName = "esportify_owner";
    /// <summary>Constante MainMigrationConfirmation de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string MainMigrationConfirmation = "I_HAVE_VALIDATED_BACKUP";

    /// <summary>Création : CreateDbContext (AppDbContextDesignTimeFactory).</summary>
    /// <param name="args">Paramètre args de type string[].</param>
    /// <returns>Résultat de type AppDbContext.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetRequiredEnvironmentVariable, GetTargetDatabase, ValidateMainDatabaseConfirmation, GetExpectedPort, ValidateConnection, UseNpgsql.</remarks>
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = GetRequiredEnvironmentVariable(
            "ESPORTIFY_DESIGNTIME_CONNECTION");

        var targetDatabase = GetTargetDatabase();
        ValidateMainDatabaseConfirmation(targetDatabase);

        var expectedHost = GetRequiredEnvironmentVariable(
            "ESPORTIFY_DESIGNTIME_HOST");

        var expectedPort = GetExpectedPort();

        var connection = ValidateConnection(
            connectionString,
            targetDatabase,
            expectedHost,
            expectedPort);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection.ConnectionString)
            .Options;

        return new AppDbContext(options);
    }

    /// <summary>Consultation : GetRequiredEnvironmentVariable (AppDbContextDesignTimeFactory).</summary>
    /// <param name="name">Paramètre name de type string.</param>
    /// <returns>Résultat de type string.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetEnvironmentVariable, IsNullOrWhiteSpace, Trim.</remarks>
    private static string GetRequiredEnvironmentVariable(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"La variable {name} doit être définie.");
        }

        return value.Trim();
    }

    /// <summary>Consultation : GetTargetDatabase (AppDbContextDesignTimeFactory).</summary>
    /// <returns>Résultat de type string.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetEnvironmentVariable, IsNullOrWhiteSpace, ToLowerInvariant, Trim.</remarks>
    private static string GetTargetDatabase()
    {
        var target = Environment.GetEnvironmentVariable(
            "ESPORTIFY_DESIGNTIME_TARGET");

        var database = string.IsNullOrWhiteSpace(target)
            ? TestDatabaseName
            : target.Trim().ToLowerInvariant();

        if (database != TestDatabaseName &&
            database != MainDatabaseName)
        {
            throw new InvalidOperationException(
                "ESPORTIFY_DESIGNTIME_TARGET doit être " +
                "esportify_test ou esportify.");
        }

        return database;
    }

    /// <summary>Validation : ValidateMainDatabaseConfirmation (AppDbContextDesignTimeFactory).</summary>
    /// <param name="targetDatabase">Paramètre targetDatabase de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetEnvironmentVariable, Equals.</remarks>
    private static void ValidateMainDatabaseConfirmation(string targetDatabase)
    {
        if (targetDatabase != MainDatabaseName)
        {
            return;
        }

        var confirmation = Environment.GetEnvironmentVariable(
            "ESPORTIFY_MAIN_MIGRATION_CONFIRM");

        if (!string.Equals(
                confirmation,
                MainMigrationConfirmation,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Les migrations sur esportify exigent " +
                "ESPORTIFY_MAIN_MIGRATION_CONFIRM=" +
                MainMigrationConfirmation);
        }
    }

    /// <summary>Consultation : GetExpectedPort (AppDbContextDesignTimeFactory).</summary>
    /// <returns>Résultat de type int.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetRequiredEnvironmentVariable, TryParse.</remarks>
    private static int GetExpectedPort()
    {
        var value = GetRequiredEnvironmentVariable(
            "ESPORTIFY_DESIGNTIME_PORT");

        if (!int.TryParse(value, out var port) ||
            port is < 1 or > 65535)
        {
            throw new InvalidOperationException(
                "ESPORTIFY_DESIGNTIME_PORT doit contenir " +
                "un port valide entre 1 et 65535.");
        }

        return port;
    }

    /// <summary>Validation : ValidateConnection (AppDbContextDesignTimeFactory).</summary>
    /// <param name="connectionString">Paramètre connectionString de type string.</param>
    /// <param name="targetDatabase">Paramètre targetDatabase de type string.</param>
    /// <param name="expectedHost">Paramètre expectedHost de type string.</param>
    /// <param name="expectedPort">Paramètre expectedPort de type int.</param>
    /// <returns>Résultat de type NpgsqlConnectionStringBuilder.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ValidateExplicitParameters, ValidateHostAndPort, ValidateDatabaseAndUser.</remarks>
    private static NpgsqlConnectionStringBuilder ValidateConnection(
        string connectionString,
        string targetDatabase,
        string expectedHost,
        int expectedPort)
    {
        var suppliedOptions = new DbConnectionStringBuilder();
        NpgsqlConnectionStringBuilder connection;

        try
        {
            suppliedOptions.ConnectionString = connectionString;
            connection = new NpgsqlConnectionStringBuilder(connectionString);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidOperationException(
                "La chaîne ESPORTIFY_DESIGNTIME_CONNECTION " +
                "n'est pas une connexion PostgreSQL valide.",
                exception);
        }

        ValidateExplicitParameters(suppliedOptions);
        ValidateHostAndPort(connection, targetDatabase, expectedHost, expectedPort);
        ValidateDatabaseAndUser(connection, targetDatabase);

        return connection;
    }

    /// <summary>Validation : ValidateExplicitParameters (AppDbContextDesignTimeFactory).</summary>
    /// <param name="suppliedOptions">Paramètre suppliedOptions de type DbConnectionStringBuilder.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ContainsKey.</remarks>
    private static void ValidateExplicitParameters(
        DbConnectionStringBuilder suppliedOptions)
    {
        if (!suppliedOptions.ContainsKey("Host") ||
            !suppliedOptions.ContainsKey("Port") ||
            !suppliedOptions.ContainsKey("Database") ||
            !suppliedOptions.ContainsKey("Username"))
        {
            throw new InvalidOperationException(
                "La connexion PostgreSQL doit préciser " +
                "Host, Port, Database et Username.");
        }
    }

    /// <summary>Validation : ValidateHostAndPort (AppDbContextDesignTimeFactory).</summary>
    /// <param name="connection">Paramètre connection de type NpgsqlConnectionStringBuilder.</param>
    /// <param name="targetDatabase">Paramètre targetDatabase de type string.</param>
    /// <param name="expectedHost">Paramètre expectedHost de type string.</param>
    /// <param name="expectedPort">Paramètre expectedPort de type int.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : NormalizeHost, IsNullOrWhiteSpace, Contains, Equals, IsLocalHost.</remarks>
    private static void ValidateHostAndPort(
        NpgsqlConnectionStringBuilder connection,
        string targetDatabase,
        string expectedHost,
        int expectedPort)
    {
        var configuredHost = NormalizeHost(connection.Host ?? string.Empty);
        var configuredExpectedHost = NormalizeHost(expectedHost);

        if (string.IsNullOrWhiteSpace(configuredHost) ||
            configuredHost.Contains(',') ||
            configuredExpectedHost.Contains(',') ||
            !string.Equals(
                configuredHost,
                configuredExpectedHost,
                StringComparison.OrdinalIgnoreCase) ||
            connection.Port != expectedPort)
        {
            throw new InvalidOperationException(
                "L'hôte et le port PostgreSQL doivent " +
                "correspondre aux variables " +
                "ESPORTIFY_DESIGNTIME_HOST et " +
                "ESPORTIFY_DESIGNTIME_PORT.");
        }

        if (targetDatabase == TestDatabaseName &&
            !IsLocalHost(configuredHost))
        {
            throw new InvalidOperationException(
                "La base esportify_test doit utiliser " +
                "un serveur PostgreSQL local.");
        }
    }

    /// <summary>Validation : ValidateDatabaseAndUser (AppDbContextDesignTimeFactory).</summary>
    /// <param name="connection">Paramètre connection de type NpgsqlConnectionStringBuilder.</param>
    /// <param name="targetDatabase">Paramètre targetDatabase de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Equals.</remarks>
    private static void ValidateDatabaseAndUser(
        NpgsqlConnectionStringBuilder connection,
        string targetDatabase)
    {
        if (!string.Equals(
                connection.Database,
                targetDatabase,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "La base PostgreSQL ne correspond pas " +
                "à ESPORTIFY_DESIGNTIME_TARGET.");
        }

        if (!string.Equals(
                connection.Username,
                MigrationUserName,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Les opérations EF Core doivent utiliser " +
                "le rôle PostgreSQL esportify_owner.");
        }
    }

    /// <summary>Contrôle : IsLocalHost (AppDbContextDesignTimeFactory).</summary>
    /// <param name="host">Paramètre host de type string.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Equals.</remarks>
    private static bool IsLocalHost(string host)
    {
        return string.Equals(
                   host,
                   "localhost",
                   StringComparison.OrdinalIgnoreCase) ||
               string.Equals(
                   host,
                   "127.0.0.1",
                   StringComparison.Ordinal) ||
               string.Equals(
                   host,
                   "::1",
                   StringComparison.Ordinal);
    }

    /// <summary>Opération : NormalizeHost (AppDbContextDesignTimeFactory).</summary>
    /// <param name="host">Paramètre host de type string.</param>
    /// <returns>Résultat de type string.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Trim.</remarks>
    private static string NormalizeHost(string host)
    {
        return host.Trim().Trim('[', ']');
    }
}