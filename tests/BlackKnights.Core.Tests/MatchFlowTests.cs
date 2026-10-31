using BlackKnights.Core.Cards;

namespace BlackKnights.Core.Tests;

// SimpleRules: round 200 ticks, intermission 20, action lock 10, each action cooldown 20, no GCD.
public class MatchFlowTests
{
    [Fact]
    public void Match_starts_in_round_one_with_two_cards_each()
    {
        var m = TestData.NewMatch("spyglass", "diamond");

        Assert.Equal(1, m.State.Round);
        Assert.Equal(MatchPhase.Round, m.State.Phase);
        Assert.Equal(200, m.State.PhaseEndTick);
        Assert.All(m.State.Players, p => Assert.Equal(2, p.Hand.Count));
        Assert.Equal(30 - 2, m.State.Players[0].Deck.Count);
        Assert.Equal(40 - 2, m.State.Players[1].Deck.Count);
        Assert.All(m.State.Players[1].Hand, c => Assert.Contains(c.Suit, new[] { Suit.Diamonds, Suit.Spades }));
    }

    [Fact]
    public void Draw_respects_action_lock_then_own_cooldown()
    {
        var m = TestData.NewMatch();

        Assert.Null(m.Do(0, new DrawCommand()));
        Assert.Equal(RejectionReason.OnGlobalCooldown, m.Do(0, new DrawCommand()));
        m.IdleUntil(10);
        Assert.Equal(RejectionReason.OnCooldown, m.Do(0, new DrawCommand()));
        m.IdleUntil(20);
        Assert.Null(m.Do(0, new DrawCommand()));
        Assert.Equal(4, m.State.Players[0].Hand.Count);
    }

    [Fact]
    public void Action_lock_is_shared_between_actions()
    {
        var m = TestData.NewMatch();
        var card = m.State.Players[0].Hand[0];

        Assert.Null(m.Do(0, new DrawCommand()));
        Assert.Equal(RejectionReason.OnGlobalCooldown, m.Do(0, new PlayCommand(card.Id)));
        m.IdleUntil(10);
        Assert.Null(m.Do(0, new PlayCommand(card.Id)));
    }

    [Fact]
    public void Action_with_global_cooldown_locks_longer_than_animation()
    {
        var rules = TestData.SimpleRules;
        var m = TestData.NewMatch(rules: new Content.Ruleset
        {
            TickRate = rules.TickRate,
            RoundDurationMs = rules.RoundDurationMs,
            ActionLockMs = rules.ActionLockMs,
            Actions = new Content.ActionTimings
            {
                Draw = new Content.ActionTiming { CooldownMs = 1_000, GlobalCooldownMs = 2_000 }, // 40 ticks
                Play = new Content.ActionTiming(),
            },
        });
        var card = m.State.Players[0].Hand[0];

        Assert.Null(m.Do(0, new DrawCommand()));
        m.IdleUntil(20);
        Assert.Equal(RejectionReason.OnGlobalCooldown, m.Do(0, new PlayCommand(card.Id)));
        m.IdleUntil(40);
        Assert.Null(m.Do(0, new PlayCommand(card.Id)));
    }

    [Fact]
    public void Discard_pile_contents_are_hidden_in_views()
    {
        var m = TestData.NewMatch();
        m.Do(0, new DiscardCommand(m.State.Players[0].Hand[0].Id));

        Assert.Equal(1, m.ViewFor(0).You.DiscardCount);
        Assert.Equal(1, m.ViewFor(1).Opponent.DiscardCount);
    }

    [Fact]
    public void Rejected_command_does_not_trigger_global_cooldown()
    {
        var m = TestData.NewMatch();

        Assert.Equal(RejectionReason.CardNotInHand, m.Do(0, new PlayCommand(new CardId(9999))));
        Assert.Null(m.Do(0, new DrawCommand()));
    }

    [Fact]
    public void Draw_is_rejected_when_hand_is_full()
    {
        var m = TestData.NewMatch();

        m.Do(0, new DrawCommand());
        m.IdleUntil(20);
        m.Do(0, new DrawCommand());
        m.IdleUntil(40);

        Assert.Equal(RejectionReason.HandFull, m.Do(0, new DrawCommand()));
    }

    [Fact]
    public void Draw_is_rejected_when_deck_is_empty()
    {
        var m = TestData.NewMatch();
        m.State.Players[0].Deck.Clear();

        Assert.Equal(RejectionReason.DeckEmpty, m.Do(0, new DrawCommand()));
    }

    [Fact]
    public void Play_and_discard_move_cards()
    {
        var m = TestData.NewMatch();
        var player = m.State.Players[0];
        var (first, second) = (player.Hand[0], player.Hand[1]);

        Assert.Null(m.Do(0, new PlayCommand(first.Id)));
        m.IdleUntil(10);
        Assert.Null(m.Do(0, new DiscardCommand(second.Id)));

        Assert.Equal([first], player.Table);
        Assert.Equal([second], player.DiscardPile);
        Assert.Empty(player.Hand);
        Assert.Equal(m.State.TableSum(player), m.ViewFor(0).You.TableSum);
    }

    [Fact]
    public void Both_passing_resolves_round_immediately()
    {
        var m = TestData.NewMatch();
        m.SetTable(0, Rank.King, Rank.Queen, Rank.Three); // 23
        m.SetTable(1, Rank.King, Rank.Ace);               // 21

        var result = m.Do(new PlayerCommand(0, new PassCommand()), new PlayerCommand(1, new PassCommand()));

        var resolved = Assert.Single(result.Events.OfType<RoundResolved>());
        Assert.Equal([23, 21], resolved.Sums);
        Assert.Equal([4, 2], resolved.Damage);
        Assert.Equal([m.State.Players[0].Knight.MaxHp - 4, m.State.Players[1].Knight.MaxHp - 2], m.State.Players.Select(p => p.Hp));
        Assert.Equal(MatchPhase.Intermission, m.State.Phase);
        Assert.All(m.State.Players, p => Assert.Empty(p.Table));
        Assert.Equal(3, m.State.Players[0].DiscardPile.Count);
    }

    [Fact]
    public void Round_ends_on_timeout_and_next_round_deals_a_card()
    {
        var m = TestData.NewMatch();

        m.IdleUntil(200);
        Assert.Equal(MatchPhase.Round, m.State.Phase);
        var resolveStep = m.Do();
        Assert.Single(resolveStep.Events.OfType<RoundResolved>());
        Assert.Equal(MatchPhase.Intermission, m.State.Phase);
        Assert.Equal(220, m.State.PhaseEndTick);

        m.IdleUntil(220);
        var startStep = m.Do();
        var started = Assert.Single(startStep.Events.OfType<RoundStarted>());
        Assert.Equal(2, started.Round);
        Assert.Equal(420, started.EndTick);
        Assert.All(m.State.Players, p => Assert.Equal(3, p.Hand.Count));
    }

    [Fact]
    public void Commands_during_intermission_are_rejected()
    {
        var m = TestData.NewMatch();
        m.Do(new PlayerCommand(0, new PassCommand()), new PlayerCommand(1, new PassCommand()));

        Assert.Equal(RejectionReason.NotInRound, m.Do(0, new DrawCommand()));
    }

    [Fact]
    public void Passed_player_cannot_act_and_pass_is_visible()
    {
        var m = TestData.NewMatch();

        var step = m.Do(new PlayerCommand(0, new PassCommand()));

        Assert.Single(step.Events.OfType<PlayerPassed>());
        Assert.Equal(RejectionReason.AlreadyPassed, m.Do(0, new DrawCommand()));
        Assert.True(m.ViewFor(1).Opponent.ShowsPassed);
        Assert.Equal(MatchPhase.Round, m.State.Phase);
    }

    [Fact]
    public void First_pass_shortens_the_round_by_the_share_left()
    {
        var m = TestData.NewMatch(); // round 200 ticks, pass limit 5 s = 100 ticks
        m.IdleUntil(100);            // half the round left

        m.Do(new PlayerCommand(0, new PassCommand()));

        Assert.Equal(100 + 50, m.State.PhaseEndTick);
        m.Do(1, new DrawCommand());
        Assert.Equal(150, m.State.PhaseEndTick); // the second player's actions don't move it again
    }

    [Fact]
    public void Round_start_draw_with_full_hand_goes_to_discard()
    {
        var m = TestData.NewMatch();
        var player = m.State.Players[0];
        m.Add(player.Hand, Suit.Hearts, Rank.Two);
        m.Add(player.Hand, Suit.Hearts, Rank.Three);

        m.Do(new PlayerCommand(0, new PassCommand()), new PlayerCommand(1, new PassCommand()));
        m.IdleUntil(m.State.PhaseEndTick + 1);

        Assert.Equal(2, m.State.Round);
        Assert.Equal(4, player.Hand.Count);
        Assert.Single(player.DiscardPile);
    }

    [Fact]
    public void Decay_raises_card_values_from_start_round()
    {
        var m = TestData.NewMatch();
        var player = m.State.Players[0];
        var king = m.Add(player.Hand, Suit.Hearts, Rank.King);
        var ace = m.Add(player.Hand, Suit.Hearts, Rank.Ace);

        m.State.Round = 3;
        Assert.Equal([10], m.State.CardValues(player, king));
        m.State.Round = 5;
        Assert.Equal([12], m.State.CardValues(player, king));
        Assert.Equal([3, 13], m.State.CardValues(player, ace));
    }

    [Fact]
    public void Match_ends_when_hp_is_depleted()
    {
        var m = TestData.NewMatch();
        m.State.Players[1].Hp = 2;
        m.SetTable(0, Rank.King, Rank.Queen); // 20
        m.SetTable(1, Rank.King, Rank.Five);  // 15

        var step = m.Do(new PlayerCommand(0, new PassCommand()), new PlayerCommand(1, new PassCommand()));

        Assert.True(m.IsFinished);
        Assert.Equal(new MatchResult(0, MatchEndReason.HpDepleted), m.State.Result);
        Assert.Single(step.Events.OfType<MatchEnded>());
        Assert.Equal(RejectionReason.MatchFinished, m.Do(0, new DrawCommand()));
    }

    [Fact]
    public void Overshooter_dies_first_when_both_would_die()
    {
        var m = TestData.NewMatch();
        m.State.Players[0].Hp = 1;
        m.State.Players[1].Hp = 1;
        m.SetTable(0, Rank.King, Rank.Queen, Rank.King);  // 30, overshoot 9
        m.SetTable(1, Rank.King, Rank.Eight);             // 18

        var step = m.Do(new PlayerCommand(0, new PassCommand()), new PlayerCommand(1, new PassCommand()));

        Assert.Equal(new MatchResult(1, MatchEndReason.HpDepleted), m.State.Result);
        Assert.Equal([18, 0], step.Events.OfType<RoundResolved>().Single().Damage);
        Assert.Equal(1, m.State.Players[1].Hp);
    }

    [Fact]
    public void Bigger_overshoot_dies_first_when_both_bust()
    {
        var m = TestData.NewMatch();
        m.State.Players[0].Hp = 1;
        m.State.Players[1].Hp = 1;
        m.SetTable(0, Rank.King, Rank.Queen, Rank.Five);  // 25
        m.SetTable(1, Rank.King, Rank.Queen, Rank.Three); // 23

        m.Do(new PlayerCommand(0, new PassCommand()), new PlayerCommand(1, new PassCommand()));

        Assert.Equal(new MatchResult(1, MatchEndReason.HpDepleted), m.State.Result);
    }

    [Fact]
    public void Equal_overshoot_with_both_dying_is_a_draw()
    {
        var m = TestData.NewMatch();
        m.State.Players[0].Hp = 1;
        m.State.Players[1].Hp = 1;
        m.SetTable(0, Rank.King, Rank.Queen, Rank.Three); // 23
        m.SetTable(1, Rank.King, Rank.Queen, Rank.Three); // 23

        m.Do(new PlayerCommand(0, new PassCommand()), new PlayerCommand(1, new PassCommand()));

        Assert.Equal(new MatchResult(null, MatchEndReason.HpDepleted), m.State.Result);
    }

    [Fact]
    public void Match_ends_by_hp_when_both_players_run_out_of_cards()
    {
        var m = TestData.NewMatch();
        foreach (var p in m.State.Players)
        {
            p.Deck.Clear();
            p.Hand.Clear();
        }
        m.State.Players[0].Hp = 5;

        m.Do(new PlayerCommand(0, new PassCommand()), new PlayerCommand(1, new PassCommand()));

        Assert.Equal(new MatchResult(1, MatchEndReason.OutOfCards), m.State.Result);
    }

    [Fact]
    public void One_player_out_of_cards_does_not_end_the_match()
    {
        var m = TestData.NewMatch();
        m.State.Players[0].Deck.Clear();
        m.State.Players[0].Hand.Clear();

        m.Do(new PlayerCommand(0, new PassCommand()), new PlayerCommand(1, new PassCommand()));

        Assert.False(m.IsFinished);
    }

    [Fact]
    public void Max_rounds_ends_the_match_by_hp()
    {
        var rules = TestData.SimpleRules;
        var m = TestData.NewMatch(rules: new Content.Ruleset
        {
            TickRate = rules.TickRate,
            RoundDurationMs = rules.RoundDurationMs,
            MaxRounds = 1,
        });

        m.Do(new PlayerCommand(0, new PassCommand()), new PlayerCommand(1, new PassCommand()));

        Assert.Equal(new MatchResult(null, MatchEndReason.MaxRounds), m.State.Result);
    }

    [Fact]
    public void Opponent_view_hides_hand_and_table_contents()
    {
        var m = TestData.NewMatch();
        m.SetTable(1, Rank.King, Rank.Two);

        var view = m.ViewFor(0);

        Assert.Equal(2, view.Opponent.HandCount);
        Assert.Equal(2, view.Opponent.TableCount);
        Assert.Empty(view.Opponent.RevealedTable);
        Assert.Equal(2, view.You.Hand.Count);
    }

    [Fact]
    public void Invalid_player_index_is_rejected()
    {
        var m = TestData.NewMatch();

        Assert.Equal(RejectionReason.InvalidPlayer, m.Do(2, new DrawCommand()));
    }
}
