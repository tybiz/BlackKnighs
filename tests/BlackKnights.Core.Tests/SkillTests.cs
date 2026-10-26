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
        var cards = player.Hand.Select(c => c.Id).ToArray();

        Assert.Null(m.Do(0, new UseSkillCommand("merge", cards)));

        Assert.Equal(m.State.Tick - 1 + 80, player.Skills.Single().ReadyTick); // 4000 ms
    }

    [Fact]
    public void Merge_rejects_non_diamond_cards()
    {
        var m = TestData.NewMatch("diamond");
        var player = m.State.Players[0];
        player.Hand.Clear();
        var five = m.Add(player.Hand, Suit.Diamonds, Rank.Five);
        var six = m.Add(player.Hand, Suit.Hearts, Rank.Six);

        Assert.Equal(RejectionReason.InvalidTarget, m.Do(0, new UseSkillCommand("merge", [five.Id, six.Id])));
        Assert.Equal(2, player.Hand.Count);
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
    public void Ace_knight_passive_affects_only_its_owner()
    {
        var m = TestData.NewMatch("ace", "spyglass");
        var ace = m.Add(m.State.Players[1].Hand, Suit.Clubs, Rank.Ace);

        Assert.Equal([1, 11], m.State.CardValues(m.State.Players[1], ace));
    }
}
