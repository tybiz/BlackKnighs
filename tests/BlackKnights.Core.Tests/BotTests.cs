using BlackKnights.Core.Bots;
using BlackKnights.Core.Cards;

namespace BlackKnights.Core.Tests;

public class BotDecisionTests
{
    static Bot NewBot(Match m, int index, string botId, int? skillPercent = null)
    {
        var definition = TestData.Bot(botId);
        if (skillPercent is { } percent)
            definition = new BotDefinition
            {
                Id = definition.Id,
                Name = definition.Name,
                Knight = definition.Knight,
                StandMargin = definition.StandMargin,
                MistakePercent = 0,
                SkillPercent = percent,
            };
        return new Bot(definition, m.State.Players[index].Knight, seed: 1);
    }

    static void SetHand(Match m, int player, params Rank[] ranks) => SetHand(m, player, Suit.Clubs, ranks);

    static void SetHand(Match m, int player, Suit suit, params Rank[] ranks)
    {
        var hand = m.State.Players[player].Hand;
        hand.Clear();
        foreach (var rank in ranks) m.Add(hand, suit, rank);
    }

    [Fact]
    public void Plays_the_card_that_reaches_the_target()
    {
        var m = TestData.NewMatch();
        m.SetTable(0, Rank.King);
        SetHand(m, 0, Rank.Five, Rank.Ace);
        var ace = m.State.Players[0].Hand[1];

        Assert.Equal(new PlayCommand(ace.Id), NewBot(m, 0, "spyglass", skillPercent: 0).Choose(m.ViewFor(0)));
    }

    [Fact]
    public void Passes_when_close_enough_and_nothing_fits()
    {
        var m = TestData.NewMatch();
        m.SetTable(0, Rank.King, Rank.Seven); // 17
        SetHand(m, 0, Rank.King, Rank.Queen);

        Assert.IsType<PassCommand>(NewBot(m, 0, "spyglass").Choose(m.ViewFor(0)));
    }

    [Fact]
    public void Draws_when_far_from_the_target()
    {
        var m = TestData.NewMatch();
        m.SetTable(0, Rank.Five);
        SetHand(m, 0);

        Assert.IsType<DrawCommand>(NewBot(m, 0, "spyglass").Choose(m.ViewFor(0)));
    }

    [Fact]
    public void Discards_a_high_card_when_the_hand_is_full_of_busting_cards()
    {
        var m = TestData.NewMatch();
        m.SetTable(0, Rank.King, Rank.Six); // 16, still wants more
        SetHand(m, 0, Rank.Nine, Rank.King, Rank.Queen, Rank.Jack);

        var command = Assert.IsType<DiscardCommand>(NewBot(m, 0, "spyglass", skillPercent: 0).Choose(m.ViewFor(0)));
        Assert.Equal(10, m.State.Players[0].Hand.Single(c => c.Id == command.Card).BaseValues.Min());
    }

    [Fact]
    public void Waits_for_a_reaction_before_the_first_action_of_a_round()
    {
        var m = TestData.NewMatch();
        var bot = NewBot(m, 0, "spyglass");

        Assert.Null(bot.Decide(m.ViewFor(0)));
        m.Idle(10); // 0.5 s, below the minimum reaction of 0.8 s
        Assert.Null(bot.Decide(m.ViewFor(0)));
        m.Idle(30);
        Assert.NotNull(bot.Decide(m.ViewFor(0)));
    }

    [Fact]
    public void Peeks_when_the_opponent_has_hidden_cards()
    {
        var m = TestData.NewMatch();
        m.SetTable(1, Rank.King);

        var command = NewBot(m, 0, "spyglass", skillPercent: 100).Choose(m.ViewFor(0));

        Assert.Equal(new UseSkillCommand("peek"), command);
    }

    [Fact]
    public void Does_not_peek_at_a_passed_opponent()
    {
        var m = TestData.NewMatch();
        m.SetTable(1, Rank.King);
        m.Do(1, new PassCommand());

        Assert.IsNotType<UseSkillCommand>(NewBot(m, 0, "spyglass", skillPercent: 100).Choose(m.ViewFor(0)));
    }

    [Fact]
    public void Diamond_bot_merges_to_free_a_full_hand()
    {
        var m = TestData.NewMatch("diamond");
        m.SetTable(0, Rank.King, Rank.Six);
        SetHand(m, 0, Suit.Diamonds, Rank.King, Rank.Queen, Rank.Jack, Rank.Ten);

        var command = Assert.IsType<UseSkillCommand>(NewBot(m, 0, "diamond", skillPercent: 100).Choose(m.ViewFor(0)));

        Assert.Equal("merge", command.SkillId);
        Assert.Equal(2, command.Cards.Count);
    }

    [Fact]
    public void Mistakes_never_pass_far_below_the_target()
    {
        var m = TestData.NewMatch();
        m.SetTable(0, Rank.Two);
        SetHand(m, 0);
        var clumsy = new Bot(new BotDefinition { Id = "clumsy", Name = "Clumsy", Knight = "spyglass", MistakePercent = 100 },
            m.State.Players[0].Knight, seed: 3);

        for (var i = 0; i < 200; i++)
        {
            var view = m.ViewFor(0) with { Round = i + 2 }; // new round each time: resets the reaction wait
            clumsy.Decide(view);
            Assert.IsNotType<PassCommand>(clumsy.Decide(view with { Tick = view.Tick + 1000 }));
        }
    }

    [Fact]
    public void A_bot_must_play_its_own_knight() =>
        Assert.Throws<ArgumentException>(() => new Bot(TestData.Bot("goblin"), TestData.Knight("ace"), 1));
}

public class BotGameTests
{
    const int TickCap = 200_000;

    /// <summary>Two bots on the default (real) rules.</summary>
    static (Match Match, int Rejected, int Sent) PlayBotGame(string bot0, string bot1, ulong seed)
    {
        var m = TestData.NewMatch(TestData.Bot(bot0).Knight, TestData.Bot(bot1).Knight, seed, TestData.DefaultRules);
        var bots = new[]
        {
            new Bot(TestData.Bot(bot0), m.State.Players[0].Knight, seed * 2 + 1),
            new Bot(TestData.Bot(bot1), m.State.Players[1].Knight, seed * 2 + 2),
        };
        var (rejected, sent) = (0, 0);
        var commands = new List<PlayerCommand>();
        while (!m.IsFinished && m.State.Tick < TickCap)
        {
            commands.Clear();
            for (var i = 0; i < 2; i++)
                if (bots[i].Decide(m.ViewFor(i)) is { } command)
                    commands.Add(new PlayerCommand(i, command));
            var step = m.Step(commands);
            sent += step.Commands.Count;
            rejected += step.Commands.Count(c => !c.Accepted);
        }
        return (m, rejected, sent);
    }

    [Theory]
    [InlineData("spyglass")]
    [InlineData("diamond")]
    [InlineData("ace")]
    public void Knight_bots_beat_the_goblin(string knightBot)
    {
        var wins = 0;
        for (ulong seed = 1; seed <= 10; seed++)
        {
            var (m, _, _) = PlayBotGame(knightBot, "goblin", seed);
            Assert.True(m.IsFinished);
            if (m.State.Result!.Winner == 0) wins++;
        }

        Assert.True(wins >= 9, $"{knightBot} won only {wins}/10 against the goblin");
    }

    [Theory]
    [InlineData("spyglass", "diamond", 3UL)]
    [InlineData("ace", "spyglass", 4UL)]
    [InlineData("diamond", "ace", 5UL)]
    public void Knight_bot_games_finish_with_few_rejections_and_replay_exactly(string bot0, string bot1, ulong seed)
    {
        var (m, rejected, sent) = PlayBotGame(bot0, bot1, seed);

        Assert.True(m.IsFinished);
        Assert.NotEqual(MatchEndReason.MaxRounds, m.State.Result!.Reason);
        Assert.True(sent >= 4, $"bots sent only {sent} commands");
        Assert.True(rejected * 5 < sent, $"{rejected} of {sent} commands rejected");
        Assert.Equal(m.ComputeHash(), MatchReplayer.Replay(m.Log).ComputeHash());
    }
}

public class LocalMatchTests
{
    static LocalMatch NewLocal(ulong seed = 7, string bot = "goblin") =>
        new(new MatchSetup(seed, TestData.DefaultRules, [TestData.Knight("spyglass"), TestData.Character(TestData.Bot(bot).Knight)]),
            playerIndex: 0, TestData.Bot(bot));

    [Fact]
    public void First_advance_gives_the_initial_view_and_then_only_changes()
    {
        var local = NewLocal();

        var first = local.Advance(TimeSpan.Zero);
        Assert.Equal(2, first.View!.You.Hand.Count);
        Assert.True(local.Advance(TimeSpan.Zero).IsEmpty);

        local.Submit(new DrawCommand());
        Assert.Equal(3, local.Advance(TimeSpan.FromMilliseconds(50)).View!.You.Hand.Count);
    }

    [Fact]
    public void The_bot_plays_while_time_passes()
    {
        var local = NewLocal(bot: "ace");

        local.Advance(TimeSpan.FromSeconds(30));

        Assert.Contains(local.Match.Log.Commands, c => c.Command.Player == local.BotIndex);
    }

    [Fact]
    public void Only_the_players_rejections_are_reported()
    {
        var local = NewLocal();
        local.Advance(TimeSpan.Zero);

        local.Submit(new PlayCommand(new CardId(9999)));
        var update = local.Advance(TimeSpan.FromMilliseconds(50));

        var rejection = Assert.Single(update.Rejections);
        Assert.Equal(local.PlayerIndex, rejection.Command.Player);
    }

    [Fact]
    public void Forfeit_finishes_once()
    {
        var local = NewLocal();
        local.Advance(TimeSpan.Zero);

        local.Submit(new ForfeitCommand());
        Assert.True(local.Advance(TimeSpan.FromMilliseconds(50)).JustFinished);
        Assert.Equal(local.BotIndex, local.Match.State.Result!.Winner);
        Assert.True(local.Advance(TimeSpan.FromSeconds(1)).IsEmpty);
    }

    [Fact]
    public void Same_setup_and_inputs_give_the_same_match_and_a_replayable_log()
    {
        static LocalMatch Run()
        {
            var local = NewLocal(seed: 11, bot: "diamond");
            local.Advance(TimeSpan.FromSeconds(2));
            local.Submit(new DrawCommand());
            local.Advance(TimeSpan.FromSeconds(40));
            local.Submit(new PassCommand());
            local.Advance(TimeSpan.FromSeconds(90));
            return local;
        }

        var a = Run();
        var b = Run();

        Assert.Equal(a.Match.ComputeHash(), b.Match.ComputeHash());
        var replay = MatchReplayer.Replay(MatchLogSerializer.Deserialize(MatchLogSerializer.Serialize(a.Match.Log)));
        Assert.Equal(a.Match.ComputeHash(), replay.ComputeHash());
    }
}
