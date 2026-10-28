using BlackKnights.Domain.Ranking;
using BlackKnights.Core;

namespace BlackKnights.Application.Game;

/// <summary>Server-side match settings (<c>Game</c> config section). Game rules live in <c>content/</c>.</summary>
public sealed class GameSettings
{
    public const string SectionName = "Game";

    /// <summary>Directory with <c>rules/default.json</c> and <c>knights/*.json</c>, relative to the app directory.</summary>
    public string ContentPath { get; set; } = "content";

    /// <summary>Time between "match found" and tick 0, for clients to load the match.</summary>
    public int StartDelaySeconds { get; set; } = 3;

    /// <summary>Total time per match a player may be disconnected before forfeiting.</summary>
    public int ReconnectBudgetSeconds { get; set; } = 30;

    public int ReplayRetentionDays { get; set; } = 7;
    public int LobbyLifetimeMinutes { get; set; } = 10;

    public MatchmakingSettings Matchmaking { get; set; } = new();
}

public sealed class MatchmakingSettings
{
    /// <summary>Largest rating difference accepted right after joining the queue.</summary>
    public int BaseRatingWindow { get; set; } = 100;

    /// <summary>How much the accepted difference grows per second of waiting.</summary>
    public int WindowGrowthPerSecond { get; set; } = 10;

    public int MaxRatingWindow { get; set; } = 800;
    public int IntervalMs { get; set; } = 1000;
}

/// <summary>Glicko-2 and rank tier settings (<c>Ranking</c> config section).</summary>
public sealed class RankingSettings
{
    public const string SectionName = "Ranking";

    public double Tau { get; set; } = Glicko2.DefaultTau;

    /// <summary>Minimum display rating per tier; missing tiers use <see cref="RankTable.DefaultThresholds"/>.</summary>
    public Dictionary<RankTier, int> Tiers { get; set; } = [];
}
