using Esportify.Api.Dtos;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : CommunityEventValidationTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public class CommunityEventValidationTests
{
    /// <summary>Scénario de test : PlayerCannotPromoteCommunityEventToOfficial.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : ValidRequest, ValidateRequest, NotNull, Contains.</remarks>
    [Fact]
    public void PlayerCannotPromoteCommunityEventToOfficial()
    {
        var request = ValidRequest();
        request.IsOfficial = true;

        var error = CommunityEventService.ValidateRequest(request, isAdmin: false);

        Assert.NotNull(error);
        Assert.Contains("administrateurs", error, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Scénario de test : CommunityEventCannotContainSimulationOrDonationValues.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : ValidRequest, ValidateRequest, NotNull, Contains.</remarks>
    [Fact]
    public void CommunityEventCannotContainSimulationOrDonationValues()
    {
        var request = ValidRequest();
        request.SimulatedPlayersCount = 1;

        var error = CommunityEventService.ValidateRequest(request, isAdmin: false);

        Assert.NotNull(error);
        Assert.Contains("événements communautaires", error, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Scénario de test : OfficialSimulationAcceptsValidFictionalDonationProgress.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : ValidRequest, ValidateRequest, Null.</remarks>
    [Fact]
    public void OfficialSimulationAcceptsValidFictionalDonationProgress()
    {
        var request = ValidRequest();
        request.IsOfficial = true;
        request.IsSimulated = true;
        request.Category = "Charity";
        request.CharityCause = "Community relief fund";
        request.DonationGoal = 1000;
        request.SimulatedDonations = 250;

        var error = CommunityEventService.ValidateRequest(request, isAdmin: true);

        Assert.Null(error);
    }

    /// <summary>Scénario de test : SimulationRejectsInconsistentDatesAndDonationTotals.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : ValidRequest, NotNull, ValidateRequest.</remarks>
    [Fact]
    public void SimulationRejectsInconsistentDatesAndDonationTotals()
    {
        var invalidDonations = ValidRequest();
        invalidDonations.IsOfficial = true;
        invalidDonations.IsSimulated = true;
        invalidDonations.Category = "Charity";
        invalidDonations.CharityCause = "Community relief fund";
        invalidDonations.DonationGoal = 100;
        invalidDonations.SimulatedDonations = 101;

        // Une seule propriété invalide à la fois : chaque règle est réellement testée.
        Assert.NotNull(CommunityEventService.ValidateRequest(invalidDonations, isAdmin: true));

        var invalidDates = ValidRequest();
        invalidDates.IsOfficial = true;
        invalidDates.IsSimulated = true;
        invalidDates.Category = "Charity";
        invalidDates.CharityCause = "Community relief fund";
        invalidDates.DonationGoal = 100;
        invalidDates.SimulatedDonations = 50;
        invalidDates.EndDate = invalidDates.StartDate;

        Assert.NotNull(CommunityEventService.ValidateRequest(invalidDates, isAdmin: true));
    }

    /// <summary>Scénario de test : CharitySimulationRequiresPositiveGoalAndCause.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : ValidRequest, ValidateRequest, NotNull, Contains.</remarks>
    [Fact]
    public void CharitySimulationRequiresPositiveGoalAndCause()
    {
        var request = ValidRequest();
        request.IsOfficial = true;
        request.IsSimulated = true;
        request.Category = "Charity";
        request.CharityCause = "Community relief fund";

        var error = CommunityEventService.ValidateRequest(request, isAdmin: true);

        Assert.NotNull(error);
        Assert.Contains("objectif", error, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Scénario de test : ClassicEventCannotHaveDonationGoal.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : ValidRequest, ValidateRequest, NotNull, Contains.</remarks>
    [Fact]
    public void ClassicEventCannotHaveDonationGoal()
    {
        var request = ValidRequest();
        request.DonationGoal = 100;

        var error = CommunityEventService.ValidateRequest(request, isAdmin: true);

        Assert.NotNull(error);
        Assert.Contains("caritatif", error, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Scénario de test : CharityGoalCannotBeSavedWithoutSimulation.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : ValidRequest, ValidateRequest, NotNull, Contains.</remarks>
    [Fact]
    public void CharityGoalCannotBeSavedWithoutSimulation()
    {
        var request = ValidRequest();
        request.IsOfficial = true;
        request.IsSimulated = false;
        request.Category = "Charity";
        request.CharityCause = "Community relief fund";
        request.DonationGoal = 100;

        var error = CommunityEventService.ValidateRequest(request, isAdmin: true);

        Assert.NotNull(error);
        Assert.Contains("simulation active", error, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Scénario de test : EventDatesMustBeUtcAndStartInTheFuture.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : ValidRequest, SpecifyKind, AddDays, ValidateRequest, NotNull, Contains.</remarks>
    [Fact]
    public void EventDatesMustBeUtcAndStartInTheFuture()
    {
        var request = ValidRequest();
        request.StartDate = DateTime.SpecifyKind(
            DateTime.UtcNow.AddDays(1),
            DateTimeKind.Unspecified);

        var error = CommunityEventService.ValidateRequest(request, isAdmin: false);

        Assert.NotNull(error);
        Assert.Contains("UTC", error, StringComparison.Ordinal);
    }

    /// <summary>Scénario de test : EventValidationRejectsPastStartAndEndBeforeStart.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : ValidRequest, AddMinutes, AddTicks, GetValueOrDefault, Contains, ValidateRequest.</remarks>
    [Fact]
    public void EventValidationRejectsPastStartAndEndBeforeStart()
    {
        var pastStart = ValidRequest();
        pastStart.StartDate = DateTime.UtcNow.AddMinutes(-1);

        var endBeforeStart = ValidRequest();
        endBeforeStart.EndDate = endBeforeStart.StartDate.GetValueOrDefault().AddTicks(-1);

        Assert.Contains(
            "futur",
            CommunityEventService.ValidateRequest(pastStart, isAdmin: false),
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "postérieure",
            CommunityEventService.ValidateRequest(endBeforeStart, isAdmin: false),
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Scénario de test : EventValidationRejectsUnknownCategoryAndNegativeSimulationCount.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : ValidRequest, Contains, ValidateRequest.</remarks>
    [Fact]
    public void EventValidationRejectsUnknownCategoryAndNegativeSimulationCount()
    {
        var unknownCategory = ValidRequest();
        unknownCategory.Category = "unknown";

        var negativeCount = ValidRequest();
        negativeCount.IsOfficial = true;
        negativeCount.IsSimulated = true;
        negativeCount.SimulatedPlayersCount = -1;

        Assert.Contains(
            "catégorie",
            CommunityEventService.ValidateRequest(unknownCategory, isAdmin: false),
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "négatifs",
            CommunityEventService.ValidateRequest(negativeCount, isAdmin: true),
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Scénario de test : CommunityCreationInitializesWithoutSimulationValues.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateContext, CreateAsync, ValidRequest, False, Equal.</remarks>
    [Fact]
    public async Task CommunityCreationInitializesWithoutSimulationValues()
    {
        // Test unitaire du service avec EF Core InMemory ; ce n'est pas un test PostgreSQL.
        await using var db = CreateContext();
        var service = new CommunityEventService(db);

        var created = await service.CreateAsync(
            "player-test", ValidRequest(), isAdmin: false);

        Assert.False(created.IsOfficial);
        Assert.False(created.IsSimulated);
        Assert.Equal(0, created.DonationGoal);
        Assert.Equal(0, created.SimulatedDonations);
        Assert.Equal(0, created.SimulatedPlayersCount);
        Assert.Equal(0, created.SimulatedGamesCount);
    }

    /// <summary>Scénario de test : AdminCreationInitializesOfficialCharitySimulation.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateContext, ValidRequest, CreateAsync, True, Equal.</remarks>
    [Fact]
    public async Task AdminCreationInitializesOfficialCharitySimulation()
    {
        // La persistance réelle PostgreSQL relève des tests HTTP/intégration séparés.
        await using var db = CreateContext();
        var service = new CommunityEventService(db);

        var request = ValidRequest();
        request.IsOfficial = true;
        request.IsSimulated = true;
        request.Category = "Charity";
        request.CharityCause = "Community relief fund";
        request.DonationGoal = 1000;

        var created = await service.CreateAsync(
            "admin-test", request, isAdmin: true);

        Assert.True(created.IsOfficial);
        Assert.True(created.IsSimulated);
        Assert.Equal(CommunityEventCategory.Charity, created.Category);
        Assert.Equal(1000, created.DonationGoal);
        Assert.Equal(0, created.SimulatedDonations);
    }

    /// <summary>Opération : ValidRequest (CommunityEventValidationTests).</summary>
    /// <returns>Résultat de type CreateCommunityEventRequest.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : AddDays.</remarks>
    private static CreateCommunityEventRequest ValidRequest()
    {
        return new CreateCommunityEventRequest
        {
            Name = "Community event",
            Description = "A valid community event description.",
            StartDate = DateTime.UtcNow.AddDays(1),
            EndDate = DateTime.UtcNow.AddDays(2)
        };
    }

    /// <summary>Création : CreateContext (CommunityEventValidationTests).</summary>
    /// <returns>Résultat de type AppDbContext.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : UseInMemoryDatabase, ToString, NewGuid.</remarks>
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }
}