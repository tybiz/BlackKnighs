using BlackKnights.Core.Cards;
using BlackKnights.Core.Content;
using BlackKnights.Core.Effects;

namespace BlackKnights.Core;

internal sealed class PlayerState
{
    internal PlayerState(int index, KnightDefinition knight, IReadOnlyList<PassiveEffect> passives, IReadOnlyList<SkillState> skills)
    {
        Index = index;
        Knight = knight;
        Hp = knight.MaxHp;
        Passives = passives;
        Skills = skills;
    }

    public int Index { get; }
    public KnightDefinition Knight { get; }
    public int Hp { get; internal set; }

    /// <summary>Absorbs damage before HP; gained and broken by suit effects, kept between rounds.</summary>
    public int Armor { get; internal set; }

    /// <summary>The top of the deck is the last element.</summary>
    public List<Card> Deck { get; } = [];
    public List<Card> Hand { get; } = [];
    public List<Card> Table { get; } = [];
    public List<Card> DiscardPile { get; } = [];

    /// <summary>Real pass: the player can no longer act this round.</summary>
    public bool HasPassed { get; internal set; }

    /// <summary>What the opponent sees. Differs from <see cref="HasPassed"/> only when faked.</summary>
    public bool ShowsPassed { get; internal set; }

    public bool Forfeited { get; internal set; }

    public int GlobalReadyTick { get; internal set; }
    public int DrawReadyTick { get; internal set; }
    public int DiscardReadyTick { get; internal set; }
    public int PlayReadyTick { get; internal set; }

    public IReadOnlyList<SkillState> Skills { get; }

    /// <summary>Table cards of this player that the opponent can see. Cleared every round.</summary>
    public HashSet<CardId> RevealedToOpponent { get; } = [];

    internal IReadOnlyList<PassiveEffect> Passives { get; }

    public Card? FindInHand(CardId id) => Hand.Find(c => c.Id == id);
}

internal sealed class SkillState
{
    internal SkillState(SkillDefinition definition, SkillEffect effect)
    {
        Definition = definition;
        Effect = effect;
    }

    public SkillDefinition Definition { get; }
    internal SkillEffect Effect { get; }

    public int ReadyTick { get; internal set; }
    public bool UsedThisRound { get; internal set; }
    public bool UsedThisMatch { get; internal set; }

    public bool IsReady(int tick) => tick >= ReadyTick && !UsedThisRound && !UsedThisMatch;
}
