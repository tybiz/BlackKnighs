namespace BlackKnights.Core.Tests;

public class DeterminismTests
{
    const int TickCap = 200_000;

    [Theory]
    [InlineData(1UL, 100UL, "spyglass", "spyglass")]
    [InlineData(2UL, 200UL, "spyglass", "diamond")]
    [InlineData(3UL, 300UL, "ace", "diamond")]
    [InlineData(4UL, 400UL, "diamond", "diamond")]
    [InlineData(5UL, 500UL, "ace", "spyglass")]
    public void Seed_and_log_reproduce_the_same_hash(ulong seed, ulong botSeed, string knight0, string knight1)
    {
        var original = PlayRandomGame(seed, botSeed, knight0, knight1, checkpointEvery: 250, out var checkpoints);
        Assert.True(original.IsFinished, "random game should finish");

        var replay = MatchReplayer.Replay(original.Log);

        Assert.Equal(original.ComputeHash(), replay.ComputeHash());
        Assert.Equal(original.State.Result, replay.State.Result);
        foreach (var (tick, hash) in checkpoints)
            Assert.Equal(hash, MatchReplayer.Replay(original.Log, untilTick: tick).ComputeHash());
    }

    [Fact]
    public void Same_inputs_twice_give_identical_games()
    {
        var a = PlayRandomGame(7, 70, "spyglass", "diamond", checkpointEvery: 0, out _);
        var b = PlayRandomGame(7, 70, "spyglass", "diamond", checkpointEvery: 0, out _);

        Assert.Equal(a.ComputeHash(), b.ComputeHash());
        Assert.Equal(a.Log.Commands, b.Log.Commands);
    }

    [Fact]
    public void Different_seed_gives_different_hash()
    {
        Assert.NotEqual(TestData.NewMatch(seed: 1).ComputeHash(), TestData.NewMatch(seed: 2).ComputeHash());
    }

    [Fact]
    public void Hash_changes_when_state_changes()
    {
        var m = TestData.NewMatch();
        var before = m.ComputeHash();

        m.Do(0, new DrawCommand());

        Assert.NotEqual(before, m.ComputeHash());
    }

    /// <summary>Plays a whole match with a random bot driven by its own RNG, so the log is the only link.</summary>
    internal static Match PlayRandomGame(ulong seed, ulong botSeed, string knight0, string knight1, int checkpointEvery, out List<(int Tick, string Hash)> checkpoints)
    {
        var match = TestData.NewMatch(knight0, knight1, seed);
        var bot = new Pcg32(botSeed);
        var commands = new List<PlayerCommand>();
        checkpoints = [];

        while (!match.IsFinished && match.State.Tick < TickCap)
        {
            if (checkpointEvery > 0 && match.State.Tick % checkpointEvery == 0)
                checkpoints.Add((match.State.Tick, match.ComputeHash()));

            commands.Clear();
            for (var player = 0; player < 2; player++)
                if (bot.NextInt(8) == 0)
                    commands.Add(new PlayerCommand(player, RandomCommand(match.ViewFor(player), bot)));
            match.Step(commands);
        }
        return match;
    }

    static Command RandomCommand(MatchView view, Pcg32 bot)
    {
        var hand = view.You.Hand;
        CardView RandomCard() => hand[bot.NextInt(hand.Count)];

        switch (bot.NextInt(10))
        {
            case 0:
                return new PassCommand();
            case 1 or 2:
                return new DrawCommand();
            case 3 when hand.Count > 0:
                return new DiscardCommand(RandomCard().Id);
            case >= 4 and <= 7 when hand.Count > 0:
                return new PlayCommand(RandomCard().Id);
            case >= 8 when view.You.Skills.Count > 0:
                var skill = view.You.Skills[0].Id;
                if (hand.Count < 2) return new UseSkillCommand(skill);
                var first = bot.NextInt(hand.Count);
                var second = (first + 1 + bot.NextInt(hand.Count - 1)) % hand.Count;
                return new UseSkillCommand(skill, [hand[first].Id, hand[second].Id]);
            default:
                return new DrawCommand();
        }
    }
}
