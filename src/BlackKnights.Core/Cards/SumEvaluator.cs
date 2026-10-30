namespace BlackKnights.Core.Cards;

internal static class SumEvaluator
{
    /// <summary>
    /// Picks the best total from cards that may each have several values:
    /// the highest total not above <paramref name="target"/>, otherwise the smallest bust.
    /// </summary>
    public static int Best(IEnumerable<IReadOnlyList<int>> cardValues, int target)
    {
        var sums = new SortedSet<int> { 0 };
        foreach (var values in cardValues)
        {
            var next = new SortedSet<int>();
            foreach (var sum in sums)
                foreach (var value in values)
                    next.Add(sum + value);
            sums = next;
        }

        int? best = null;
        foreach (var sum in sums)
        {
            if (sum > target) break;
            best = sum;
        }
        return best ?? sums.Min;
    }
}
