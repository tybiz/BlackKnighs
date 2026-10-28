using Mediator;
using BlackKnights.Application.Models;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Users.Commands;

/// <summary>Refreshes tokens.</summary>
/// <remarks>Used by <c>POST /auth/refresh</c> (RefreshToken).</remarks>
public class RefreshTokenCommand: IRequest<AuthResponse>
{
    public required string RefreshToken { get; set; }
}