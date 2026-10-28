using BlackKnights.Core;

namespace BlackKnights.Application.Models;

/// <summary>Per-player result of saving a finished match.</summary>
public record MatchPlayerCompletion(Guid UserId, MatchOutcome Outcome, int? RatingBefore, int? RatingAfter, RankTier Rank);

public record MatchCompletion(IReadOnlyList<MatchPlayerCompletion> Players);
