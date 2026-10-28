using BlackKnights.Application.Interfaces;
using BlackKnights.Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using BlackKnights.Core;

namespace BlackKnights.Application.Game;

public static class MatchmakingPairing
{
    /// <summary>
    /// Pairs neighbours in rating order when their difference fits the larger of their two windows.
    /// A player's window grows with waiting time, so long waits widen the search.
    /// </summary>
    public static IReadOnlyList<(QueueEntry A, QueueEntry B)> FindPairs(
        IReadOnlyList<QueueEntry> entries, DateTime nowUtc, MatchmakingSettings settings)
    {
        double Window(QueueEntry e) => Math.Min(
            settings.MaxRatingWindow,
            settings.BaseRatingWindow + settings.WindowGrowthPerSecond * Math.Max(0, (nowUtc - e.EnqueuedAtUtc).TotalSeconds));

        var sorted = entries.OrderBy(e => e.Rating).ThenBy(e => e.EnqueuedAtUtc).ToArray();
        var pairs = new List<(QueueEntry, QueueEntry)>();
        for (var i = 0; i + 1 < sorted.Length; i++)
        {
            var (a, b) = (sorted[i], sorted[i + 1]);
            if (b.Rating - a.Rating <= Math.Max(Window(a), Window(b)))
            {
                pairs.Add((a, b));
                i++;
            }
        }
        return pairs;
    }
}

/// <summary>Pairs queued players and starts their matches. Run periodically by the matchmaking worker.</summary>
public sealed class Matchmaker(
    IMatchmakingQueue queue,
    IServiceScopeFactory scopeFactory,
    TimeProvider time,
    IOptions<GameSettings> settings,
    ILogger<Matchmaker> logger)
{
    static readonly MatchMode[] QueuedModes = [MatchMode.Ranked, MatchMode.Casual];

    public async Task TickAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        foreach (var mode in QueuedModes)
        {
            var entries = await queue.GetAllAsync(mode, cancellationToken);
            foreach (var (a, b) in MatchmakingPairing.FindPairs(entries, now, settings.Value.Matchmaking))
            {
                if (!await queue.TryClaimPairAsync(a, b, cancellationToken)) continue;
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var factory = scope.ServiceProvider.GetRequiredService<MatchFactory>();
                    await factory.StartAsync(mode, (a.UserId, a.KnightId), (b.UserId, b.KnightId), cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Starting a {Mode} match for {A} and {B} failed", mode, a.UserId, b.UserId);
                }
            }
        }
    }
}
