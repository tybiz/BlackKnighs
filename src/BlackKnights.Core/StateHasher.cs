using System.Security.Cryptography;
using BlackKnights.Core.Cards;

namespace BlackKnights.Core;

/// <summary>
/// Hash of the full simulation state from a canonical binary encoding. Used to compare a replay
/// against the original run and to detect client/server desync.
/// </summary>
internal static class StateHasher
{
    public static string Compute(MatchState state)
    {
        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            w.Write(state.Tick);
            w.Write(state.Round);
            w.Write((int)state.Phase);
            w.Write(state.PhaseEndTick);
            w.Write(state.Target);
            w.Write(state.NextCardId);
            w.Write(state.Rng.State);
            w.Write(state.Rng.Increment);
            w.Write(state.Result is null ? -2 : state.Result.Winner ?? -1);
            w.Write(state.Result is null ? -1 : (int)state.Result.Reason);

            foreach (var p in state.Players)
            {
                w.Write(p.Index);
                w.Write(p.Knight.Id);
                w.Write(p.Hp);
                w.Write(p.Armor);
                WriteCards(w, p.Deck);
                WriteCards(w, p.Hand);
                WriteCards(w, p.Table);
                WriteCards(w, p.DiscardPile);
                w.Write(p.HasPassed);
                w.Write(p.ShowsPassed);
                w.Write(p.Forfeited);
                w.Write(p.GlobalReadyTick);
                w.Write(p.DrawReadyTick);
                w.Write(p.DiscardReadyTick);
                w.Write(p.PlayReadyTick);
                foreach (var s in p.Skills)
                {
                    w.Write(s.Definition.Id);
                    w.Write(s.ReadyTick);
                    w.Write(s.UsedThisRound);
                    w.Write(s.UsedThisMatch);
                }
                var revealed = p.RevealedToOpponent.Select(id => id.Value).OrderBy(v => v).ToArray();
                w.Write(revealed.Length);
                foreach (var id in revealed) w.Write(id);
            }
        }

        return Convert.ToHexString(SHA256.HashData(stream.ToArray()));
    }

    static void WriteCards(BinaryWriter w, List<Card> cards)
    {
        w.Write(cards.Count);
        foreach (var card in cards)
        {
            w.Write(card.Id.Value);
            w.Write(card.Suits.Count);
            foreach (var suit in card.Suits) w.Write((int)suit);
            w.Write(card.Rank is { } rank ? (int)rank : 0);
            w.Write(card.BaseValues.Count);
            foreach (var value in card.BaseValues) w.Write(value);
        }
    }
}
