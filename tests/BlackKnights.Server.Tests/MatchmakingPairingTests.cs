using BlackKnights.Application.Game;
using BlackKnights.Application.Interfaces;
using BlackKnights.Domain.Entities;
using BlackKnights.Core;

namespace BlackKnights.Server.Tests;

public class MatchmakingPairingTests
{
    static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    static readonly MatchmakingSettings Settings = new() { BaseRatingWindow = 100, WindowGrowthPerSecond = 10, MaxRatingWindow = 800 };

    static QueueEntry Entry(double rating, int waitedSeconds = 0) =>
        new(Guid.NewGuid(), MatchMode.Ranked, "spyglass", rating, Now.AddSeconds(-waitedSeconds));

    [Fact]
    public void Close_ratings_are_paired()
    {
        var pairs = MatchmakingPairing.FindPairs([Entry(1500), Entry(1550)], Now, Settings);

        Assert.Single(pairs);
    }

    [Fact]
    public void Far_ratings_wait_until_the_window_grows()
    {
        var a = Entry(1500);
        var b = Entry(1800);

        Assert.Empty(MatchmakingPairing.FindPairs([a, b], Now, Settings));
        Assert.Single(MatchmakingPairing.FindPairs([a, b], Now.AddSeconds(20), Settings)); // 100 + 20·10 = 300
    }

    [Fact]
    public void Window_is_capped()
    {
        Assert.Empty(MatchmakingPairing.FindPairs([Entry(1000, 3600), Entry(1900, 3600)], Now, Settings));
    }

    [Fact]
    public void Neighbours_in_rating_order_are_paired_and_the_odd_one_waits()
    {
        var low = Entry(1000);
        var lowish = Entry(1020);
        var high = Entry(1600);
        var highish = Entry(1650);
        var alone = Entry(2500);

        var pairs = MatchmakingPairing.FindPairs([high, alone, low, highish, lowish], Now, Settings);

        Assert.Equal(2, pairs.Count);
        Assert.Contains(pairs, p => p.A == low && p.B == lowish);
        Assert.Contains(pairs, p => p.A == high && p.B == highish);
    }
}
