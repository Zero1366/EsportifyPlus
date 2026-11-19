
using Esportify.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Services;

public sealed class TournamentSimulationBackgroundService : BackgroundService
{
    private static readonly TimeSpan CheckInterval =
        TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TournamentSimulationBackgroundService> _logger;

    public TournamentSimulationBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<TournamentSimulationBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Surveillance des tournois simulés démarrée.");

        try
        {
            await ProcessTournamentsSafelyAsync(stoppingToken);

            using var timer = new PeriodicTimer(CheckInterval);

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await ProcessTournamentsSafelyAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Arrêt normal du service.
        }
        finally
        {
            _logger.LogInformation(
                "Surveillance des tournois simulés arrêtée.");
        }
    }

    private async Task ProcessTournamentsSafelyAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await ProcessTournamentsAsync(cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Erreur pendant la surveillance des tournois simulés.");
        }
    }

    private async Task ProcessTournamentsAsync(
        CancellationToken cancellationToken)
    {
        List<PendingTournament> tournaments;

        await using (var scope = _scopeFactory.CreateAsyncScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            tournaments = await db.Tournaments
                .AsNoTracking()
                .Where(tournament =>
                    tournament.IsOfficial &&
                    tournament.IsSimulated &&
                    !tournament.IsCompleted)
                .OrderBy(tournament => tournament.StartDate)
                .ThenBy(tournament => tournament.Id)
                .Select(tournament => new PendingTournament(
                    tournament.Id,
                    tournament.StartDate,
                    tournament.IsQuickMode,
                    tournament.QuickStartDate))
                .ToListAsync(cancellationToken);
        }

        foreach (var tournament in tournaments)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Une simulation rapide doit posséder
            // une période de lancement cohérente.
            if (tournament.IsQuickMode)
            {
                if (!tournament.QuickStartDate.HasValue ||
                    tournament.QuickStartDate.Value >=
                        tournament.StartDate)
                {
                    _logger.LogWarning(
                        "Tournoi rapide {TournamentId} : " +
                        "dates de simulation invalides.",
                        tournament.Id);

                    continue;
                }

                // Ne rien lancer pendant la préparation.
                if (DateTime.UtcNow <
                    tournament.QuickStartDate.Value)
                {
                    continue;
                }
            }

            try
            {
                await using var scope =
                    _scopeFactory.CreateAsyncScope();

                var simulation = scope.ServiceProvider
                    .GetRequiredService<TournamentSimulationService>();

                await ProcessTournamentAsync(
                    simulation,
                    tournament.Id,
                    tournament.StartDate,
                    cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Échec du traitement du tournoi {TournamentId}.",
                    tournament.Id);
            }
        }
    }

    private async Task ProcessTournamentAsync(
        TournamentSimulationService simulation,
        int tournamentId,
        DateTime startDate,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (startDate > DateTime.UtcNow)
        {
            var addedPlayers =
                await simulation.AddSimulatedPlayersAsync(
                    tournamentId,
                    cancellationToken);

            if (addedPlayers > 0)
            {
                _logger.LogInformation(
                    "Tournoi {TournamentId} : " +
                    "{Count} participants simulés ajoutés.",
                    tournamentId,
                    addedPlayers);
            }

            return;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var completed =
            await simulation.CompleteTournamentAsync(
                tournamentId,
                cancellationToken);

        if (completed)
        {
            _logger.LogInformation(
                "Tournoi simulé {TournamentId} terminé et archivé.",
                tournamentId);
        }
    }

    private sealed record PendingTournament(
        int Id,
        DateTime StartDate,
        bool IsQuickMode,
        DateTime? QuickStartDate);
}
