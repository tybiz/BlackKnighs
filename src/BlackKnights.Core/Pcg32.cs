namespace BlackKnights.Core;

/// <summary>
/// PCG32 (XSH-RR). Deterministic across platforms and runtimes, unlike <see cref="System.Random"/>.
/// All match randomness goes through the single instance held by <see cref="MatchState"/>.
/// </summary>
internal sealed class Pcg32
{
    const ulong Multiplier = 6364136223846793005UL;

    ulong _state;

    public Pcg32(ulong seed, ulong stream = 0xDA3E39CB94B95BDBUL)
    {
        Increment = (stream << 1) | 1UL;
        _state = 0;
        NextUInt();
        _state += seed;
        NextUInt();
    }

    public ulong State => _state;
    public ulong Increment { get; }

    public uint NextUInt()
    {
        var old = _state;
        _state = unchecked(old * Multiplier + Increment);
        var xorShifted = (uint)(((old >> 18) ^ old) >> 27);
        var rot = (int)(old >> 59);
        return (xorShifted >> rot) | (xorShifted << (-rot & 31));
    }

    /// <summary>Unbiased integer in [0, maxExclusive).</summary>
    public int NextInt(int maxExclusive)
    {
        if (maxExclusive <= 0) throw new ArgumentOutOfRangeException(nameof(maxExclusive));
        var bound = (uint)maxExclusive;
        var threshold = unchecked(0u - bound) % bound;
        while (true)
        {
            var r = NextUInt();
            if (r >= threshold) return (int)(r % bound);
        }
    }

    /// <summary>Fisher–Yates shuffle.</summary>
    public void Shuffle<T>(IList<T> list)
    {
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = NextInt(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
