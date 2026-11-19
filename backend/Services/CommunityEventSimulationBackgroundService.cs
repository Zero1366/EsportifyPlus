using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Esportify.Api.Services;

public sealed class CommunityEventSimulationBackgroundService
    : BackgroundService
{
    private static readonly TimeSpan CheckInterval =
        TimeSpan.FromSeconds(30);

    private static readonly Action<ILogger, Exception?>
        ServiceStopped = LoggerMessage.Define(
            LogLevel.Information,
            new EventId(1001, nameof(ServiceStopped)),
            "Service de simulation des événements arrêté normalement.");

    private static readonly Action<ILogger, int, Exception?>
        EventsProcessed = LoggerMessage.Define<int>(
            LogLevel.Information,
            new EventId(1003, nameof(EventsProcessed)),
            "Simulation des événements : {Count} événement(s) traité(s).");

    private static readonly Action<ILogger, Exception?>
        SimulationFailed = LoggerMessage.Define(
            LogLevel.Error,
            new EventId(1004, nameof(SimulationFailed)),
            "Une erreur est survenue pendant la simulation des événements.");

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CommunityEventSimulationBackgroundService> _logger;

    public CommunityEventSimulationBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<CommunityEventSimulationBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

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