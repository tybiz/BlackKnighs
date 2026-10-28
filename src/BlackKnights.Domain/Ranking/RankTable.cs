using BlackKnights.Core;

namespace BlackKnights.Domain.Ranking;

/// <summary>Maps the display rating to a rank tier by minimum rating per tier.</summary>
public sealed class RankTable
{
    public static readonly IReadOnlyDictionary<RankTier, int> DefaultThresholds = new Dictionary<RankTier, int>
    {
        [RankTier.Copper] = 0,
        [RankTier.Bronze] = 1000,
        [RankTier.Silver] = 1200,
        [RankTier.Iron] = 1400,
        [RankTier.Steel] = 1600,
        [RankTier.Black] = 1800,
    };

    readonly (RankTier Tier, int MinRating)[] _tiers;

    public RankTable(IReadOnlyDictionary<RankTier, int>? thresholds = null)
    {
        var merged = DefaultThresholds.ToDictionary(t => t.Key, t => t.Value);
        if (thresholds is not null)
            foreach (var (tier, min) in thresholds)
                merged[tier] = min;

        _tiers = merged.OrderBy(t => t.Key).Select(t => (t.Key, t.Value)).ToArray();
        for (var i = 1; i < _tiers.Length; i++)
            if (_tiers[i].MinRating <= _tiers[i - 1].MinRating)
                throw new ArgumentException($"Rank {_tiers[i].Tier} must need a higher rating than {_tiers[i - 1].Tier}.");
    }

    public RankTier TierFor(int displayRating)
    {
        var tier = _tiers[0].Tier;
        foreach (var (candidate, min) in _tiers)
            if (displayRating >= min) tier = candidate;
        return tier;
    }
}
