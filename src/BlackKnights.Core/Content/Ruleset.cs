using BlackKnights.Core.Cards;

namespace BlackKnights.Core.Content;

/// <summary>Match-wide rules. Durations are in milliseconds and converted to ticks.</summary>
public sealed class Ruleset
{
    public int TickRate { get; init; } = 20;
    public int Target { get; init; } = 21;
    public int RoundDurationMs { get; init; } = 21_000;
    /// <summary>
    /// When the first player passes, the round's remaining time becomes this much, scaled by the share of
    /// the round still left (half the round left → half of it). 0 keeps the clock running unchanged.
    /// </summary>
    public int PassTimeLimitMs { get; init; } = 5_000;
    public int IntermissionMs { get; init; } = 3_000;
    public int InitialHandSize { get; init; } = 2;
    public int CardsPerRound { get; init; } = 1;
    public int MaxRounds { get; init; } = 50;
    /// <summary>Lock after every accepted action (except pass), leaving time for its animation.</summary>
    public int ActionLockMs { get; init; } = 400;

    public ActionTimings Actions { get; init; } = new();
    public DecayRules Decay { get; init; } = new();

    /// <summary>What every card of a suit on the table does at the end of the round (all cards at once).</summary>
    public Dictionary<Suit, SuitEffect> SuitEffects { get; init; } = new()
    {
        [Suit.Clubs] = new SuitEffect { BreakArmor = 2 },
        [Suit.Diamonds] = new SuitEffect { Armor = 1 },
        [Suit.Hearts] = new SuitEffect { Heal = 1 },
        [Suit.Spades] = new SuitEffect { Damage = 1 },
    };

    /// <summary>Rounds up so a non-zero duration never becomes zero ticks.</summary>
    public int MsToTicks(int ms) => (int)(((long)ms * TickRate + 999) / 1000);
}

public sealed class ActionTimings
{
    public ActionTiming Draw { get; init; } = new() { CooldownMs = 1_200 };
    public ActionTiming Discard { get; init; } = new() { CooldownMs = 5_000 };
    public ActionTiming Play { get; init; } = new() { CooldownMs = 1_000 };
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

/// <summary>Per-card effect of a suit, applied when the round resolves.</summary>
public sealed class SuitEffect
{
    /// <summary>Armor gained by the card's owner.</summary>
    public int Armor { get; init; }

    /// <summary>Armor removed from the opponent.</summary>
    public int BreakArmor { get; init; }

    /// <summary>HP healed for the owner, up to their max HP.</summary>
    public int Heal { get; init; }

    /// <summary>Damage dealt to the opponent (armor absorbs it first).</summary>
    public int Damage { get; init; }
}
