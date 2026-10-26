using Mediator;

namespace BlackKnights.Application.Features.Users.Commands;

/// <summary>Logs out.</summary>
/// <remarks>Used by <c>POST /auth/logout</c> (Logout).</remarks>
public class LogoutCommand : IRequest<Unit>
{
    public required string RefreshToken { get; set; }
}
