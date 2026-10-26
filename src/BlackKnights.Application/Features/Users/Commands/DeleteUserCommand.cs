using Mediator;

namespace BlackKnights.Application.Features.Users.Commands;

/// <summary>Deletes my account.</summary>
/// <remarks>Used by <c>DELETE /users/me</c> (DeleteMe).</remarks>
public class DeleteUserCommand : IRequest<Unit>
{
    public required Guid UserId { get; set; }
    public required string Password { get; set; }
}