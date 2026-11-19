using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql;

namespace Esportify.Api.Data;

public sealed class AppDbContextDesignTimeFactory
    : IDesignTimeDbContextFactory<AppDbContext>
{
    private const string TestDatabaseName = "esportify_test";
    private const string MainDatabaseName = "esportify";
    private const string MigrationUserName = "esportify_owner";
    private const string MainMigrationConfirmation = "I_HAVE_VALIDATED_BACKUP";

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

    private static string NormalizeHost(string host)
    {
        return host.Trim().Trim('[', ']');
    }
}