using BlackKnights.Core;
using BlackKnights.Domain.Entities.Base;
using BlackKnights.Domain.Ranking;

namespace BlackKnights.Domain.Entities;

/// <summary>Game data of a user: Glicko-2 rating and match statistics. Created on first use.</summary>
public class PlayerProfile : BaseEntity
{
    public required Guid UserId { get; init; }
    public User? User { get; private set; }

    public double Rating { get; private set; } = Glicko2.DefaultRating;
    public double RatingDeviation { get; private set; } = Glicko2.DefaultDeviation;
    public double Volatility { get; private set; } = Glicko2.DefaultVolatility;

    public int RankedWins { get; private set; }
    public int RankedLosses { get; private set; }
    public int RankedDraws { get; private set; }

    /// <summary>All finished matches, any mode.</summary>
    public int MatchesPlayed { get; private set; }

    public Glicko2Rating Glicko => new(Rating, RatingDeviation, Volatility);
    public int DisplayRating => Glicko2.DisplayRating(Glicko);

    /// <param name="newRating">New rating for ranked wins and losses; null leaves the rating unchanged.</param>
    public void RecordMatch(MatchMode mode, MatchOutcome outcome, Glicko2Rating? newRating)
    {
        MatchesPlayed++;
        if (mode == MatchMode.Ranked)
        {
            switch (outcome)
            {
                case MatchOutcome.Win: RankedWins++; break;
                case MatchOutcome.Loss: RankedLosses++; break;
                case MatchOutcome.Draw: RankedDraws++; break;
            }
        }

        if (newRating is { } rating)
        {
            Rating = rating.Rating;
            RatingDeviation = rating.Deviation;
            Volatility = rating.Volatility;
        }
    }
}
