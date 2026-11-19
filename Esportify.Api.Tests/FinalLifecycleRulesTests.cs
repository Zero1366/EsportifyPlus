using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.Extensions.Options;

namespace Esportify.Api.Tests;

public class FinalLifecycleRulesTests
{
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