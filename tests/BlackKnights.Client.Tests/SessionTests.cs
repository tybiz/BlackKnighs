using BlackKnights.Client.Sessions;
using BlackKnights.Core;
using BlackKnights.Core.Cards;
using BlackKnights.Core.Content;

namespace BlackKnights.Client.Tests;

internal static class TestContent
{
    public static readonly ContentCatalog Catalog =
        ContentCatalog.Load(new DirectoryContentSource(Path.Combine(AppContext.BaseDirectory, "content")));
}

/// <summary>Collects everything a session raises, like a presentation layer would.</summary>
internal sealed class Recorder
{
    public List<MatchView> Views { get; } = [];
    public List<MatchEvent> Events { get; } = [];
    public List<(Command Command, RejectionReason Reason)> Rejections { get; } = [];
    public List<SessionResult> Ended { get; } = [];

    public Recorder(IGameSession session)
    {
        session.ViewChanged += Views.Add;
        session.EventsReceived += Events.AddRange;
        session.CommandRejected += (c, r) => Rejections.Add((c, r));
        session.Ended += Ended.Add;
    }
}

public class LocalSessionTests
{
    static LocalSession NewSession(string bot = "goblin") =>
        new(TestContent.Catalog, "spyglass", bot, playerName: "Tester", seed: 5);

    [Fact]
    public void Players_come_from_the_knight_and_the_bot()
    {
        var session = NewSession();

        Assert.Equal(SessionKind.Local, session.Kind);
        Assert.Equal(["Tester", "Goblin"], session.Players.Select(p => p.Name));
        Assert.Equal(["spyglass", "goblin"], session.Players.Select(p => p.KnightId));
        Assert.Null(session.View);
    }

    [Fact]
    public void Events_are_raised_only_inside_update()
    {
        var session = NewSession();
        var recorder = new Recorder(session);

        session.Send(new DrawCommand());
        Assert.Empty(recorder.Views);

        session.Update(TimeSpan.Zero);
        Assert.Equal(3, Assert.Single(recorder.Views).You.Hand.Count);
        Assert.Same(recorder.Views[^1], session.View);
    }

    [Fact]
    public void Rejected_commands_are_reported()
    {
        var session = NewSession();
        var recorder = new Recorder(session);
        session.Update(TimeSpan.Zero);

        session.Send(new PlayCommand(new CardId(9999)));
        session.Update(TimeSpan.FromMilliseconds(50));

        Assert.Equal(RejectionReason.CardNotInHand, Assert.Single(recorder.Rejections).Reason);
    }

    [Fact]
    public void Forfeit_ends_with_a_loss_and_stops_commands()
    {
        var session = NewSession();
        var recorder = new Recorder(session);
        session.Update(TimeSpan.Zero);

        session.Send(new ForfeitCommand());
        session.Update(TimeSpan.FromMilliseconds(50));

        var result = Assert.Single(recorder.Ended);
        Assert.Equal(MatchOutcome.Loss, result.Outcome);
        Assert.Equal(MatchEndReason.Forfeit, result.Result.Reason);
        Assert.True(session.IsFinished);
        Assert.False(session.CanSendCommands);
        Assert.Contains(recorder.Events, e => e is MatchEnded);
    }

    [Fact]
    public void Pause_freezes_the_match_and_the_clock()
    {
        var session = NewSession(bot: "ace");
        session.Update(TimeSpan.Zero);
        var roundEnd = session.View!.PhaseEndTick;
        var left = session.SecondsUntil(roundEnd);

        session.IsPaused = true;
        session.Update(TimeSpan.FromSeconds(10));
        Assert.Equal(left, session.SecondsUntil(roundEnd));
        Assert.DoesNotContain(session.Log.Commands, c => c.Command.Player == 1);

        session.IsPaused = false;
        session.Update(TimeSpan.FromSeconds(0.5));
        Assert.Equal(left - 0.5, session.SecondsUntil(roundEnd), 0.06);
    }

    [Fact]
    public void Same_seed_and_inputs_give_the_same_match()
    {
        static string Play()
        {
            var session = NewSession(bot: "diamond");
            for (var i = 0; i < 600; i++)
            {
                if (i == 40) session.Send(new DrawCommand());
                session.Update(TimeSpan.FromMilliseconds(100));
            }
            return MatchLogSerializer.Serialize(session.Log);
        }

        Assert.Equal(Play(), Play());
    }
}

public class ReplaySessionTests
{
    /// <summary>A finished local match: the player draws, then stays idle until the bot wins or the player forfeits.</summary>
    static (MatchLog Log, SessionResult Result) FinishedMatch()
    {
        var local = new LocalSession(TestContent.Catalog, "ace", "spyglass", seed: 21);
        local.Update(TimeSpan.Zero);
        local.Send(new DrawCommand());
        for (var i = 0; i < 400 && !local.IsFinished; i++)
            local.Update(TimeSpan.FromSeconds(1));
        if (!local.IsFinished)
        {
            local.Send(new ForfeitCommand());
            local.Update(TimeSpan.FromSeconds(401));
        }
        return (MatchLogSerializer.Deserialize(MatchLogSerializer.Serialize(local.Log)), local.Result!);
    }

    [Fact]
    public void Plays_to_the_same_result()
    {
        var (log, original) = FinishedMatch();
        var replay = new ReplaySession(log);
        var recorder = new Recorder(replay);

        replay.Update(TimeSpan.Zero);
        replay.Update(TimeSpan.FromHours(1));

        Assert.Equal(original.Result, Assert.Single(recorder.Ended).Result);
        Assert.Equal(log.EndTick, replay.Tick);
        Assert.Contains(recorder.Events, e => e is RoundResolved);
    }

    [Fact]
    public void Speed_scales_playback()
    {
        var (log, _) = FinishedMatch();
        var replay = new ReplaySession(log) { Speed = 4 };
        replay.Update(TimeSpan.Zero);

        replay.Update(TimeSpan.FromSeconds(1));

        Assert.Equal(4 * log.Setup.Rules.TickRate + 1, replay.Tick);
    }

    [Fact]
    public void Seeking_back_and_forth_matches_a_straight_playback()
    {
        var (log, _) = FinishedMatch();
        var straight = new ReplaySession(log);
        straight.Update(TimeSpan.Zero);
        straight.Seek(300);

        var jumping = new ReplaySession(log);
        jumping.Update(TimeSpan.Zero);
        jumping.Update(TimeSpan.FromHours(1));
        Assert.True(jumping.IsFinished);
        jumping.Seek(300);

        Assert.False(jumping.IsFinished);
        Assert.Equal(300, jumping.Tick);
        Assert.Equal(straight.View!.You.Hand.Select(c => c.Id), jumping.View!.You.Hand.Select(c => c.Id));
        Assert.Equal(straight.View.Opponent.Hp, jumping.View.Opponent.Hp);
    }

    [Fact]
    public void Perspective_switches_whose_hand_is_shown()
    {
        var (log, _) = FinishedMatch();
        var replay = new ReplaySession(log);
        replay.Update(TimeSpan.Zero);
        var first = replay.View!;

        replay.Perspective = 1;

        Assert.Equal(1, replay.View!.You.Index);
        Assert.NotEqual(first.You.Hand.Select(c => c.Id), replay.View.You.Hand.Select(c => c.Id));
    }

    [Fact]
    public void Replays_are_read_only()
    {
        var (log, _) = FinishedMatch();
        var replay = new ReplaySession(log);

        Assert.False(replay.CanSendCommands);
        Assert.Throws<InvalidOperationException>(() => replay.Send(new DrawCommand()));
    }

    [Fact]
    public void Replay_json_loads_with_names()
    {
        var (log, _) = FinishedMatch();

        var replay = ReplaySession.FromJson(MatchLogSerializer.SerializeToUtf8Bytes(log), ["Alice", "Bob"]);

        Assert.Equal(["Alice", "Bob"], replay.Players.Select(p => p.Name));
    }
}
