using Esportify.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : AppDbContextDesignTimeFactoryTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public sealed class AppDbContextDesignTimeFactoryTests
{
    /// <summary>Scénario de test : DefaultsToTestDatabaseAndRequiresExplicitLocalDestination.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateDbContext, Equal, GetDbConnection.</remarks>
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

    /// <summary>Scénario de test : RejectsMainDatabaseWithoutSeparateConfirmation.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : Throws, CreateDbContext.</remarks>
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

    /// <summary>Scénario de test : AllowsMainDatabaseOnlyWithExplicitTargetAndConfirmation.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateDbContext, Equal, GetDbConnection.</remarks>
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

    /// <summary>Scénario de test : RejectsMissingPortAndRemoteTestHost.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : Throws, CreateDbContext.</remarks>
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

    /// <summary>Scénario de test : RejectsApplicationRoleForMigrations.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : Throws, CreateDbContext.</remarks>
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

    /// <summary>Classe de tests ou de support des tests : DesignTimeEnvironment.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IDisposable.</remarks>
    private sealed class DesignTimeEnvironment : IDisposable
    {
        /// <summary>Champ _originalValues de type Dictionary&lt;string, string?&gt;.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
        private readonly Dictionary<string, string?> _originalValues = new();

        /// <summary>Initialise une instance de DesignTimeEnvironment avec les dépendances indiquées par la signature.</summary>
        /// <param name="connection">Paramètre connection de type string.</param>
        /// <param name="target">Paramètre target de type string?.</param>
        /// <param name="host">Paramètre host de type string?.</param>
        /// <param name="port">Paramètre port de type string?.</param>
        /// <param name="mainConfirmation">Paramètre mainConfirmation de type string?.</param>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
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

        /// <summary>Opération : Dispose (AppDbContextDesignTimeFactoryTests.DesignTimeEnvironment).</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : SetEnvironmentVariable.</remarks>
        public void Dispose()
        {
            foreach (var (name, value) in _originalValues)
            {
                Environment.SetEnvironmentVariable(name, value);
            }
        }

        /// <summary>Opération : Set (AppDbContextDesignTimeFactoryTests.DesignTimeEnvironment).</summary>
        /// <param name="name">Paramètre name de type string.</param>
        /// <param name="value">Paramètre value de type string?.</param>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetEnvironmentVariable, SetEnvironmentVariable.</remarks>
        private void Set(string name, string? value)
        {
            _originalValues[name] =
                Environment.GetEnvironmentVariable(name);
            Environment.SetEnvironmentVariable(name, value);
        }
    }
}