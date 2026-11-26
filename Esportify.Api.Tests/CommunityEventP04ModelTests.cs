using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>
/// P0.4 : vérifications du modèle EF Core uniquement.
/// Aucune connexion PostgreSQL, aucune écriture et aucune migration.
/// </summary>
public sealed class CommunityEventP04ModelTests
{
    /// <summary>Création : CreateContext (CommunityEventP04ModelTests).</summary>
    /// <returns>Résultat de type AppDbContext.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : UseInMemoryDatabase, NewGuid.</remarks>
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"p04-model-{Guid.NewGuid():N}")
            .Options;

        return new AppDbContext(options);
    }

    // Modèle de conception EF Core : conserve les contraintes SQL.
    // Aucune connexion PostgreSQL n'est ouverte.
    // L'hôte et la base sont volontairement fictifs.
    /// <summary>Création : CreateRelationalMetadataContext (CommunityEventP04ModelTests).</summary>
    /// <returns>Résultat de type AppDbContext.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : UseNpgsql.</remarks>
    private static AppDbContext CreateRelationalMetadataContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=invalid.invalid;Port=5432;Database=metadata_only;Username=unused;Password=unused")
            .Options;

        return new AppDbContext(options);
    }

    /// <summary>Scénario de test : ActivitySequenceIsUniquePerEvent.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateContext, FindEntityType, NotNull, Contains, GetIndexes, SequenceEqual, Select, nameof.</remarks>
    [Fact]
    public void ActivitySequenceIsUniquePerEvent()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(CommunityEventActivity));
        Assert.NotNull(entity);

        Assert.Contains(entity.GetIndexes(), index =>
            index.IsUnique &&
            index.Properties.Select(property => property.Name)
                .SequenceEqual(new[]
                {
                    nameof(CommunityEventActivity.CommunityEventId),
                    nameof(CommunityEventActivity.SequenceNumber)
                }));
    }

    /// <summary>Scénario de test : DeletingEventCascadesToActivities.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateContext, FindEntityType, NotNull, Contains, GetForeignKeys, Single, nameof.</remarks>
    [Fact]
    public void DeletingEventCascadesToActivities()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(CommunityEventActivity));
        Assert.NotNull(entity);

        Assert.Contains(entity.GetForeignKeys(), foreignKey =>
            foreignKey.PrincipalEntityType.ClrType == typeof(CommunityEvent) &&
            foreignKey.Properties.Single().Name ==
                nameof(CommunityEventActivity.CommunityEventId) &&
            foreignKey.DeleteBehavior == DeleteBehavior.Cascade);
    }

    /// <summary>Scénario de test : DeletingEventCascadesToRegistrations.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateContext, FindEntityType, NotNull, Contains, GetForeignKeys, Single, nameof.</remarks>
    [Fact]
    public void DeletingEventCascadesToRegistrations()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(CommunityEventRegistration));
        Assert.NotNull(entity);

        Assert.Contains(entity.GetForeignKeys(), foreignKey =>
            foreignKey.PrincipalEntityType.ClrType == typeof(CommunityEvent) &&
            foreignKey.Properties.Single().Name ==
                nameof(CommunityEventRegistration.CommunityEventId) &&
            foreignKey.DeleteBehavior == DeleteBehavior.Cascade);
    }

    /// <summary>Scénario de test : CompletionMustMatchCompletedAt.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateRelationalMetadataContext, FindEntityType, GetService, NotNull, SingleOrDefault, GetCheckConstraints, Contains.</remarks>
    [Fact]
    public void CompletionMustMatchCompletedAt()
    {
        using var db = CreateRelationalMetadataContext();
        var entity = db.GetService<IDesignTimeModel>()
            .Model.FindEntityType(typeof(CommunityEvent));
        Assert.NotNull(entity);

        var constraint = entity.GetCheckConstraints().SingleOrDefault(item =>
            item.Name == "CK_CommunityEvents_Completion");

        Assert.NotNull(constraint);
        Assert.Contains("IsCompleted", constraint.Sql);
        Assert.Contains("CompletedAt", constraint.Sql);
        Assert.Contains("IS NOT NULL", constraint.Sql);
        Assert.Contains("IS NULL", constraint.Sql);
    }

    /// <summary>Scénario de test : EventEndDateMustFollowStartDate.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateRelationalMetadataContext, FindEntityType, GetService, NotNull, SingleOrDefault, GetCheckConstraints, Contains.</remarks>
    [Fact]
    public void EventEndDateMustFollowStartDate()
    {
        using var db = CreateRelationalMetadataContext();
        var entity = db.GetService<IDesignTimeModel>()
            .Model.FindEntityType(typeof(CommunityEvent));
        Assert.NotNull(entity);

        var constraint = entity.GetCheckConstraints().SingleOrDefault(item =>
            item.Name == "CK_CommunityEvents_Dates");

        Assert.NotNull(constraint);
        Assert.Contains("EndDate", constraint.Sql);
        Assert.Contains("StartDate", constraint.Sql);
        Assert.Contains(">", constraint.Sql);
    }
}