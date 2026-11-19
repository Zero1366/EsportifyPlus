using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Data;
using System.Security.Cryptography;

namespace Esportify.Api.Services;

public sealed class CommunityEventSimulationService
{
    private const int SimulationIntervalSeconds = 30;
    private const string FictionalContribution = "fictional_contribution";
    private const string GamesPlayed = "games_played";
    private const string Completed = "completed";

    private static readonly string[] FictionalDonorNames =
    [
        "Nova",
        "Pixel",
        "Orion",
        "Luna",
        "Nexus",
        "Atlas",
        "Shadow",
        "Astra",
        "Blaze",
        "Echo",
        "Nebula",
        "Vortex"
    ];

    private static readonly string[] FictionalPlayerNames =
    [
        "PlayerNova",
        "PlayerPixel",
        "PlayerOrion",
        "PlayerLuna",
        "PlayerNexus",
        "PlayerAtlas",
        "PlayerShadow",
        "PlayerAstra",
        "PlayerBlaze",
        "PlayerEcho",
        "PlayerNebula",
        "PlayerVortex"
    ];

    private readonly AppDbContext _db;
    private readonly IServiceScopeFactory? _scopeFactory;
    private readonly ILogger<CommunityEventSimulationService>? _logger;

    public CommunityEventSimulationService(
        AppDbContext db,
        IServiceScopeFactory? scopeFactory = null,
        ILogger<CommunityEventSimulationService>? logger = null)
    {
        _db = db;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task<int> ProcessDueEventsAsync(
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var eventIds = await _db.CommunityEvents
            .AsNoTracking()
            .Where(item =>
                !item.IsCompleted &&
                item.StartDate <= now &&
                (
                    (item.IsOfficial && item.IsSimulated) ||
                    item.EndDate <= now
                ))
            .OrderBy(item => item.StartDate)
            .ThenBy(item => item.Id)
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);

        var processed = 0;

        foreach (var eventId in eventIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Les appels directs (notamment certains tests) conservent
            // le fonctionnement du contexte fourni au constructeur.
            if (_scopeFactory is null)
            {
                if (await ProcessEventAsync(eventId, cancellationToken))
                {
                    processed++;
                }

                continue;
            }

            try
            {
                // Un échec EF Core ne doit pas contaminer le contexte
                // utilisé pour traiter les autres événements.
                await using var scope = _scopeFactory.CreateAsyncScope();
                var simulation = scope.ServiceProvider
                    .GetRequiredService<CommunityEventSimulationService>();

                if (await simulation.ProcessEventAsync(eventId, cancellationToken))
                {
                    processed++;
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger?.LogError(
                    exception,
                    "Échec de simulation de l'événement {CommunityEventId}.",
                    eventId);
            }
        }

        return processed;
    }

    private async Task<bool> ProcessEventAsync(
        int eventId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database
            .BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        // Empêcher deux instances de traiter simultanément
        // le même événement.
        var eventItem = await _db.CommunityEvents
            .FromSqlInterpolated(
                $"SELECT * FROM \"CommunityEvents\" WHERE \"Id\" = {eventId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

        if (eventItem is null || eventItem.IsCompleted)
        {
            return false;
        }

        var now = DateTime.UtcNow;

        if (now < eventItem.StartDate)
        {
            return false;
        }

        if (now >= eventItem.EndDate)
        {
            await CompleteDueEventAsync(
                eventItem,
                now,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return true;
        }

        // Les activités fictives concernent uniquement
        // les événements officiels avec simulation active.
        if (!eventItem.IsOfficial || !eventItem.IsSimulated)
        {
            return false;
        }

        var intervalProcessed = await SimulateIntervalAsync(
            eventItem,
            now,
            cancellationToken);

        if (!intervalProcessed)
        {
            return false;
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    private async Task CompleteDueEventAsync(
        CommunityEvent eventItem,
        DateTime now,
        CancellationToken cancellationToken)
    {
        // Préserver au moins une session fictive
        // si l'événement a commencé et s'est terminé
        // entre deux traitements du service.
        if (eventItem.IsOfficial && eventItem.IsSimulated)
        {
            await EnsureInitialSimulationAsync(
                eventItem,
                cancellationToken);
        }

        await CompleteEventAsync(
            eventItem,
            now,
            cancellationToken);
    }

    private async Task EnsureInitialSimulationAsync(
        CommunityEvent eventItem,
        CancellationToken cancellationToken)
    {
        var hasGames = await _db.CommunityEventActivities
            .AnyAsync(
                activity =>
                    activity.CommunityEventId == eventItem.Id &&
                    activity.ActivityType == GamesPlayed,
                cancellationToken);

        if (hasGames)
        {
            return;
        }

        var simulated = await SimulateIntervalAsync(
            eventItem,
            eventItem.StartDate,
            cancellationToken);

        if (simulated)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task CompleteEventAsync(
        CommunityEvent eventItem,
        DateTime now,
        CancellationToken cancellationToken)
    {
        string summary;

        if (eventItem.IsOfficial && eventItem.IsSimulated)
        {
            var donorsCount = await _db.CommunityEventActivities
                .CountAsync(
                    activity =>
                        activity.CommunityEventId == eventItem.Id &&
                        activity.ActivityType == FictionalContribution,
                    cancellationToken);

            summary =
                $"Bilan fictif : {eventItem.SimulatedPlayersCount} participants, " +
                $"{eventItem.SimulatedGamesCount} parties, " +
                $"{donorsCount} contributions fictives, " +
                $"collecte simulée {eventItem.SimulatedDonations:0.00} € " +
                $"sur un objectif de {eventItem.DonationGoal:0.00} €.";
        }
        else
        {
            var registeredPlayers = await _db.CommunityEventRegistrations
                .CountAsync(
                    registration =>
                        registration.CommunityEventId == eventItem.Id,
                    cancellationToken);

            summary =
                $"Événement clôturé : {registeredPlayers} " +
                "participation(s) enregistrée(s).";
        }

        AddActivity(
            eventItem.Id,
            long.MaxValue,
            Completed,
            summary,
            0,
            now);

        eventItem.IsCompleted = true;
        eventItem.CompletedAt = now;

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<bool> SimulateIntervalAsync(
        CommunityEvent eventItem,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var intervalNumber = (long)Math.Floor(
            (now - eventItem.StartDate).TotalSeconds /
            SimulationIntervalSeconds);

        var sequenceBase = checked(intervalNumber * 3);

        // Une même période ne doit pas être simulée deux fois.
        var activityAlreadyRecorded =
            await _db.CommunityEventActivities.AnyAsync(
                activity =>
                    activity.CommunityEventId == eventItem.Id &&
                    activity.SequenceNumber == sequenceBase,
                cancellationToken);

        if (activityAlreadyRecorded)
        {
            return false;
        }

        var playersAdded = RandomNumberGenerator.GetInt32(1, 4);
        var gamesAdded = RandomNumberGenerator.GetInt32(1, 3);

        // Générer autant de résultats que de parties
        // comptabilisées pendant cet intervalle.
        var matchResults = GenerateMatchResults(gamesAdded);

        eventItem.SimulatedPlayersCount += playersAdded;
        eventItem.SimulatedGamesCount += gamesAdded;

        AddActivity(
            eventItem.Id,
            sequenceBase,
            "participants_connected",
            $"{playersAdded} participant(s) fictif(s) connecté(s).",
            0,
            now);

        AddActivity(
            eventItem.Id,
            checked(sequenceBase + 1),
            GamesPlayed,
            $"{gamesAdded} partie(s) fictive(s) jouée(s). {matchResults}",
            0,
            now);

        SimulateDonations(
            eventItem,
            sequenceBase,
            now);

        return true;
    }

    // Résultats fictifs de rencontres.
    // Les données sont enregistrées dans la description
    // des activités existantes, sans nouvelle table SQL.
    private static string GenerateMatchResults(int gamesCount)
    {
        var results = new List<string>(gamesCount);

        for (var i = 0; i < gamesCount; i++)
        {
            var firstIndex = RandomNumberGenerator.GetInt32(
                FictionalPlayerNames.Length);

            // Tirage parmi les autres joueurs :
            // les deux adversaires sont toujours distincts.
            var secondIndex = RandomNumberGenerator.GetInt32(
                FictionalPlayerNames.Length - 1);

            if (secondIndex >= firstIndex)
            {
                secondIndex++;
            }

            var firstPlayer = FictionalPlayerNames[firstIndex];
            var secondPlayer = FictionalPlayerNames[secondIndex];

            var firstScore = RandomNumberGenerator.GetInt32(0, 5);
            var secondScore = RandomNumberGenerator.GetInt32(0, 5);

            // Une rencontre simulée doit avoir un vainqueur.
            while (firstScore == secondScore)
            {
                secondScore = RandomNumberGenerator.GetInt32(0, 5);
            }

            var winner = firstScore > secondScore
                ? firstPlayer
                : secondPlayer;

            results.Add(
                $"Match {i + 1} : " +
                $"{firstPlayer} {firstScore}-{secondScore} {secondPlayer} " +
                $"(vainqueur : {winner}).");
        }

        return string.Join(" ", results);
    }

    private void SimulateDonations(
        CommunityEvent eventItem,
        long sequenceBase,
        DateTime now)
    {
        if (eventItem.Category != CommunityEventCategory.Charity ||
            string.IsNullOrWhiteSpace(eventItem.CharityCause) ||
            eventItem.DonationGoal <= eventItem.SimulatedDonations)
        {
            return;
        }

        var remaining =
            eventItem.DonationGoal - eventItem.SimulatedDonations;

        var requestedDonors =
            RandomNumberGenerator.GetInt32(1, 4);

        decimal totalContribution = 0;

        for (var i = 0; i < requestedDonors; i++)
        {
            var available = remaining - totalContribution;

            if (available <= 0)
            {
                break;
            }

            var randomAmount =
                RandomNumberGenerator.GetInt32(1, 51);

            var donation = Math.Min(
                available,
                randomAmount);

            var donorName = GenerateDonorName(
                sequenceBase,
                i);

            var donorSequence = i == 0
                ? checked(sequenceBase + 2)
                : checked(-(sequenceBase + i + 1));

            AddActivity(
                eventItem.Id,
                donorSequence,
                FictionalContribution,
                $"{donorName} a contribué fictivement à hauteur de {donation:0.00} €.",
                donation,
                now);

            totalContribution += donation;
        }

        eventItem.SimulatedDonations += totalContribution;
    }

    private static string GenerateDonorName(
        long sequenceBase,
        int donorIndex)
    {
        var nameIndex = RandomNumberGenerator.GetInt32(
            FictionalDonorNames.Length);

        var name = FictionalDonorNames[nameIndex];
        var intervalNumber = sequenceBase / 3;

        return $"{name}-{intervalNumber:D4}-{donorIndex + 1}";
    }

    private void AddActivity(
        int eventId,
        long sequenceNumber,
        string activityType,
        string description,
        decimal amount,
        DateTime occurredAt)
    {
        _db.CommunityEventActivities.Add(
            new CommunityEventActivity
            {
                CommunityEventId = eventId,
                SequenceNumber = sequenceNumber,
                ActivityType = activityType,
                Description = description,
                Amount = amount,
                OccurredAt = occurredAt
            });
    }
}