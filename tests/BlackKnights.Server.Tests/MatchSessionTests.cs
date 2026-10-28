using BlackKnights.Application.Game;
using BlackKnights.Core;
using BlackKnights.Domain.Entities;
using BlackKnights.Domain.Ranking;

namespace BlackKnights.Server.Tests;

// Default content rules: 20 ticks/s, 25 s rounds; reconnect budget 30 s = 600 ticks.
public class MatchSessionTests
{
    static readonly DateTime Start = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    static readonly SessionPlayer Alice = new(Guid.NewGuid(), "alice", "spyglass", 800, RankTier.Copper);
    static readonly SessionPlayer Bob = new(Guid.NewGuid(), "bob", "diamond", 800, RankTier.Copper);

    static MatchSession NewSession()
    {
        var content = TestContent.Instance;
        var setup = new MatchSetup(42, content.Rules, [content.FindKnight("spyglass")!, content.FindKnight("diamond")!]);
        return new MatchSession(Guid.NewGuid(), MatchMode.Casual, [Alice, Bob], setup, Start, TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void Nothing_happens_before_the_start()
    {
        var session = NewSession();

        Assert.True(session.Advance(Start.AddSeconds(-1)).IsEmpty);
    }

    [Fact]
    public void First_advance_sends_the_initial_views()
    {
        var session = NewSession();

        var update = session.Advance(Start);

        Assert.NotNull(update.PlayerViews);
        Assert.Equal(1, update.PlayerViews![0].Tick);
        Assert.NotNull(update.ObserverView);
        Assert.True(session.Advance(Start).IsEmpty);
    }

    [Fact]
    public void Commands_are_applied_on_the_next_tick_and_only_changes_send_views()
    {
        var session = NewSession();
        session.Advance(Start);

        Assert.True(session.Submit(Alice.UserId, new DrawCommand()));
        var update = session.Advance(Start.AddMilliseconds(50));
        Assert.Equal(3, update.PlayerViews![0].You.Hand.Count);
        Assert.Equal(3, update.PlayerViews[1].Opponent.HandCount);

        Assert.True(session.Advance(Start.AddMilliseconds(100)).IsEmpty);
    }

    [Fact]
    public void Rejections_are_reported_without_views()
    {
        var session = NewSession();
        session.Advance(Start);

        session.Submit(Bob.UserId, new PlayCommand(new Core.Cards.CardId(9999)));
        var update = session.Advance(Start.AddMilliseconds(50));

        var rejection = Assert.Single(update.Rejections);
        Assert.Equal(1, rejection.Command.Player);
        Assert.Equal(RejectionReason.CardNotInHand, rejection.Rejection);
        Assert.Null(update.PlayerViews);
    }

    [Fact]
    public void Only_players_can_submit()
    {
        Assert.False(NewSession().Submit(Guid.NewGuid(), new DrawCommand()));
    }

    [Fact]
    public void Running_out_of_reconnect_time_forfeits()
    {
        var session = NewSession();
        session.SetOnline(Alice.UserId, false);

        Assert.False(session.Advance(Start.AddSeconds(29)).JustFinished);
        var update = session.Advance(Start.AddSeconds(31));

        Assert.True(update.JustFinished);
        Assert.Equal(new MatchResult(1, MatchEndReason.Forfeit), session.Result);
        Assert.True(session.Advance(Start.AddSeconds(32)).IsEmpty);
    }

    [Fact]
    public void Reconnect_time_is_a_budget_for_the_whole_match()
    {
        var session = NewSession();
        session.SetOnline(Alice.UserId, false);
        session.Advance(Start.AddSeconds(20));      // ~20 s used
        session.SetOnline(Alice.UserId, true);
        session.Advance(Start.AddSeconds(30));
        session.SetOnline(Alice.UserId, false);

        Assert.False(session.Advance(Start.AddSeconds(39)).JustFinished); // ~29 s used
        Assert.True(session.Advance(Start.AddSeconds(41)).JustFinished);
        Assert.Equal(1, session.Result!.Winner);
    }

    [Fact]
    public void Both_running_out_together_is_a_draw()
    {
        var session = NewSession();
        session.SetOnline(Alice.UserId, false);
        session.SetOnline(Bob.UserId, false);

        session.Advance(Start.AddSeconds(31));

        Assert.Equal(new MatchResult(null, MatchEndReason.Forfeit), session.Result);
    }

    [Fact]
    public void Log_replays_to_the_same_result()
    {
        var session = NewSession();
        session.Advance(Start);
        session.Submit(Bob.UserId, new ForfeitCommand());
        session.Advance(Start.AddMilliseconds(50));

        var replay = MatchReplayer.Replay(MatchLogSerializer.Deserialize(session.SerializeLog()));

        Assert.Equal(session.Result, replay.State.Result);
    }
}
