using Mediator;

namespace BlackKnights.Application.Features.Game.Commands;

/// <summary>Deletes replays past their retention; returns how many were deleted.</summary>
/// <remarks>Sent periodically by the replay cleanup worker.</remarks>
public class DeleteExpiredReplaysCommand : IRequest<int>;
