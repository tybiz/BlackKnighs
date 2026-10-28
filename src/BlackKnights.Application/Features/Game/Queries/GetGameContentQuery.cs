using BlackKnights.Application.Models;
using Mediator;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Game.Queries;

/// <summary>Gets the rules and knight definitions the server plays with.</summary>
/// <remarks>Used by <c>GET /content</c> (GetContent).</remarks>
public class GetGameContentQuery : IRequest<GameContentResponse>;
