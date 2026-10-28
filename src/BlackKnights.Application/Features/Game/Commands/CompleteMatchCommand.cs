using BlackKnights.Application.Models;
using BlackKnights.Core;
using BlackKnights.Domain.Entities;
using Mediator;

namespace BlackKnights.Application.Features.Game.Commands;

/// <summary>Saves a finished match with its replay and updates the players' profiles and ratings.</summary>
/// <remarks>Sent by the match runner when a match ends.</remarks>
public class CompleteMatchCommand : IRequest<MatchCompletion>
{
    public required Guid MatchId { get; set; }
    public required MatchMode Mode { get; set; }
    public required IReadOnlyList<Guid> PlayerIds { get; set; }
    public required IReadOnlyList<string> KnightIds { get; set; }
    public required MatchResult Result { get; set; }
    public required int Rounds { get; set; }
    public required DateTime StartedAtUtc { get; set; }
    public required DateTime EndedAtUtc { get; set; }
    /// <summary>Serialized Core match log (replay JSON).</summary>
    public required byte[] Log { get; set; }
}
