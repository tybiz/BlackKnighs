using Mediator;

namespace BlackKnights.Application.Features.Users.Commands;

/// <summary>Resets the password with a code.</summary>
/// <remarks>Used by <c>POST /auth/reset-password</c> (ResetPassword).</remarks>
public class ResetPasswordCommand : IRequest<Unit>
{
    public required string Email { get; set; }
    public required string Code { get; set; }
    public required string NewPassword { get; set; }
}
