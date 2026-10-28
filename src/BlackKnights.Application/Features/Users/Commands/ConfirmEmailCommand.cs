using Mediator;
using BlackKnights.Application.Models;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Users.Commands;

/// <summary>Confirms the email and logs in.</summary>
/// <remarks>Used by <c>POST /auth/confirm-email</c> (ConfirmEmail).</remarks>
public class ConfirmEmailCommand : IRequest<AuthResponse>
{
    public required string Email { get; set; }
    public required string Code { get; set; }
}
