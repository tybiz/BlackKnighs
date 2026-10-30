using BlackKnights.Core.Cards;
using BlackKnights.Core.Content;

namespace BlackKnights.Core;

public enum MatchPhase { Round, Intermission, Finished }

public enum MatchEndReason { HpDepleted, OutOfCards, MaxRounds, Forfeit }

/// <summary>Winner is null for a draw.</summary>
public sealed record MatchResult(int? Winner, MatchEndReason Reason);

internal sealed class MatchState
{
    int _nextCardId = 1;

    internal MatchState(Ruleset rules, Pcg32 rng, IReadOnlyList<PlayerState> players)
    {
        Rules = rules;
        Rng = rng;
        Players = players;
        Target = rules.Target;
    }

    public Ruleset Rules { get; }
    public Pcg32 Rng { get; }
    public IReadOnlyList<PlayerState> Players { get; }

    public int Tick { get; internal set; }
    public int Round { get; internal set; }
    public MatchPhase Phase { get; internal set; }

    /// <summary>Tick at which the current round or intermission ends.</summary>
    public int PhaseEndTick { get; internal set; }

    /// <summary>Shared target for this round; skills may change it, it resets every round.</summary>
    public int Target { get; internal set; }

    public MatchResult? Result { get; internal set; }

    internal int NextCardId => _nextCardId;

    public PlayerState Opponent(PlayerState player) => Players[1 - player.Index];

    public Card CreateCard(IReadOnlyList<Suit> suits, Rank? rank, IReadOnlyList<int> baseValues) =>
        new(new CardId(_nextCardId++), suits, rank, baseValues);

    public Card CreateCard(Suit suit, Rank rank) => CreateCard([suit], rank, Card.StandardValues(rank));

    /// <summary>Current possible values of a card: base values, owner's passives, then decay.</summary>
    public IReadOnlyList<int> CardValues(PlayerState owner, Card card)
    {
        var values = card.BaseValues;
        foreach (var passive in owner.Passives)
            values = passive.ModifyCardValues(card, values);

        var bonus = Rules.Decay.BonusFor(Round);
        return values.Select(v => Math.Max(0, v + bonus)).Distinct().OrderBy(v => v).ToArray();
    }

    public int TableSum(PlayerState player) =>
        SumEvaluator.Best(player.Table.Select(c => CardValues(player, c)), Target);
}
