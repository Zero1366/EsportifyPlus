using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Esportify.Api.Services;

/// <summary>Exécute le traitement périodique des événements simulés.</summary>
/// <remarks>Types de base ou interfaces : BackgroundService.</remarks>
public sealed class CommunityEventSimulationBackgroundService
    : BackgroundService
{
    /// <summary>Champ CheckInterval de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan CheckInterval =
        TimeSpan.FromSeconds(30);

    /// <summary>Champ ServiceStopped de type Action&lt;ILogger, Exception?&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly Action<ILogger, Exception?>
        ServiceStopped = LoggerMessage.Define(
            LogLevel.Information,
            new EventId(1001, nameof(ServiceStopped)),
            "Service de simulation des événements arrêté normalement.");

    /// <summary>Champ EventsProcessed de type Action&lt;ILogger, int, Exception?&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly Action<ILogger, int, Exception?>
        EventsProcessed = LoggerMessage.Define<int>(
            LogLevel.Information,
            new EventId(1003, nameof(EventsProcessed)),
            "Simulation des événements : {Count} événement(s) traité(s).");

    /// <summary>Champ SimulationFailed de type Action&lt;ILogger, Exception?&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly Action<ILogger, Exception?>
        SimulationFailed = LoggerMessage.Define(
            LogLevel.Error,
            new EventId(1004, nameof(SimulationFailed)),
            "Une erreur est survenue pendant la simulation des événements.");

    /// <summary>Champ _scopeFactory de type IServiceScopeFactory.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly IServiceScopeFactory _scopeFactory;
    /// <summary>Champ _logger de type ILogger&lt;CommunityEventSimulationBackgroundService&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly ILogger<CommunityEventSimulationBackgroundService> _logger;

    /// <summary>Initialise une instance de CommunityEventSimulationBackgroundService avec les dépendances indiquées par la signature.</summary>
    /// <param name="scopeFactory">Paramètre scopeFactory de type IServiceScopeFactory.</param>
    /// <param name="logger">Paramètre logger de type ILogger&lt;CommunityEventSimulationBackgroundService&gt;.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public CommunityEventSimulationBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<CommunityEventSimulationBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>Opération : ExecuteAsync (CommunityEventSimulationBackgroundService).</summary>
    /// <param name="stoppingToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ProcessSafelyAsync, WaitForNextTickAsync, ServiceStopped.</remarks>
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        try
        {
            await ProcessSafelyAsync(stoppingToken);

            using var timer = new PeriodicTimer(CheckInterval);

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await ProcessSafelyAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Arrêt demandé par l'hôte.
        }
        finally
        {
            ServiceStopped(_logger, null);
        }
    }

    /// <summary>Opération : ProcessSafelyAsync (CommunityEventSimulationBackgroundService).</summary>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : CreateAsyncScope, GetRequiredService, ProcessDueEventsAsync, EventsProcessed, SimulationFailed.</remarks>
    private async Task ProcessSafelyAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();

            var simulation = scope.ServiceProvider
                .GetRequiredService<CommunityEventSimulationService>();

            var processed = await simulation.ProcessDueEventsAsync(
                cancellationToken);

            if (processed > 0)
            {
                EventsProcessed(_logger, processed, null);
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            SimulationFailed(_logger, exception);
        }
    }
}