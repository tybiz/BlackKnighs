using BlackKnights.Core.Cards;

namespace BlackKnights.Core.Effects;

/// <summary>
/// Always-on knight effect. Hooks are virtual no-ops so adding a hook never breaks existing effects.
/// Hooks must be pure and deterministic: no clocks, no <see cref="System.Random"/>, no floats.
/// </summary>
internal abstract class PassiveEffect
{
    public virtual IReadOnlyList<int> ModifyCardValues(Card card, IReadOnlyList<int> values) => values;
}

/// <summary>
/// Active skill. <see cref="Execute"/> must validate everything before mutating state, so a
/// rejected skill leaves the match untouched and does not go on cooldown.
/// </summary>
internal abstract class SkillEffect
{
    public abstract RejectionReason? Execute(SkillContext context);
}

internal sealed class SkillContext
{
    internal SkillContext(MatchState state, PlayerState self, IReadOnlyList<CardId> cards)
    {
        State = state;
        Self = self;
        Cards = cards;
    }

    public MatchState State { get; }
    public PlayerState Self { get; }
    public PlayerState Opponent => State.Opponent(Self);
    public IReadOnlyList<CardId> Cards { get; }
    public Pcg32 Rng => State.Rng;
}
