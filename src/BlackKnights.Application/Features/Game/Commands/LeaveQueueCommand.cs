using Mediator;

namespace BlackKnights.Application.Features.Game.Commands;

/// <summary>Leaves the matchmaking queue; does nothing if not queued.</summary>
/// <remarks>Used by the game hub (<c>LeaveQueue</c>) and when the user goes offline.</remarks>
public class LeaveQueueCommand : IRequest<bool>
{
    public required Guid UserId { get; set; }
}
