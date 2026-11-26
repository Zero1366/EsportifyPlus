
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Esportify.Api.Controllers;
using Esportify.Api.Data;
using Esportify.Api.Dtos;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : NegativeSecurityAndValidationTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public sealed class NegativeSecurityAndValidationTests
{
    /// <summary>Scénario de test : CannotDeleteTheLastAdmin.</summary>
    /// <param name="currentAdminCount">Paramètre currentAdminCount de type int.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : False, CanDeleteAdmin.</remarks>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void CannotDeleteTheLastAdmin(int currentAdminCount)
    {
        Assert.False(
            AdminAccountDeletionPolicy.CanDeleteAdmin(currentAdminCount));
    }

    /// <summary>Scénario de test : CanDeleteAnAdminOnlyWhenAnotherAdminRemains.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : True, CanDeleteAdmin.</remarks>
    [Fact]
    public void CanDeleteAnAdminOnlyWhenAnotherAdminRemains()
    {
        Assert.True(AdminAccountDeletionPolicy.CanDeleteAdmin(2));
    }

    /// <summary>Scénario de test : AdminControllersRequireTheAdminRole.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : AssertControllerRequiresRole, AssertActionRequiresRole, nameof.</remarks>
    [Fact]
    public void AdminControllersRequireTheAdminRole()
    {
        AssertControllerRequiresRole(typeof(AdminController), "Admin");
        AssertControllerRequiresRole(typeof(ProjectNotesController), "Admin");

        AssertActionRequiresRole(
            typeof(AuthController),
            nameof(AuthController.AdminTest),
            "Admin");

        AssertActionRequiresRole(
            typeof(AdminController),
            nameof(AdminController.DeleteUser),
            "Admin");
    }

    /// <summary>Scénario de test : MutatingActionsRequireRolesAndAntiforgery.</summary>
    /// <param name="controllerType">Paramètre controllerType de type Type.</param>
    /// <param name="actionName">Paramètre actionName de type string.</param>
    /// <param name="expectedRole">Paramètre expectedRole de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : nameof, GetAction, Null, GetCustomAttribute, True, HasRoleRequirement, NotNull.</remarks>
    [Theory]
    [InlineData(typeof(TournamentsController), nameof(TournamentsController.Create), "Player")]
    [InlineData(typeof(TournamentsController), nameof(TournamentsController.Update), "Player")]
    [InlineData(typeof(TournamentsController), nameof(TournamentsController.Delete), "Player")]
    [InlineData(typeof(TournamentsController), nameof(TournamentsController.DeleteArchived), "Admin")]
    [InlineData(typeof(TournamentsController), nameof(TournamentsController.Complete), "Player")]
    [InlineData(typeof(TournamentRegistrationsController), nameof(TournamentRegistrationsController.Register), "Player")]
    [InlineData(typeof(TournamentRegistrationsController), nameof(TournamentRegistrationsController.Unregister), "Player")]
    [InlineData(typeof(FriendlyMatchesController), nameof(FriendlyMatchesController.Create), "Player")]
    [InlineData(typeof(FriendlyMatchesController), nameof(FriendlyMatchesController.Update), "Player")]
    [InlineData(typeof(FriendlyMatchesController), nameof(FriendlyMatchesController.Delete), "Player")]
    [InlineData(typeof(FriendlyMatchesController), nameof(FriendlyMatchesController.Join), "Player")]
    [InlineData(typeof(FriendlyMatchesController), nameof(FriendlyMatchesController.Leave), "Player")]
    [InlineData(typeof(CommunityEventsController), nameof(CommunityEventsController.Create), "Player")]
    [InlineData(typeof(CommunityEventsController), nameof(CommunityEventsController.Update), "Player")]
    [InlineData(typeof(CommunityEventsController), nameof(CommunityEventsController.Delete), "Player")]
    [InlineData(typeof(CommunityEventsController), nameof(CommunityEventsController.DeleteArchived), "Admin")]
    [InlineData(typeof(CommunityEventsController), nameof(CommunityEventsController.Register), "Player")]
    [InlineData(typeof(CommunityEventsController), nameof(CommunityEventsController.Unregister), "Player")]
    [InlineData(typeof(ProjectNotesController), nameof(ProjectNotesController.Create), "Admin")]
    [InlineData(typeof(ProjectNotesController), nameof(ProjectNotesController.Delete), "Admin")]
    [InlineData(typeof(AdminController), nameof(AdminController.DeleteUser), "Admin")]
    public void MutatingActionsRequireRolesAndAntiforgery(
        Type controllerType,
        string actionName,
        string expectedRole)
    {
        var action = GetAction(controllerType, actionName);

        Assert.Null(
            action.GetCustomAttribute<AllowAnonymousAttribute>(
                inherit: true));

        Assert.True(
            HasRoleRequirement(
                controllerType,
                action,
                expectedRole));

        Assert.NotNull(
            action.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>(
                inherit: true));
    }

    /// <summary>Scénario de test : PublicAuthenticationMutationsStillRequireAntiforgery.</summary>
    /// <param name="controllerType">Paramètre controllerType de type Type.</param>
    /// <param name="actionName">Paramètre actionName de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : nameof, GetAction, NotNull, GetCustomAttribute.</remarks>
    [Theory]
    [InlineData(typeof(AuthRegistrationController), nameof(AuthRegistrationController.Register))]
    [InlineData(typeof(AuthRegistrationController), nameof(AuthRegistrationController.ResendConfirmation))]
    [InlineData(typeof(AuthController), nameof(AuthController.Login))]
    public void PublicAuthenticationMutationsStillRequireAntiforgery(
        Type controllerType,
        string actionName)
    {
        var action = GetAction(controllerType, actionName);

        Assert.NotNull(
            action.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>(
                inherit: true));
    }

    /// <summary>Scénario de test : LogoutRequiresAuthenticationAndAntiforgery.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : GetAction, nameof, NotNull, GetCustomAttribute.</remarks>
    [Fact]
    public void LogoutRequiresAuthenticationAndAntiforgery()
    {
        var action = GetAction(
            typeof(AuthController),
            nameof(AuthController.Logout));

        Assert.NotNull(
            action.GetCustomAttribute<AuthorizeAttribute>(
                inherit: true));

        Assert.NotNull(
            action.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>(
                inherit: true));
    }

    /// <summary>Scénario de test : CompletionRequestRejectsMissingNamesAndScores.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : Validate, Contains, nameof.</remarks>
    [Fact]
    public void CompletionRequestRejectsMissingNamesAndScores()
    {
        var request = new CompleteTournamentRequest
        {
            TeamOneName = "",
            TeamTwoName = "Alpha",
            TeamOneScore = null,
            TeamTwoScore = -1
        };

        var errors = Validate(request);

        Assert.Contains(
            errors,
            error => error.MemberNames.Contains(
                nameof(request.TeamOneName)));

        Assert.Contains(
            errors,
            error => error.MemberNames.Contains(
                nameof(request.TeamOneScore)));

        Assert.Contains(
            errors,
            error => error.MemberNames.Contains(
                nameof(request.TeamTwoScore)));
    }

    /// <summary>Scénario de test : CompletionRequestRejectsOutOfRangeStatistics.</summary>
    /// <param name="value">Paramètre value de type int.</param>
    /// <param name="memberName">Paramètre memberName de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : nameof, Validate, Contains.</remarks>
    [Theory]
    [InlineData(0, nameof(CompleteTournamentRequest.MatchDurationMinutes))]
    [InlineData(1441, nameof(CompleteTournamentRequest.MatchDurationMinutes))]
    [InlineData(1001, nameof(CompleteTournamentRequest.RoundsPlayed))]
    public void CompletionRequestRejectsOutOfRangeStatistics(
        int value,
        string memberName)
    {
        var request = new CompleteTournamentRequest
        {
            TeamOneName = "Alpha",
            TeamTwoName = "Omega",
            TeamOneScore = 1,
            TeamTwoScore = 0,
            MatchDurationMinutes =
                memberName == nameof(
                    CompleteTournamentRequest.MatchDurationMinutes)
                    ? value
                    : null,
            RoundsPlayed =
                memberName == nameof(
                    CompleteTournamentRequest.RoundsPlayed)
                    ? value
                    : null
        };

        var errors = Validate(request);

        Assert.Contains(
            errors,
            error => error.MemberNames.Contains(memberName));
    }

    /// <summary>Scénario de test : CompletionRequestAcceptsValidRequiredFieldsWithoutOptionalStatistics.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : Empty, Validate.</remarks>
    [Fact]
    public void CompletionRequestAcceptsValidRequiredFieldsWithoutOptionalStatistics()
    {
        var request = new CompleteTournamentRequest
        {
            TeamOneName = "Alpha",
            TeamTwoName = "Omega",
            TeamOneScore = 0,
            TeamTwoScore = 0
        };

        Assert.Empty(Validate(request));
    }

    /// <summary>Scénario de test : RegistrationEntitiesDeclareUniqueCompositeIndexes.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : UseInMemoryDatabase, ToString, NewGuid, AssertUniqueIndex, nameof.</remarks>
    [Fact]
    public void RegistrationEntitiesDeclareUniqueCompositeIndexes()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var db = new AppDbContext(options);

        AssertUniqueIndex<TournamentRegistration>(
            db,
            nameof(TournamentRegistration.PlayerId),
            nameof(TournamentRegistration.TournamentId));

        AssertUniqueIndex<FriendlyMatchRegistration>(
            db,
            nameof(FriendlyMatchRegistration.FriendlyMatchId),
            nameof(FriendlyMatchRegistration.PlayerId));

        AssertUniqueIndex<CommunityEventRegistration>(
            db,
            nameof(CommunityEventRegistration.CommunityEventId),
            nameof(CommunityEventRegistration.PlayerId));
    }

    /// <summary>Scénario de test : TournamentLifecycleRejectsDeletingCompletedTournament.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : AddDays, Equal, GetDeleteConflict.</remarks>
    [Fact]
    public void TournamentLifecycleRejectsDeletingCompletedTournament()
    {
        var now = DateTime.UtcNow;

        var tournament = new Tournament
        {
            StartDate = now.AddDays(-1),
            IsCompleted = true
        };

        Assert.Equal(
            "Un tournoi archivé ne peut pas être supprimé.",
            TournamentLifecyclePolicy.GetDeleteConflict(
                tournament,
                now));
    }

    /// <summary>Scénario de test : TournamentLifecycleRejectsCompletionBeforeStartAndDuplicateCompletion.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : AddMinutes, Contains, GetCompletionError.</remarks>
    [Fact]
    public void TournamentLifecycleRejectsCompletionBeforeStartAndDuplicateCompletion()
    {
        var now = DateTime.UtcNow;

        var futureTournament = new Tournament
        {
            StartDate = now.AddMinutes(1)
        };

        var completedTournament = new Tournament
        {
            StartDate = now.AddMinutes(-1),
            IsCompleted = true
        };

        Assert.Contains(
            "avant le début",
            TournamentLifecyclePolicy.GetCompletionError(
                futureTournament,
                now));

        Assert.Contains(
            "déjà été validé",
            TournamentLifecyclePolicy.GetCompletionError(
                completedTournament,
                now));
    }

    /// <summary>Validation : Validate (NegativeSecurityAndValidationTests).</summary>
    /// <param name="model">Paramètre model de type object.</param>
    /// <returns>Résultat de type IReadOnlyList&lt;ValidationResult&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : TryValidateObject.</remarks>
    private static IReadOnlyList<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();

        Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            results,
            validateAllProperties: true);

        return results;
    }

    /// <summary>Opération : AssertUniqueIndex (NegativeSecurityAndValidationTests).</summary>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <param name="propertyNames">Paramètre propertyNames de type string[].</param>
    /// <typeparam name="TEntity">Paramètre de type TEntity.</typeparam>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : FindEntityType, NotNull, Contains, GetIndexes, SequenceEqual, Select.</remarks>
    private static void AssertUniqueIndex<TEntity>(
        AppDbContext db,
        params string[] propertyNames)
        where TEntity : class
    {
        var entityType = db.Model.FindEntityType(typeof(TEntity));

        Assert.NotNull(entityType);

        Assert.Contains(
            entityType.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(property => property.Name)
                    .SequenceEqual(propertyNames));
    }

    /// <summary>Consultation : GetAction (NegativeSecurityAndValidationTests).</summary>
    /// <param name="controllerType">Paramètre controllerType de type Type.</param>
    /// <param name="actionName">Paramètre actionName de type string.</param>
    /// <returns>Résultat de type MethodInfo.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Single, GetMethods.</remarks>
    private static MethodInfo GetAction(
        Type controllerType,
        string actionName)
    {
        return controllerType
            .GetMethods(
                BindingFlags.Instance |
                BindingFlags.Public)
            .Single(method => method.Name == actionName);
    }

    /// <summary>Opération : AssertControllerRequiresRole (NegativeSecurityAndValidationTests).</summary>
    /// <param name="controllerType">Paramètre controllerType de type Type.</param>
    /// <param name="expectedRole">Paramètre expectedRole de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToArray, GetCustomAttributes, Contains, Select, Trim.</remarks>
    private static void AssertControllerRequiresRole(
        Type controllerType,
        string expectedRole)
    {
        var attributes = controllerType
            .GetCustomAttributes<AuthorizeAttribute>(
                inherit: true)
            .ToArray();

        Assert.Contains(
            attributes,
            attribute => attribute.Roles?
                .Split(',')
                .Select(role => role.Trim())
                .Contains(
                    expectedRole,
                    StringComparer.Ordinal) == true);
    }

    /// <summary>Opération : AssertActionRequiresRole (NegativeSecurityAndValidationTests).</summary>
    /// <param name="controllerType">Paramètre controllerType de type Type.</param>
    /// <param name="actionName">Paramètre actionName de type string.</param>
    /// <param name="expectedRole">Paramètre expectedRole de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetAction, True, HasRoleRequirement.</remarks>
    private static void AssertActionRequiresRole(
        Type controllerType,
        string actionName,
        string expectedRole)
    {
        var action = GetAction(
            controllerType,
            actionName);

        Assert.True(
            HasRoleRequirement(
                controllerType,
                action,
                expectedRole));
    }

    /// <summary>Contrôle : HasRoleRequirement (NegativeSecurityAndValidationTests).</summary>
    /// <param name="controllerType">Paramètre controllerType de type Type.</param>
    /// <param name="action">Paramètre action de type MethodInfo.</param>
    /// <param name="expectedRole">Paramètre expectedRole de type string.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Concat, GetCustomAttributes, Any, Contains, Select, Trim.</remarks>
    private static bool HasRoleRequirement(
        Type controllerType,
        MethodInfo action,
        string expectedRole)
    {
        var attributes = controllerType
            .GetCustomAttributes<AuthorizeAttribute>(
                inherit: true)
            .Concat(
                action.GetCustomAttributes<AuthorizeAttribute>(
                    inherit: true));

        return attributes.Any(
            attribute => attribute.Roles?
                .Split(',')
                .Select(role => role.Trim())
                .Contains(
                    expectedRole,
                    StringComparer.Ordinal) == true);
    }
}
