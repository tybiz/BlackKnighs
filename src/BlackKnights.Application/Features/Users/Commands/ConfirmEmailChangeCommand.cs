using Mediator;
using BlackKnights.Domain.Entities;

namespace BlackKnights.Application.Features.Users.Commands;

/// <summary>Confirms an email change.</summary>
/// <remarks>Used by <c>POST /users/me/email/confirm</c> (ConfirmEmailChange).</remarks>
public class ConfirmEmailChangeCommand : IRequest<User>
{
    public required Guid UserId { get; set; }
    public required string Code { get; set; }
}
