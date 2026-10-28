using BlackKnights.Domain.Ranking;
using BlackKnights.Core;

namespace BlackKnights.Server.Tests;

public class Glicko2Tests
{
    [Fact]
    public void Matches_the_worked_example_from_the_glicko2_paper()
    {
        var player = new Glicko2Rating(1500, 200, 0.06);
        var updated = Glicko2.Update(player,
        [
            (new Glicko2Rating(1400, 30, 0.06), 1),
            (new Glicko2Rating(1550, 100, 0.06), 0),
            (new Glicko2Rating(1700, 300, 0.06), 0),
        ]);

        Assert.Equal(1464.06, updated.Rating, 0.01);
        Assert.Equal(151.52, updated.Deviation, 0.01);
        Assert.Equal(0.05999, updated.Volatility, 0.00001);
    }

    [Fact]
    public void Winner_gains_and_loser_loses_between_equal_new_players()
    {
        var (winner, loser) = Glicko2.UpdatePair(Glicko2Rating.Default, Glicko2Rating.Default, scoreA: 1);

        Assert.True(winner.Rating > 1500);
        Assert.True(loser.Rating < 1500);
        Assert.Equal(winner.Rating - 1500, 1500 - loser.Rating, 0.0001);
        Assert.True(winner.Deviation < 350);
    }

    [Fact]
    public void Beating_a_stronger_player_gains_more()
    {
        var weak = new Glicko2Rating(1400, 80, 0.06);
        var strong = new Glicko2Rating(1700, 80, 0.06);

        var upset = Glicko2.UpdatePair(weak, strong, 1).A.Rating - weak.Rating;
        var expected = Glicko2.UpdatePair(strong, weak, 1).A.Rating - strong.Rating;

        Assert.True(upset > expected);
    }

    [Fact]
    public void New_players_display_a_conservative_rating() =>
        Assert.Equal(800, Glicko2.DisplayRating(Glicko2Rating.Default));
}

public class RankTableTests
{
    [Theory]
    [InlineData(0, RankTier.Copper)]
    [InlineData(999, RankTier.Copper)]
    [InlineData(1000, RankTier.Bronze)]
    [InlineData(1399, RankTier.Silver)]
    [InlineData(1400, RankTier.Iron)]
    [InlineData(1650, RankTier.Steel)]
    [InlineData(2400, RankTier.Black)]
    public void Default_thresholds(int rating, RankTier expected) =>
        Assert.Equal(expected, new RankTable().TierFor(rating));

    [Fact]
    public void Thresholds_can_be_overridden()
    {
        var table = new RankTable(new Dictionary<RankTier, int> { [RankTier.Black] = 2000 });

        Assert.Equal(RankTier.Steel, table.TierFor(1900));
        Assert.Equal(RankTier.Black, table.TierFor(2000));
    }

    [Fact]
    public void Thresholds_must_increase() =>
        Assert.Throws<ArgumentException>(() => new RankTable(new Dictionary<RankTier, int> { [RankTier.Iron] = 900 }));
}
