using Mediator;

namespace BlackKnights.Application.Features.Users.Commands;

/// <summary>Resends the confirmation code.</summary>
/// <remarks>Used by <c>POST /auth/resend-confirmation</c> (ResendConfirmation).</remarks>
public class ResendConfirmationCommand : IRequest<Unit>
{
    public required string Email { get; set; }
}
