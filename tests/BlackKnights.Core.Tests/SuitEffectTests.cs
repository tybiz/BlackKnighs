using BlackKnights.Core.Cards;
using BlackKnights.Core.Content;

namespace BlackKnights.Core.Tests;

public class DeckShareTests
{
    static List<(Suit Suit, Rank Rank)> Deck(string knight) => TestData.Knight(knight).Deck.Cards().ToList();

    [Fact]
    public void Shares_cut_from_the_top_and_keep_aces()
    {
        var deck = new DeckDefinition { SuitShares = new() { [Suit.Hearts] = 25, [Suit.Clubs] = 75 } };

        var cards = deck.Cards().ToList();

        Assert.Equal([Rank.Ace, Rank.Two, Rank.Three, Rank.Four], cards.Where(c => c.Suit == Suit.Hearts).Select(c => c.Rank));
        Assert.Equal(10, cards.Count(c => c.Suit == Suit.Clubs)); // A + 2..10, no J/Q/K
        Assert.DoesNotContain(cards, c => c.Suit == Suit.Clubs && c.Rank >= Rank.Jack);
    }

    [Fact]
    public void Knight_decks_follow_their_shares()
    {
        var diamond = Deck("diamond");
        Assert.Equal(20, diamond.Count); // 13 diamonds + A..7 of spades, dealt in 2 copies
        Assert.Equal(2, TestData.Knight("diamond").Deck.Copies);
        Assert.Equal(13, diamond.Count(c => c.Suit == Suit.Diamonds));
        Assert.Equal(Rank.Seven, diamond.Where(c => c.Suit == Suit.Spades).Max(c => c.Rank));

        var spyglass = Deck("spyglass");
        Assert.Equal(30, spyglass.Count); // 13 spades + 13 clubs + A..4 of hearts
        Assert.DoesNotContain(spyglass, c => c.Suit == Suit.Diamonds);

        Assert.Equal(52, Deck("ace").Count);
    }

    [Fact]
    public void Invalid_share_is_rejected() =>
        Assert.Throws<InvalidDataException>(() => new DeckDefinition { SuitShares = new() { [Suit.Hearts] = 120 } }.Cards().ToList());
}

/// <summary>Both tables total 20, so only the suit effects change HP and armor.</summary>
public class SuitEffectTests
{
    static Match NewMatch() => TestData.NewMatch(rules: new Ruleset { RoundDurationMs = 10_000, IntermissionMs = 1_000 });

    static void Table(Match m, int player, Suit suit, params Rank[] ranks)
    {
        var table = m.State.Players[player].Table;
        table.Clear();
        foreach (var rank in ranks) m.Add(table, suit, rank);
    }

    static RoundResolved Resolve(Match m) =>
        m.Do(new PlayerCommand(0, new PassCommand()), new PlayerCommand(1, new PassCommand())).Events.OfType<RoundResolved>().Single();

    [Fact]
    public void Diamonds_give_armor_and_hearts_heal_up_to_max()
    {
        var m = NewMatch();
        m.State.Players[1].Hp = 25;
        Table(m, 0, Suit.Diamonds, Rank.Ten, Rank.King);
        Table(m, 1, Suit.Hearts, Rank.Ten, Rank.King);

        var resolved = Resolve(m);

        Assert.Equal(2, m.State.Players[0].Armor);
        Assert.Equal(27, m.State.Players[1].Hp);
        Assert.Equal([2, 0], resolved.Armor);
        Assert.Equal([0, 2], resolved.Healed);
        Assert.Equal(2, resolved.Suits[0][Suit.Diamonds]);
        Assert.Equal(2, resolved.Suits[1][Suit.Hearts]);
        Assert.Equal(2, m.ViewFor(1).Opponent.Armor);
        Assert.Equal(2, m.ViewFor(0).You.Armor);
    }

    [Fact]
    public void Heal_never_goes_above_max_hp()
    {
        var m = NewMatch();
        Table(m, 0, Suit.Hearts, Rank.Ten, Rank.King);
        Table(m, 1, Suit.Hearts, Rank.Ten, Rank.King);

        var resolved = Resolve(m);

        Assert.Equal(m.State.Players[0].Knight.MaxHp, m.State.Players[0].Hp);
        Assert.Equal([0, 0], resolved.Healed);
    }

    [Fact]
    public void Clubs_break_two_armor_each()
    {
        var m = NewMatch();
        m.State.Players[0].Armor = 3;
        Table(m, 0, Suit.Hearts, Rank.Ten, Rank.King);
        Table(m, 1, Suit.Clubs, Rank.Ten, Rank.King);

        Resolve(m);

        Assert.Equal(0, m.State.Players[0].Armor);
    }

    [Fact]
    public void Spades_deal_damage_that_armor_gained_this_round_absorbs()
    {
        var m = NewMatch();
        Table(m, 0, Suit.Diamonds, Rank.Ten, Rank.King, Rank.Ace); // 21, +3 armor
        Table(m, 1, Suit.Spades, Rank.Ten, Rank.King, Rank.Ace);   // 21, 3 damage

        var resolved = Resolve(m);

        Assert.Equal([3, 0], resolved.Damage);
        Assert.Equal(0, m.State.Players[0].Armor);
        Assert.Equal(m.State.Players[0].Knight.MaxHp, m.State.Players[0].Hp);
    }

    [Fact]
    public void Armor_carries_over_and_absorbs_table_damage()
    {
        var m = NewMatch();
        m.State.Players[0].Armor = 5;
        Table(m, 0, Suit.Hearts, Rank.Ten, Rank.Six);   // 16
        Table(m, 1, Suit.Diamonds, Rank.Ten, Rank.King); // 20: 4 damage to player 0

        Resolve(m);

        Assert.Equal(1, m.State.Players[0].Armor);
        Assert.Equal(m.State.Players[0].Knight.MaxHp, m.State.Players[0].Hp);
    }

    [Fact]
    public void Merged_card_applies_the_effect_of_every_suit()
    {
        var m = NewMatch();
        Table(m, 0, Suit.Hearts, Rank.Ten);
        m.State.Players[0].Table.Add(m.State.CreateCard([Suit.Diamonds, Suit.Spades, Suit.Diamonds], null, [10])); // 20
        m.State.Players[1].Hp = 20;
        Table(m, 1, Suit.Hearts, Rank.Ten, Rank.King); // 20, heals 2

        var resolved = Resolve(m);

        Assert.Equal([0, 1], resolved.Damage);
        Assert.Equal(2, m.State.Players[0].Armor);
        Assert.Equal(20 - 1 + 2, m.State.Players[1].Hp);
    }

    [Fact]
    public void Every_card_counts_even_when_busting()
    {
        var m = NewMatch();
        Table(m, 0, Suit.Spades, Rank.Ten, Rank.King, Rank.Five); // 25: busts, still 3 spades
        Table(m, 1, Suit.Diamonds, Rank.Ten, Rank.King);         // 20, +2 armor

        Resolve(m);

        var defender = m.State.Players[1];
        Assert.Equal(0, defender.Armor);
        Assert.Equal(defender.Knight.MaxHp - 1 - 5, defender.Hp); // 3 spades - 2 armor, plus 25 - 20 from the table
    }
}
