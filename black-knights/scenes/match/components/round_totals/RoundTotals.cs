using BlackKnights.Core;
using BlackKnights.Core.Cards;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>
/// Both table totals side by side, the same size, with the suits on each table (layout in round_totals.tscn).
/// During a round the opponent's total is hidden and only revealed cards count; after the round both stay
/// until the next one starts.
/// </summary>
public partial class RoundTotals : HBoxContainer
{
    SideTotal Mine => GetNode<SideTotal>("Mine");
    SideTotal Theirs => GetNode<SideTotal>("Theirs");

    /// <summary>The running round, from the player's view.</summary>
    public void ShowRound(MatchView view)
    {
        Mine.Display("You", $"{view.You.TableSum}", SumColor(view.You.TableSum, view.Target), Count(view.You.Table));
        var opponent = view.Opponent;
        Theirs.Display("Foe", opponent.TableCount == 0 ? "0" : "?", Palette.Ash, Count(opponent.RevealedTable));
    }

    /// <summary>The resolved round: both totals and suits are public now.</summary>
    public void ShowResolved(RoundResolved resolved, int me, int target)
    {
        var them = 1 - me;
        Mine.Display("You", $"{resolved.Sums[me]}", SumColor(resolved.Sums[me], target), resolved.Suits[me]);
        Theirs.Display("Foe", $"{resolved.Sums[them]}", SumColor(resolved.Sums[them], target), resolved.Suits[them]);
    }

    static Color SumColor(int sum, int target) => sum > target ? Palette.Blood : Palette.White;

    static Dictionary<Suit, int> Count(IEnumerable<CardView> cards) =>
        cards.SelectMany(card => card.Suits).GroupBy(suit => suit).ToDictionary(g => g.Key, g => g.Count());
}
