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

/// <summary>
/// What others may know about a player: no hand cards, no deck count, no cooldowns.
/// <see cref="RevealedTable"/> holds the table cards revealed to the viewing opponent by skills.
/// </summary>
/// <remarks>Discard pile contents are hidden from everyone; only skills read them.</remarks>
public sealed record PublicPlayerView(
    int Index,
    string KnightId,
    int Hp,
    int MaxHp,
    int HandCount,
    int TableCount,
    IReadOnlyList<CardView> RevealedTable,
    int DiscardCount,
    bool ShowsPassed)
{
    internal static PublicPlayerView Create(MatchState state, PlayerState player, bool includeRevealed) => new(
        player.Index,
        player.Knight.Id,
        player.Hp,
        player.Knight.MaxHp,
        player.Hand.Count,
        player.Table.Count,
        includeRevealed
            ? player.Table.Where(c => player.RevealedToOpponent.Contains(c.Id)).Select(c => CardViews.Create(state, player, c)).ToArray()
            : [],
        player.DiscardPile.Count,
        player.ShowsPassed);
}

/// <summary>Per-player filtered view of the match. The server sends only this to clients.</summary>
public sealed record MatchView(
    int Tick,
    int TickRate,
    int Round,
    MatchPhase Phase,
    int PhaseEndTick,
    int Target,
    SelfView You,
    PublicPlayerView Opponent,
    MatchResult? Result)
{
    public static MatchView Create(MatchState state, int playerIndex)
    {
        var self = state.Players[playerIndex];
        var opponent = state.Opponent(self);

        IReadOnlyList<CardView> Views(IEnumerable<Card> cards) => cards.Select(c => CardViews.Create(state, self, c)).ToArray();

        var you = new SelfView(
            self.Index,
            self.Knight.Id,
            self.Hp,
            self.Knight.MaxHp,
            self.Knight.HandLimit,
            Views(self.Hand),
            Views(self.Table),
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

        return new MatchView(state.Tick, state.Rules.TickRate, state.Round, state.Phase, state.PhaseEndTick, state.Target,
            you, PublicPlayerView.Create(state, opponent, includeRevealed: true), state.Result);
    }
}

/// <summary>
/// What spectators see: public information of both players only. Cards revealed by a skill stay
/// private to the player who revealed them.
/// </summary>
public sealed record ObserverView(
    int Tick,
    int TickRate,
    int Round,
    MatchPhase Phase,
    int PhaseEndTick,
    int Target,
    IReadOnlyList<PublicPlayerView> Players,
    MatchResult? Result)
{
    public static ObserverView Create(MatchState state) => new(
        state.Tick,
        state.Rules.TickRate,
        state.Round,
        state.Phase,
        state.PhaseEndTick,
        state.Target,
        state.Players.Select(p => PublicPlayerView.Create(state, p, includeRevealed: false)).ToArray(),
        state.Result);
}

internal static class CardViews
{
    public static CardView Create(MatchState state, PlayerState owner, Card card) =>
        new(card.Id, card.Suit, card.Rank, state.CardValues(owner, card));
}
