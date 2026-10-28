using BlackKnights.Core;
using BlackKnights.Domain.Entities.Base;

namespace BlackKnights.Domain.Entities;

/// <summary>A finished match. <see cref="BaseEntity.Id"/> is the id the match had while live.</summary>
public class MatchRecord : BaseEntity
{
    public required MatchMode Mode { get; init; }

    public required Guid Player0Id { get; init; }
    public required Guid Player1Id { get; init; }
    public User? Player0 { get; private set; }
    public User? Player1 { get; private set; }

    public required string Knight0Id { get; init; }
    public required string Knight1Id { get; init; }

    /// <summary>0 or 1; null for a draw.</summary>
    public int? WinnerIndex { get; init; }

    /// <summary>Name of the Core <c>MatchEndReason</c>.</summary>
    public required string EndReason { get; init; }

    public required int Rounds { get; init; }
    public required DateTime StartedAtUtc { get; init; }
    public required DateTime EndedAtUtc { get; init; }

    /// <summary>Display ratings around the match; null when the match was unrated.</summary>
    public int? Player0RatingBefore { get; init; }
    public int? Player0RatingAfter { get; init; }
    public int? Player1RatingBefore { get; init; }
    public int? Player1RatingAfter { get; init; }

    public int? PlayerIndexOf(Guid userId) =>
        userId == Player0Id ? 0 : userId == Player1Id ? 1 : null;
}
