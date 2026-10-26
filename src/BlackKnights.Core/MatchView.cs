using BlackKnights.Core.Cards;

namespace BlackKnights.Core;

public sealed record CardView(CardId Id, Suit Suit, Rank? Rank, IReadOnlyList<int> Values);

public sealed record SkillView(string Id, string? Name, int ReadyTick, bool UsedThisRound, bool UsedThisMatch, bool IsReady);

public sealed record SelfView(
    int Index,
    string KnightId,
    int Hp,
    int MaxHp,
    int HandLimit,
    IReadOnlyList<CardView> Hand,
    IReadOnlyList<CardView> Table,
    int TableSum,
    int DeckCount,
    int DiscardCount,
    IReadOnlyList<CardId> RevealedToOpponent,
    bool HasPassed,
    int GlobalReadyTick,
    int DrawReadyTick,
    int DiscardReadyTick,
    int PlayReadyTick,
    IReadOnlyList<SkillView> Skills);

/// <summary>What a player may know about the opponent: no hand cards, no deck count, no cooldowns.</summary>
/// <remarks>Discard pile contents are hidden from both players; only skills read them.</remarks>
public sealed record OpponentView(
    int Index,
    string KnightId,
    int Hp,
    int MaxHp,
    int HandCount,
    int TableCount,
    IReadOnlyList<CardView> RevealedTable,
    int DiscardCount,
    bool ShowsPassed);

/// <summary>Per-player filtered view of the match. The server sends only this to clients.</summary>
public sealed record MatchView(
    int Tick,
    int TickRate,
    int Round,
    MatchPhase Phase,
    int PhaseEndTick,
    int Target,
    SelfView You,
    OpponentView Opponent,
    MatchResult? Result)
{
    public static MatchView Create(MatchState state, int playerIndex)
    {
        var self = state.Players[playerIndex];
        var opponent = state.Opponent(self);

        CardView View(PlayerState owner, Card card) => new(card.Id, card.Suit, card.Rank, state.CardValues(owner, card));
        IReadOnlyList<CardView> Views(PlayerState owner, IEnumerable<Card> cards) => cards.Select(c => View(owner, c)).ToArray();

        var you = new SelfView(
            self.Index,
            self.Knight.Id,
            self.Hp,
            self.Knight.MaxHp,
            self.Knight.HandLimit,
            Views(self, self.Hand),
            Views(self, self.Table),
            state.TableSum(self),
            self.Deck.Count,
            self.DiscardPile.Count,
            self.RevealedToOpponent.OrderBy(id => id.Value).ToArray(),
            self.HasPassed,
            self.GlobalReadyTick,
            self.DrawReadyTick,
            self.DiscardReadyTick,
            self.PlayReadyTick,
            self.Skills.Select(s => new SkillView(s.Definition.Id, s.Definition.Name, s.ReadyTick, s.UsedThisRound, s.UsedThisMatch, s.IsReady(state.Tick))).ToArray());

        var them = new OpponentView(
            opponent.Index,
            opponent.Knight.Id,
            opponent.Hp,
            opponent.Knight.MaxHp,
            opponent.Hand.Count,
            opponent.Table.Count,
            Views(opponent, opponent.Table.Where(c => opponent.RevealedToOpponent.Contains(c.Id))),
            opponent.DiscardPile.Count,
            opponent.ShowsPassed);

        return new MatchView(state.Tick, state.Rules.TickRate, state.Round, state.Phase, state.PhaseEndTick, state.Target, you, them, state.Result);
    }
}
