using BlackKnights.Core.Cards;

namespace BlackKnights.Core.Tests;

public class SkillTests
{
    [Fact]
    public void Peek_reveals_an_opponent_table_card_once_per_round()
    {
        var m = TestData.NewMatch();
        m.SetTable(1, Rank.King);

        Assert.Null(m.Do(0, new UseSkillCommand("peek")));

        var revealed = Assert.Single(m.ViewFor(0).Opponent.RevealedTable);
        Assert.Equal(Rank.King, revealed.Rank);
        Assert.Equal([revealed.Id], m.ViewFor(1).You.RevealedToOpponent);

        m.IdleUntil(20);
        Assert.Equal(RejectionReason.OnCooldown, m.Do(0, new UseSkillCommand("peek")));
    }

    [Fact]
    public void Peek_reveals_the_whole_opponent_table_but_not_later_cards()
    {
        var m = TestData.NewMatch();
        m.SetTable(1, Rank.King, Rank.Two);

        m.Do(0, new UseSkillCommand("peek"));
        Assert.Equal(2, m.ViewFor(0).Opponent.RevealedTable.Count);

        m.Add(m.State.Players[1].Table, Suit.Hearts, Rank.Five);
        Assert.Equal(2, m.ViewFor(0).Opponent.RevealedTable.Count);
        Assert.Equal(3, m.ViewFor(0).Opponent.TableCount);
    }

    [Fact]
    public void Peek_recharges_and_reveals_reset_next_round()
    {
        var m = TestData.NewMatch();
        m.SetTable(1, Rank.King);
        m.Do(0, new UseSkillCommand("peek"));

        m.Do(new PlayerCommand(0, new PassCommand()), new PlayerCommand(1, new PassCommand()));
        m.IdleUntil(m.State.PhaseEndTick + 1);

        Assert.Empty(m.ViewFor(0).Opponent.RevealedTable);
        Assert.True(m.ViewFor(0).You.Skills.Single().IsReady);
        m.SetTable(1, Rank.Five);
        Assert.Null(m.Do(0, new UseSkillCommand("peek")));
    }

    [Fact]
    public void Peek_on_empty_table_is_rejected_without_cooldown()
    {
        var m = TestData.NewMatch();

        Assert.Equal(RejectionReason.InvalidTarget, m.Do(0, new UseSkillCommand("peek")));
        Assert.True(m.State.Players[0].Skills.Single().IsReady(m.State.Tick));
    }

    [Fact]
    public void Peek_is_blocked_once_opponent_passes()
    {
        var m = TestData.NewMatch();
        m.SetTable(1, Rank.King);
        m.Do(1, new PassCommand());

        Assert.Equal(RejectionReason.OpponentPassed, m.Do(0, new UseSkillCommand("peek")));
    }

    [Fact]
    public void Unknown_skill_is_rejected()
    {
        var m = TestData.NewMatch();

        Assert.Equal(RejectionReason.UnknownSkill, m.Do(0, new UseSkillCommand("merge")));
    }

    [Fact]
    public void Merge_combines_two_diamonds_into_the_deck()
    {
        var m = TestData.NewMatch("diamond");
        var player = m.State.Players[0];
        player.Hand.Clear();
        var five = m.Add(player.Hand, Suit.Diamonds, Rank.Five);
        var ace = m.Add(player.Hand, Suit.Diamonds, Rank.Ace);
        var deckBefore = player.Deck.Count;

        Assert.Null(m.Do(0, new UseSkillCommand("merge", [five.Id, ace.Id])));

        Assert.Empty(player.Hand);
        Assert.Equal(deckBefore + 1, player.Deck.Count);
        var merged = Assert.Single(player.Deck, c => c.Rank is null);
        Assert.Equal([6, 16], merged.BaseValues);
        Assert.Equal(Suit.Diamonds, merged.Suit);
    }

    [Fact]
    public void Merge_goes_on_time_cooldown()
    {
        var m = TestData.NewMatch("diamond");
        var player = m.State.Players[0];
        player.Hand.Clear();
        var cards = new[] { m.Add(player.Hand, Suit.Diamonds, Rank.Two).Id, m.Add(player.Hand, Suit.Diamonds, Rank.Three).Id };

        Assert.Null(m.Do(0, new UseSkillCommand("merge", cards)));

        Assert.Equal(m.State.Tick - 1 + 80, player.Skills.Single().ReadyTick); // 4000 ms
    }

    [Fact]
    public void Merge_takes_any_two_cards_and_keeps_all_their_suits()
    {
        var m = TestData.NewMatch("diamond");
        var player = m.State.Players[0];
        player.Hand.Clear();
        var five = m.Add(player.Hand, Suit.Diamonds, Rank.Five);
        var six = m.Add(player.Hand, Suit.Spades, Rank.Six);

        Assert.Null(m.Do(0, new UseSkillCommand("merge", [five.Id, six.Id])));

        var merged = Assert.Single(player.Deck, c => c.Rank is null);
        Assert.Equal([11], merged.BaseValues);
        Assert.Equal([Suit.Diamonds, Suit.Spades], merged.Suits);
    }

    [Fact]
    public void Merging_a_merged_card_adds_up_the_suits()
    {
        var m = TestData.NewMatch("diamond");
        var player = m.State.Players[0];
        player.Hand.Clear();
        var merged = m.State.CreateCard([Suit.Diamonds, Suit.Spades], null, [11]);
        player.Hand.Add(merged);
        var two = m.Add(player.Hand, Suit.Diamonds, Rank.Two);

        Assert.Null(m.Do(0, new UseSkillCommand("merge", [merged.Id, two.Id])));

        var result = Assert.Single(player.Deck, c => c.Rank is null);
        Assert.Equal([13], result.BaseValues);
        Assert.Equal([Suit.Diamonds, Suit.Spades, Suit.Diamonds], result.Suits);
    }

    [Fact]
    public void Merge_rejects_same_card_twice_and_missing_cards()
    {
        var m = TestData.NewMatch("diamond");
        var card = m.State.Players[0].Hand[0];

        Assert.Equal(RejectionReason.InvalidTarget, m.Do(0, new UseSkillCommand("merge", [card.Id, card.Id])));
        Assert.Equal(RejectionReason.CardNotInHand, m.Do(0, new UseSkillCommand("merge", [card.Id, new CardId(9999)])));
    }

    [Fact]
    public void Ace_knight_aces_have_four_values()
    {
        var m = TestData.NewMatch("ace");
        var player = m.State.Players[0];
        var ace = m.Add(player.Hand, Suit.Clubs, Rank.Ace);

        Assert.Equal([1, 2, 10, 11], m.ViewFor(0).You.Hand.Single(c => c.Id == ace.Id).Values);
    }

    [Fact]
    public void Ace_knight_tens_may_count_as_nine()
    {
        var m = TestData.NewMatch("ace");
        var player = m.State.Players[0];
        var king = m.Add(player.Hand, Suit.Clubs, Rank.King);
        var five = m.Add(player.Hand, Suit.Clubs, Rank.Five);

        Assert.Equal([9, 10], m.State.CardValues(player, king));
        Assert.Equal([5], m.State.CardValues(player, five));

        m.SetTable(0, Rank.King, Rank.Queen, Rank.Three); // 23 for others, 9 + 9 + 3 = 21 here
        Assert.Equal(21, m.State.TableSum(player));
        m.SetTable(1, Rank.King, Rank.Queen, Rank.Three);
        Assert.Equal(23, m.State.TableSum(m.State.Players[1]));
    }

    [Fact]
    public void Extra_value_needs_valid_params()
    {
        var knight = Content.ContentLoader.ParseKnight(
            """{ "id": "x", "name": "X", "maxHp": 10, "passives": [ { "effect": "ExtraValue", "params": { "ranks": [ "Nope" ], "value": 9 } } ] }""");

        Assert.Throws<InvalidDataException>(() => Effects.EffectRegistry.CreateDefault().Validate(knight));
    }

    [Fact]
    public void Ace_knight_passive_affects_only_its_owner()
    {
        var m = TestData.NewMatch("ace", "spyglass");
        var ace = m.Add(m.State.Players[1].Hand, Suit.Clubs, Rank.Ace);

        Assert.Equal([1, 11], m.State.CardValues(m.State.Players[1], ace));
    }
}
