using Mediator;

namespace BlackKnights.Application.Features.Game.Commands;

/// <summary>Closes the user's open private match; does nothing if there is none.</summary>
/// <remarks>Used by the game hub (<c>CancelPrivateMatch</c>) and when the user goes offline.</remarks>
public class CancelPrivateLobbyCommand : IRequest<bool>
{
    public required Guid UserId { get; set; }
}
