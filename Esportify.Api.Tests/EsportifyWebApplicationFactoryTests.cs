namespace Esportify.Api.Tests;

public sealed class EsportifyWebApplicationFactoryTests
{
    [Fact]
    public void AcceptsOnlyExplicitTestDatabaseOnLocalPort5432()
    {
        EsportifyWebApplicationFactory.ValidateTestConnection(
            "Host=localhost;Port=5432;Database=esportify_test;Username=esportify_app;Password=test");
    }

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