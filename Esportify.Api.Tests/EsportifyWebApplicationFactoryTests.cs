namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : EsportifyWebApplicationFactoryTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public sealed class EsportifyWebApplicationFactoryTests
{
    /// <summary>Scénario de test : AcceptsOnlyExplicitTestDatabaseOnLocalPort5432.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : ValidateTestConnection.</remarks>
    [Fact]
    public void AcceptsOnlyExplicitTestDatabaseOnLocalPort5432()
    {
        EsportifyWebApplicationFactory.ValidateTestConnection(
            "Host=localhost;Port=5432;Database=esportify_test;Username=esportify_app;Password=test");
    }

    /// <summary>Scénario de test : RejectsWrongDatabaseOrUnverifiedServer.</summary>
    /// <param name="connectionString">Paramètre connectionString de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : Throws, ValidateTestConnection.</remarks>
    [Theory]
    [InlineData("Host=localhost;Port=5432;Database=esportify;Username=esportify_app;Password=test")]
    [InlineData("Host=localhost;Port=5432;Database=esportify_test;Username=esportify_owner;Password=test")]
    [InlineData("Host=db.example.test;Port=5432;Database=esportify_test;Username=esportify_app;Password=test")]
    [InlineData("Host=localhost;Port=5433;Database=esportify_test;Username=esportify_app;Password=test")]
    [InlineData("Host=localhost;Database=esportify_test;Username=esportify_app;Password=test")]
    [InlineData("Port=5432;Database=esportify_test;Username=esportify_app;Password=test")]
    public void RejectsWrongDatabaseOrUnverifiedServer(string connectionString)
    {
        Assert.Throws<InvalidOperationException>(() =>
            EsportifyWebApplicationFactory.ValidateTestConnection(
                connectionString));
    }
}