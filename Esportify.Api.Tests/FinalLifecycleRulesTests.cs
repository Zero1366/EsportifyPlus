using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.Extensions.Options;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : FinalLifecycleRulesTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public class FinalLifecycleRulesTests
{
    /// <summary>Scénario de test : PlayerCanManageOnlyTheirOwnCommunityTournament.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : True, CanManage, False.</remarks>
    [Fact]
    public void PlayerCanManageOnlyTheirOwnCommunityTournament()
    {
        var tournament = new Tournament
        {
            AdminId = "owner-id",
            IsOfficial = false
        };

        Assert.True(TournamentLifecyclePolicy.CanManage(
            tournament,
            "owner-id",
            isAdmin: false));
        Assert.False(TournamentLifecyclePolicy.CanManage(
            tournament,
            "other-id",
            isAdmin: false));
        Assert.True(TournamentLifecyclePolicy.CanManage(
            tournament,
            "other-id",
            isAdmin: true));
    }

    /// <summary>Scénario de test : PlayerCannotManageAnOfficialTournament.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : False, CanManage.</remarks>
    [Fact]
    public void PlayerCannotManageAnOfficialTournament()
    {
        var tournament = new Tournament
        {
            AdminId = "owner-id",
            IsOfficial = true
        };

        Assert.False(TournamentLifecyclePolicy.CanManage(
            tournament,
            "owner-id",
            isAdmin: false));
    }

    /// <summary>Scénario de test : StartedTournamentCannotBeDeleted.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : AddSeconds, GetDeleteConflict, NotNull, Contains.</remarks>
    [Fact]
    public void StartedTournamentCannotBeDeleted()
    {
        var now = DateTime.UtcNow;
        var tournament = new Tournament
        {
            StartDate = now.AddSeconds(-1)
        };

        // La suppression est verrouillée dans les cinq minutes avant le début
        // et reste interdite une fois le tournoi commencé.
        var conflict = TournamentLifecyclePolicy.GetDeleteConflict(tournament, now);
        Assert.NotNull(conflict);
        Assert.Contains("verrouillée", conflict);
    }

    /// <summary>Scénario de test : TournamentWithinFiveMinutesCannotBeDeleted.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : AddMinutes, NotNull, GetDeleteConflict.</remarks>
    [Fact]
    public void TournamentWithinFiveMinutesCannotBeDeleted()
    {
        var now = DateTime.UtcNow;
        var tournament = new Tournament
        {
            StartDate = now.AddMinutes(1)
        };

        Assert.NotNull(TournamentLifecyclePolicy.GetDeleteConflict(tournament, now));
    }

    /// <summary>Scénario de test : FutureTournamentCanBeDeleted.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : AddMinutes, Null, GetDeleteConflict.</remarks>
    [Fact]
    public void FutureTournamentCanBeDeleted()
    {
        var now = DateTime.UtcNow;
        var tournament = new Tournament
        {
            StartDate = now.AddMinutes(10)
        };

        Assert.Null(
            TournamentLifecyclePolicy.GetDeleteConflict(tournament, now));
    }

    /// <summary>Scénario de test : SimulatedTournamentCannotBeManuallyCompleted.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : AddMinutes, Equal, GetCompletionError.</remarks>
    [Fact]
    public void SimulatedTournamentCannotBeManuallyCompleted()
    {
        var tournament = new Tournament
        {
            StartDate = DateTime.UtcNow.AddMinutes(-1),
            IsSimulated = true
        };

        Assert.Equal(
            "Le résultat de ce tournoi est généré automatiquement par Esportify+.",
            TournamentLifecyclePolicy.GetCompletionError(
                tournament,
                DateTime.UtcNow));
    }

    /// <summary>Scénario de test : SmtpSenderDoesNotAttemptDeliveryWithoutConfiguration.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : Create, SendAsync, False.</remarks>
    [Fact]
    public async Task SmtpSenderDoesNotAttemptDeliveryWithoutConfiguration()
    {
        var sender = new SmtpEmailSender(
            Options.Create(new EmailSmtpOptions()));

        var sent = await sender.SendAsync(
            "jury@example.test",
            "Confirmation",
            "Test local sans transport SMTP.");

        Assert.False(sent);
    }
}