using BlackKnights.Application.Models;
using BlackKnights.Domain.Entities;
using BlackKnights.Domain.Ranking;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Game.Queries;

internal static class ProfileMapping
{
    public static PlayerProfileResponse ToResponse(this PlayerProfile profile, string username, RankTable ranks) => new(
        profile.UserId,
        username,
        profile.DisplayRating,
        ranks.TierFor(profile.DisplayRating),
        profile.RankedWins,
        profile.RankedLosses,
        profile.RankedDraws,
        profile.MatchesPlayed);
}
