using BlackKnights.Application.Features.Game.Commands;
using BlackKnights.Application.Game;
using BlackKnights.Application.Interfaces;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BlackKnights.Infrastructure.Game;

// Advances all live matches once per tick. Sessions catch up from the wall clock,
// so timer jitter only delays updates, it never changes the simulation.
public sealed class MatchLoopWorker(MatchRunner runner, IGameContent content, TimeProvider time, ILogger<MatchLoopWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1.0 / content.Rules.TickRate), time);
        await RunPeriodicallyAsync(timer, () => runner.TickAsync(stoppingToken), logger, stoppingToken);
    }

    internal static async Task RunPeriodicallyAsync(PeriodicTimer timer, Func<Task> work, ILogger logger, CancellationToken stoppingToken)
    {
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await work();
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Periodic game work failed");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}

// Pairs queued players.
public sealed class MatchmakingWorker(Matchmaker matchmaker, IOptions<GameSettings> settings, TimeProvider time,
    ILogger<MatchmakingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(settings.Value.Matchmaking.IntervalMs), time);
        await MatchLoopWorker.RunPeriodicallyAsync(timer, () => matchmaker.TickAsync(stoppingToken), logger, stoppingToken);
    }
}

// Deletes replays past their retention, at startup and then hourly.
public sealed class ReplayCleanupWorker(IServiceScopeFactory scopeFactory, TimeProvider time, ILogger<ReplayCleanupWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await CleanUpAsync(stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), time);
        await MatchLoopWorker.RunPeriodicallyAsync(timer, () => CleanUpAsync(stoppingToken), logger, stoppingToken);
    }

    private async Task CleanUpAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var deleted = await scope.ServiceProvider.GetRequiredService<IMediator>()
                .Send(new DeleteExpiredReplaysCommand(), stoppingToken);
            if (deleted > 0)
                logger.LogInformation("Deleted {Count} expired replays", deleted);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Replay cleanup failed");
        }
    }
}
