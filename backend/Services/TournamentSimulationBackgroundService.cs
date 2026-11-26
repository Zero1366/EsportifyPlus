
using Esportify.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Services;

/// <summary>Exécute périodiquement les opérations de simulation des tournois.</summary>
/// <remarks>Types de base ou interfaces : BackgroundService.</remarks>
public sealed class TournamentSimulationBackgroundService : BackgroundService
{
    /// <summary>Champ CheckInterval de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan CheckInterval =
        TimeSpan.FromSeconds(30);

    /// <summary>Champ _scopeFactory de type IServiceScopeFactory.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly IServiceScopeFactory _scopeFactory;
    /// <summary>Champ _logger de type ILogger&lt;TournamentSimulationBackgroundService&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly ILogger<TournamentSimulationBackgroundService> _logger;

    /// <summary>Initialise une instance de TournamentSimulationBackgroundService avec les dépendances indiquées par la signature.</summary>
    /// <param name="scopeFactory">Paramètre scopeFactory de type IServiceScopeFactory.</param>
    /// <param name="logger">Paramètre logger de type ILogger&lt;TournamentSimulationBackgroundService&gt;.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public TournamentSimulationBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<TournamentSimulationBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>Opération : ExecuteAsync (TournamentSimulationBackgroundService).</summary>
    /// <param name="stoppingToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : LogInformation, ProcessTournamentsSafelyAsync, WaitForNextTickAsync.</remarks>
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

    /// <summary>Opération : ProcessTournamentsSafelyAsync (TournamentSimulationBackgroundService).</summary>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ProcessTournamentsAsync, LogError.</remarks>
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

    /// <summary>Opération : ProcessTournamentsAsync (TournamentSimulationBackgroundService).</summary>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, ToListAsync, Select, ThenBy, OrderBy, Where, AsNoTracking, ThrowIfCancellationRequested, LogWarning, ProcessTournamentAsync, LogError.</remarks>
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

    /// <summary>Opération : ProcessTournamentAsync (TournamentSimulationBackgroundService).</summary>
    /// <param name="simulation">Paramètre simulation de type TournamentSimulationService.</param>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <param name="startDate">Paramètre startDate de type DateTime.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, AddSimulatedPlayersAsync, LogInformation, CompleteTournamentAsync.</remarks>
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

    /// <summary>Type d’enregistrement PendingTournament.</summary>
    /// <param name="Id">Paramètre Id de type int.</param>
    /// <param name="StartDate">Paramètre StartDate de type DateTime.</param>
    /// <param name="IsQuickMode">Paramètre IsQuickMode de type bool.</param>
    /// <param name="QuickStartDate">Paramètre QuickStartDate de type DateTime?.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private sealed record PendingTournament(
        int Id,
        DateTime StartDate,
        bool IsQuickMode,
        DateTime? QuickStartDate);
}
