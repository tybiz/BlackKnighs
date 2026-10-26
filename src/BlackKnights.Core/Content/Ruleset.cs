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
    /// <summary>Lock after every accepted action (except pass), leaving time for its animation.</summary>
    public int ActionLockMs { get; init; } = 400;

    public ActionTimings Actions { get; init; } = new();
    public DecayRules Decay { get; init; } = new();

    /// <summary>Rounds up so a non-zero duration never becomes zero ticks.</summary>
    public int MsToTicks(int ms) => (int)(((long)ms * TickRate + 999) / 1000);
}

public sealed class ActionTimings
{
    public ActionTiming Draw { get; init; } = new() { CooldownMs = 2_000 };
    public ActionTiming Discard { get; init; } = new() { CooldownMs = 1_500 };
    public ActionTiming Play { get; init; } = new() { CooldownMs = 1_500 };
}

public sealed class ActionTiming
{
    /// <summary>Cooldown of this action only.</summary>
    public int CooldownMs { get; init; }

    /// <summary>Optional lock on all actions; most actions leave it at 0 and only get the action lock.</summary>
    public int GlobalCooldownMs { get; init; }
}

public sealed class DecayRules
{
    public int StartRound { get; init; } = 4;
    public int ValuePerRound { get; init; } = 1;

    public int BonusFor(int round) => round < StartRound ? 0 : (round - StartRound + 1) * ValuePerRound;
}
