using Mediator;

namespace BlackKnights.Application.Features.Users.Commands;

/// <summary>Sends a password reset code.</summary>
/// <remarks>Used by <c>POST /auth/forgot-password</c> (ForgotPassword).</remarks>
public class ForgotPasswordCommand : IRequest<Unit>
{
    public required string Email { get; set; }
}
