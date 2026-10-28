using BlackKnights.Domain.Entities;
using Mediator;
using BlackKnights.Core;

namespace BlackKnights.Application.Features.Game.Commands;

/// <summary>Joins the ranked or casual matchmaking queue.</summary>
/// <remarks>Used by the game hub (<c>JoinQueue</c>).</remarks>
public class JoinQueueCommand : IRequest<Unit>
{
    public required Guid UserId { get; set; }
    public required MatchMode Mode { get; set; }
    public required string KnightId { get; set; }
}
