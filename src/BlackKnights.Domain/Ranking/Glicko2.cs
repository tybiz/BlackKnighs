namespace BlackKnights.Domain.Ranking;

/// <summary>Glicko-2 rating on the public scale (1500 / 350 / 0.06 for a new player).</summary>
public readonly record struct Glicko2Rating(double Rating, double Deviation, double Volatility)
{
    public static Glicko2Rating Default => new(Glicko2.DefaultRating, Glicko2.DefaultDeviation, Glicko2.DefaultVolatility);
}

/// <summary>
/// Glicko-2 as described by Glickman ("Example of the Glicko-2 system", 2012). Every ranked match
/// is treated as its own rating period.
/// </summary>
public static class Glicko2
{
    public const double DefaultRating = 1500;
    public const double DefaultDeviation = 350;
    public const double DefaultVolatility = 0.06;

    /// <summary>System constant: how much volatility may change. Glickman suggests 0.3–1.2.</summary>
    public const double DefaultTau = 0.5;

    const double Scale = 173.7178;
    const double ConvergenceTolerance = 0.000001;

    /// <summary>Conservative rating shown to players: rating minus two deviations, never negative.</summary>
    public static int DisplayRating(Glicko2Rating rating) =>
        (int)Math.Max(0, Math.Round(rating.Rating - 2 * rating.Deviation));

    /// <summary>Updates both players after one match. <paramref name="scoreA"/> is 1 (A won), 0.5 or 0.</summary>
    public static (Glicko2Rating A, Glicko2Rating B) UpdatePair(Glicko2Rating a, Glicko2Rating b, double scoreA, double tau = DefaultTau) =>
        (Update(a, [(b, scoreA)], tau), Update(b, [(a, 1 - scoreA)], tau));

    public static Glicko2Rating Update(Glicko2Rating player, IReadOnlyList<(Glicko2Rating Opponent, double Score)> results, double tau = DefaultTau)
    {
        var mu = (player.Rating - DefaultRating) / Scale;
        var phi = player.Deviation / Scale;
        var sigma = player.Volatility;

        if (results.Count == 0)
        {
            var idlePhi = Math.Sqrt(phi * phi + sigma * sigma);
            return player with { Deviation = idlePhi * Scale };
        }

        double vInverse = 0, deltaSum = 0;
        foreach (var (opponent, score) in results)
        {
            var muJ = (opponent.Rating - DefaultRating) / Scale;
            var g = G(opponent.Deviation / Scale);
            var e = E(mu, muJ, g);
            vInverse += g * g * e * (1 - e);
            deltaSum += g * (score - e);
        }
        var v = 1 / vInverse;
        var delta = v * deltaSum;

        var newSigma = NewVolatility(phi, sigma, v, delta, tau);
        var phiStar = Math.Sqrt(phi * phi + newSigma * newSigma);
        var newPhi = 1 / Math.Sqrt(1 / (phiStar * phiStar) + 1 / v);
        var newMu = mu + newPhi * newPhi * deltaSum;

        return new Glicko2Rating(newMu * Scale + DefaultRating, newPhi * Scale, newSigma);
    }

    static double G(double phi) => 1 / Math.Sqrt(1 + 3 * phi * phi / (Math.PI * Math.PI));

    static double E(double mu, double muJ, double g) => 1 / (1 + Math.Exp(-g * (mu - muJ)));

    /// <summary>Step 5: Illinois algorithm for the new volatility.</summary>
    static double NewVolatility(double phi, double sigma, double v, double delta, double tau)
    {
        var a = Math.Log(sigma * sigma);
        double F(double x)
        {
            var ex = Math.Exp(x);
            var denominator = phi * phi + v + ex;
            return ex * (delta * delta - phi * phi - v - ex) / (2 * denominator * denominator) - (x - a) / (tau * tau);
        }

        var lower = a;
        double upper;
        if (delta * delta > phi * phi + v)
        {
            upper = Math.Log(delta * delta - phi * phi - v);
        }
        else
        {
            var k = 1;
            while (F(a - k * tau) < 0) k++;
            upper = a - k * tau;
        }

        var fLower = F(lower);
        var fUpper = F(upper);
        while (Math.Abs(upper - lower) > ConvergenceTolerance)
        {
            var c = lower + (lower - upper) * fLower / (fUpper - fLower);
            var fC = F(c);
            if (fC * fUpper <= 0)
            {
                lower = upper;
                fLower = fUpper;
            }
            else
            {
                fLower /= 2;
            }
            upper = c;
            fUpper = fC;
        }

        return Math.Exp(lower / 2);
    }
}
