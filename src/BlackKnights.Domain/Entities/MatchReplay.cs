using BlackKnights.Domain.Entities.Base;

namespace BlackKnights.Domain.Entities;

/// <summary>Gzip-compressed Core match log (JSON) of a finished match. Deleted after it expires.</summary>
public class MatchReplay : BaseEntity
{
    public required Guid MatchId { get; init; }
    public required byte[] Data { get; init; }
    public required DateTime ExpiresAtUtc { get; init; }
}
