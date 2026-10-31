using System.Text.Json;
using BlackKnights.Core.Cards;

namespace BlackKnights.Core.Effects;

/// <summary>Aces of the owner may count as any of the configured values.</summary>
internal sealed class AceValuesPassive(JsonElement p) : PassiveEffect
{
    readonly int[] _values = EffectParams.RequiredIntArray(p, "values");

    public override IReadOnlyList<int> ModifyCardValues(Card card, IReadOnlyList<int> values) =>
        card.Rank == Rank.Ace ? _values : values;
}

/// <summary>Cards of the given ranks may also count as one extra value (Ace Knight: 10, J, Q, K as 9).</summary>
internal sealed class ExtraValuePassive(JsonElement p) : PassiveEffect
{
    readonly Rank[] _ranks = EffectParams.RequiredEnumArray<Rank>(p, "ranks");
    readonly int _value = EffectParams.RequiredInt(p, "value");

    public override IReadOnlyList<int> ModifyCardValues(Card card, IReadOnlyList<int> values) =>
        card.Rank is { } rank && _ranks.Contains(rank) && !values.Contains(_value) ? [.. values, _value] : values;
}

/// <summary>Reveals every card on the opponent's table right now; cards played later stay hidden. Needs a hidden card.</summary>
internal sealed class PeekOpponentTableSkill : SkillEffect
{
    public override RejectionReason? Execute(SkillContext context)
    {
        var opponent = context.Opponent;
        var hidden = opponent.Table.Where(c => !opponent.RevealedToOpponent.Contains(c.Id)).ToList();
        if (hidden.Count == 0) return RejectionReason.InvalidTarget;

        foreach (var card in hidden) opponent.RevealedToOpponent.Add(card.Id);
        return null;
    }
}

/// <summary>
/// Combines any two hand cards into one whose values are all pairwise sums and which keeps the
/// suits (and so the suit effects) of both, and shuffles it into a random position of the deck.
/// </summary>
internal sealed class MergeCardsSkill : SkillEffect
{
    public override RejectionReason? Execute(SkillContext context)
    {
        if (context.Cards.Count != 2 || context.Cards[0] == context.Cards[1])
            return RejectionReason.InvalidTarget;

        var self = context.Self;
        var first = self.FindInHand(context.Cards[0]);
        var second = self.FindInHand(context.Cards[1]);
        if (first is null || second is null) return RejectionReason.CardNotInHand;
        var values = first.BaseValues
            .SelectMany(x => second.BaseValues, (x, y) => x + y)
            .Distinct()
            .OrderBy(v => v)
            .ToArray();

        self.Hand.Remove(first);
        self.Hand.Remove(second);
        var merged = context.State.CreateCard([.. first.Suits, .. second.Suits], null, values);
        self.Deck.Insert(context.Rng.NextInt(self.Deck.Count + 1), merged);
        return null;
    }
}
