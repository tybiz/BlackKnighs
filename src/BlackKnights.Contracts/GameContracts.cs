using BlackKnights.Core;
using BlackKnights.Core.Content;

namespace BlackKnights.Contracts;

// REST and hub data of the online game.

public record MatchPlayerDto(int Index, Guid UserId, string Username, string KnightId, int Rating, RankTier Rank);

/// <summary>Sent to both players when a match is created, and again when a player reconnects.</summary>
public record MatchFoundDto(
    Guid MatchId,
    MatchMode Mode,
    int YourIndex,
    IReadOnlyList<MatchPlayerDto> Players,
    DateTime StartsAtUtc,
    int TickRate);

/// <summary>Sent to players (with their own rating change) and observers (player fields null).</summary>
public record MatchEndedDto(
    Guid MatchId,
    MatchResult Result,
    int? YourIndex,
    MatchOutcome? Outcome,
    int? RatingBefore,
    int? RatingAfter,
    RankTier? Rank);

public record LiveMatchDto(Guid MatchId, MatchMode Mode, IReadOnlyList<MatchPlayerDto> Players, int Round, DateTime StartedAtUtc);

public record PlayerProfileResponse(
    Guid UserId,
    string Username,
    int Rating,
    RankTier Rank,
    int RankedWins,
    int RankedLosses,
    int RankedDraws,
    int MatchesPlayed);

public record MatchHistoryEntry(
    Guid MatchId,
    MatchMode Mode,
    DateTime EndedAtUtc,
    int YourIndex,
    string YourKnightId,
    Guid OpponentId,
    string? OpponentUsername,
    string OpponentKnightId,
    MatchOutcome Outcome,
    string EndReason,
    int Rounds,
    int? RatingBefore,
    int? RatingAfter,
    bool ReplayAvailable);

public record GameContentResponse(Ruleset Rules, IReadOnlyList<KnightDefinition> Knights);
