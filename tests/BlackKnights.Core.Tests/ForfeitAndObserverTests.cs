using BlackKnights.Core.Cards;

namespace BlackKnights.Core.Tests;

public class ForfeitTests
{
    [Fact]
    public void Forfeit_ends_the_match_for_the_opponent()
    {
        var m = TestData.NewMatch();

        var step = m.Do(new PlayerCommand(0, new ForfeitCommand()));

        Assert.Equal(new MatchResult(1, MatchEndReason.Forfeit), m.State.Result);
        Assert.Single(step.Events.OfType<MatchEnded>());
    }

    [Fact]
    public void Forfeit_is_accepted_after_passing_and_during_intermission()
    {
        var m = TestData.NewMatch();
        m.Do(1, new PassCommand());

        Assert.Null(m.Do(1, new ForfeitCommand()));
        Assert.Equal(0, m.State.Result!.Winner);

        var m2 = TestData.NewMatch();
        m2.Do(new PlayerCommand(0, new PassCommand()), new PlayerCommand(1, new PassCommand()));
        Assert.Equal(MatchPhase.Intermission, m2.State.Phase);
        Assert.Null(m2.Do(0, new ForfeitCommand()));
        Assert.Equal(1, m2.State.Result!.Winner);
    }

    [Fact]
    public void Both_forfeiting_in_the_same_tick_is_a_draw()
    {
        var m = TestData.NewMatch();

        m.Do(new PlayerCommand(0, new ForfeitCommand()), new PlayerCommand(1, new ForfeitCommand()));

        Assert.Equal(new MatchResult(null, MatchEndReason.Forfeit), m.State.Result);
    }

    [Fact]
    public void Forfeit_wins_over_round_resolution_in_the_same_tick()
    {
        var m = TestData.NewMatch();
        m.SetTable(0, Rank.King, Rank.Queen); // 20 vs 0 would hurt player 1

        m.Do(new PlayerCommand(0, new PassCommand()), new PlayerCommand(1, new PassCommand()), new PlayerCommand(0, new ForfeitCommand()));

        Assert.Equal(new MatchResult(1, MatchEndReason.Forfeit), m.State.Result);
        Assert.Equal(m.State.Players[1].Knight.MaxHp, m.State.Players[1].Hp);
    }

    [Fact]
    public void Commands_after_the_end_are_rejected_as_finished()
    {
        var m = TestData.NewMatch();
        m.Do(0, new ForfeitCommand());

        Assert.Equal(RejectionReason.MatchFinished, m.Do(1, new ForfeitCommand()));
        Assert.Equal(1, m.State.Result!.Winner);
    }
}

public class ObserverViewTests
{
    [Fact]
    public void Observer_sees_public_info_of_both_players_only()
    {
        var m = TestData.NewMatch();
        m.SetTable(1, Rank.King);
        m.Do(0, new UseSkillCommand("peek"));

        var view = m.ViewForObserver();

        Assert.Equal(2, view.Players.Count);
        Assert.All(view.Players, p => Assert.Equal(2, p.HandCount));
        Assert.Equal(1, view.Players[1].TableCount);
        Assert.Empty(view.Players[1].RevealedTable); // revealed to player 0 only
        Assert.Single(m.ViewFor(0).Opponent.RevealedTable);
    }
}
