using Mediator;

namespace BlackKnights.Application.Features.Game.Queries;

/// <summary>Gets the replay (Core match log JSON) of a match I played.</summary>
/// <remarks>Used by <c>GET /matches/{id}/replay</c> (GetReplay).</remarks>
public class GetReplayQuery : IRequest<byte[]>
{
    public required Guid UserId { get; set; }
    public required Guid MatchId { get; set; }
}
