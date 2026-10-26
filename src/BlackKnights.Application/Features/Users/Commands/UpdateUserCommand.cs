using Mediator;
using BlackKnights.Domain.Entities;

namespace BlackKnights.Application.Features.Users.Commands;

/// <summary>Updates my profile.</summary>
/// <remarks>Used by <c>PATCH /users/me</c> (UpdateMe).</remarks>
public class UpdateUserCommand: IRequest<User>
{
    public required Guid UserId { get; set; }
    public required string OldPassword { get; set; }
    public string? Username { get; set; }
    public string? Email { get; set; }
    public string? NewPassword { get; set; }
}