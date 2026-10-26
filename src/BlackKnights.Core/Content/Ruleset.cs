namespace BlackKnights.Core.Content;

/// <summary>Match-wide rules. Durations are in milliseconds and converted to ticks.</summary>
public sealed class Ruleset
{
    public int TickRate { get; init; } = 20;
    public int Target { get; init; } = 21;
    public int RoundDurationMs { get; init; } = 25_000;
    public int IntermissionMs { get; init; } = 3_000;
    public int InitialHandSize { get; init; } = 2;
    public int CardsPerRound { get; init; } = 1;
    public int MaxRounds { get; init; } = 50;
    public int GlobalCooldownMs { get; init; } = 1_000;
    public ActionCooldowns ActionCooldownsMs { get; init; } = new();
    public DecayRules Decay { get; init; } = new();

    /// <summary>Rounds up so a non-zero duration never becomes zero ticks.</summary>
    public int MsToTicks(int ms) => (int)(((long)ms * TickRate + 999) / 1000);
}

public sealed class ActionCooldowns
{
    public int Draw { get; init; } = 2_000;
    public int Discard { get; init; } = 1_500;
    public int Play { get; init; } = 1_500;
}

public sealed class DecayRules
{
    public int StartRound { get; init; } = 4;
    public int ValuePerRound { get; init; } = 1;

    public int BonusFor(int round) => round < StartRound ? 0 : (round - StartRound + 1) * ValuePerRound;
}
