namespace BlackKnights.Core.Tests;

public class DamageCalculatorTests
{
    [Theory]
    [InlineData(18, 20, 2, 0)]
    [InlineData(20, 18, 0, 2)]
    [InlineData(21, 21, 0, 0)]
    [InlineData(0, 0, 0, 0)]
    [InlineData(23, 21, 4, 2)]
    [InlineData(23, 18, 4, 5)]
    [InlineData(23, 25, 2, 4)]
    [InlineData(25, 18, 8, 7)]
    [InlineData(22, 21, 2, 1)]
    [InlineData(23, 23, 2, 2)]
    [InlineData(22, 0, 2, 22)]
    [InlineData(18, 23, 5, 4)]
    public void Damage_matches_agreed_table(int sumA, int sumB, int expectedA, int expectedB)
    {
        var (a, b) = DamageCalculator.Compute(sumA, sumB, 21, DamageStats.Neutral, DamageStats.Neutral);

        Assert.Equal((expectedA, expectedB), (a, b));
    }

    [Fact]
    public void Dealt_percent_scales_comparison_damage_rounding_down()
    {
        var attacker = DamageStats.Neutral with { DealtPercent = 75 };

        var (_, b) = DamageCalculator.Compute(20, 17, 21, attacker, DamageStats.Neutral);

        Assert.Equal(2, b); // 3 * 0.75 = 2.25
    }

    [Fact]
    public void Taken_percent_scales_incoming_damage()
    {
        var defender = DamageStats.Neutral with { TakenPercent = 75 };

        var (_, b) = DamageCalculator.Compute(20, 16, 21, DamageStats.Neutral, defender);

        Assert.Equal(3, b);
    }

    [Fact]
    public void Overshoot_percent_scales_only_own_overshoot()
    {
        var buster = DamageStats.Neutral with { OvershootPercent = 50 };

        var (a, b) = DamageCalculator.Compute(23, 21, 21, buster, DamageStats.Neutral);

        Assert.Equal((2, 2), (a, b));
    }
}
