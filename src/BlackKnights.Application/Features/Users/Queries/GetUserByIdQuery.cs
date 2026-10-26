using Mediator;
using BlackKnights.Domain.Entities;

namespace BlackKnights.Application.Features.Users.Queries;

/// <summary>Gets my profile.</summary>
/// <remarks>Used by <c>GET /users/me</c> (GetMe).</remarks>
public class GetUserByIdQuery: IRequest<User?>
{
    public required Guid UserId { get; set; }
}