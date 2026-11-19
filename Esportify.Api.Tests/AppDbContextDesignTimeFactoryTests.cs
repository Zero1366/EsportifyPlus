using Esportify.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Tests;

public sealed class AppDbContextDesignTimeFactoryTests
{
    [Fact]
    public void DefaultsToTestDatabaseAndRequiresExplicitLocalDestination()
    {
        using var environment = new DesignTimeEnvironment(
            "Host=localhost;Port=5432;Database=esportify_test;Username=esportify_owner;Password=test",
            target: null,
            host: "localhost",
            port: "5432",
            mainConfirmation: null);

        using var context = new AppDbContextDesignTimeFactory()
            .CreateDbContext([]);

        Assert.Equal(
            "esportify_test",
            context.Database.GetDbConnection().Database);
    }

    [Fact]
    public void RejectsMainDatabaseWithoutSeparateConfirmation()
    {
        using var environment = new DesignTimeEnvironment(
            "Host=localhost;Port=5432;Database=esportify;Username=esportify_owner;Password=test",
            target: null,
            host: "localhost",
            port: "5432",
            mainConfirmation: null);

        Assert.Throws<InvalidOperationException>(() =>
            new AppDbContextDesignTimeFactory().CreateDbContext([]));
    }

    [Fact]
    public void AllowsMainDatabaseOnlyWithExplicitTargetAndConfirmation()
    {
        using var environment = new DesignTimeEnvironment(
            "Host=localhost;Port=5432;Database=esportify;Username=esportify_owner;Password=test",
            target: "esportify",
            host: "localhost",
            port: "5432",
            mainConfirmation: "I_HAVE_VALIDATED_BACKUP");

        using var context = new AppDbContextDesignTimeFactory()
            .CreateDbContext([]);

        Assert.Equal(
            "esportify",
            context.Database.GetDbConnection().Database);
    }

    [Fact]
    public void RejectsMissingPortAndRemoteTestHost()
    {
        using (var missingPort = new DesignTimeEnvironment(
                   "Host=localhost;Database=esportify_test;Username=esportify_owner;Password=test",
                   target: null,
                   host: "localhost",
                   port: "5432",
                   mainConfirmation: null))
        {
            Assert.Throws<InvalidOperationException>(() =>
                new AppDbContextDesignTimeFactory().CreateDbContext([]));
        }

        using var remoteTestHost = new DesignTimeEnvironment(
            "Host=db.example.test;Port=5432;Database=esportify_test;Username=esportify_owner;Password=test",
            target: null,
            host: "db.example.test",
            port: "5432",
            mainConfirmation: null);

        Assert.Throws<InvalidOperationException>(() =>
            new AppDbContextDesignTimeFactory().CreateDbContext([]));
    }

    [Fact]
    public void RejectsApplicationRoleForMigrations()
    {
        using var environment = new DesignTimeEnvironment(
            "Host=localhost;Port=5432;Database=esportify_test;Username=esportify_app;Password=test",
            target: null,
            host: "localhost",
            port: "5432",
            mainConfirmation: null);

        Assert.Throws<InvalidOperationException>(() =>
            new AppDbContextDesignTimeFactory().CreateDbContext([]));
    }

    private sealed class DesignTimeEnvironment : IDisposable
    {
        private readonly Dictionary<string, string?> _originalValues = new();

        public DesignTimeEnvironment(
            string connection,
            string? target,
            string? host,
            string? port,
            string? mainConfirmation)
        {
            Set("ESPORTIFY_DESIGNTIME_CONNECTION", connection);
            Set("ESPORTIFY_DESIGNTIME_TARGET", target);
            Set("ESPORTIFY_DESIGNTIME_HOST", host);
            Set("ESPORTIFY_DESIGNTIME_PORT", port);
            Set("ESPORTIFY_MAIN_MIGRATION_CONFIRM", mainConfirmation);
        }

        public void Dispose()
        {
            foreach (var (name, value) in _originalValues)
            {
                Environment.SetEnvironmentVariable(name, value);
            }
        }

        private void Set(string name, string? value)
        {
            _originalValues[name] =
                Environment.GetEnvironmentVariable(name);
            Environment.SetEnvironmentVariable(name, value);
        }
    }
}