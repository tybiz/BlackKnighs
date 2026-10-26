using BlackKnights.Core.Cards;

namespace BlackKnights.Core.Tests;

public class SumEvaluatorTests
{
    static readonly int[] Ace = [1, 11];
    static readonly int[] KnightAce = [1, 2, 10, 11];

    static int Best(params int[][] cards) => SumEvaluator.Best(cards, 21);

    [Fact] public void Empty_table_is_zero() => Assert.Equal(0, Best());
    [Fact] public void Blackjack() => Assert.Equal(21, Best(Ace, [10]));
    [Fact] public void Two_aces_count_as_12() => Assert.Equal(12, Best(Ace, Ace));
    [Fact] public void Aces_adapt_to_avoid_bust() => Assert.Equal(21, Best(Ace, Ace, [9]));
    [Fact] public void Bust_returns_smallest_overshoot() => Assert.Equal(25, Best([10], [10], [5]));
    [Fact] public void Bust_with_ace_uses_low_value() => Assert.Equal(22, Best([10], [10], Ace, Ace));
    [Fact] public void Ace_knight_ace_can_be_two() => Assert.Equal(20, Best(KnightAce, [8], [10]));
}

public class Pcg32Tests
{
    [Fact]
    public void Same_seed_gives_same_sequence()
    {
        var a = new Pcg32(42);
        var b = new Pcg32(42);

        Assert.Equal(Enumerable.Range(0, 100).Select(_ => a.NextUInt()), Enumerable.Range(0, 100).Select(_ => b.NextUInt()));
    }

    [Fact]
    public void Different_seeds_give_different_sequences()
    {
        var a = new Pcg32(1);
        var b = new Pcg32(2);

        Assert.NotEqual(Enumerable.Range(0, 10).Select(_ => a.NextUInt()), Enumerable.Range(0, 10).Select(_ => b.NextUInt()));
    }

    [Fact]
    public void NextInt_stays_in_range_and_hits_every_value()
    {
        var rng = new Pcg32(7);
        var seen = new HashSet<int>();
        for (var i = 0; i < 1000; i++)
        {
            var v = rng.NextInt(6);
            Assert.InRange(v, 0, 5);
            seen.Add(v);
        }
        Assert.Equal(6, seen.Count);
    }

    [Fact]
    public void Shuffle_is_a_permutation()
    {
        var list = Enumerable.Range(0, 52).ToList();

        new Pcg32(3).Shuffle(list);

        Assert.Equal(Enumerable.Range(0, 52), list.Order());
        Assert.NotEqual(Enumerable.Range(0, 52), list);
    }
}
