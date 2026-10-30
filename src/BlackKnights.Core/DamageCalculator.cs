using BlackKnights.Core.Content;

namespace BlackKnights.Core;

internal readonly record struct DamageStats(int DealtPercent, int TakenPercent, int OvershootPercent)
{
    public static readonly DamageStats Neutral = new(100, 100, 100);

    public static DamageStats From(KnightDefinition knight) =>
        new(knight.DamageDealtPercent, knight.DamageTakenPercent, knight.OvershootDamagePercent);
}

internal static class DamageCalculator
{
    /// <summary>
    /// Round damage for both players. Overshoot hurts its owner (double when only they bust,
    /// single when both bust) but shields from the comparison damage; the non-busting
    /// player takes the difference of totals.
    /// </summary>
    public static (int A, int B) Compute(int sumA, int sumB, int target, DamageStats a, DamageStats b)
    {
        var bustA = sumA > target;
        var bustB = sumB > target;
        int comparisonToA = 0, comparisonToB = 0, overshootA = 0, overshootB = 0;

        if (!bustA && !bustB)
        {
            if (sumA < sumB) comparisonToA = sumB - sumA;
            else if (sumB < sumA) comparisonToB = sumA - sumB;
        }
        else if (bustA && bustB)
        {
            overshootA = sumA - target;
            overshootB = sumB - target;
        }
        else if (bustA)
        {
            overshootA = 2 * (sumA - target);
            comparisonToB = sumA - sumB;
        }
        else
        {
            overshootB = 2 * (sumB - target);
            comparisonToA = sumB - sumA;
        }

        var damageA = Scale(comparisonToA, b.DealtPercent, a.TakenPercent) + Scale(overshootA, a.OvershootPercent, a.TakenPercent);
        var damageB = Scale(comparisonToB, a.DealtPercent, b.TakenPercent) + Scale(overshootB, b.OvershootPercent, b.TakenPercent);
        return (damageA, damageB);
    }

    static int Scale(int raw, int percent1, int percent2) => (int)((long)raw * percent1 * percent2 / 10_000);
}
