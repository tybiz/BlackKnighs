using Mediator;
using BlackKnights.Application.Models;
using BlackKnights.Domain.Entities;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Users.Commands;

/// <summary>Logs in.</summary>
/// <remarks>Used by <c>POST /auth/login</c> (Login).</remarks>
public class LoginUserCommand:IRequest<AuthResponse>
{
    public required string Email { get; set; }
    public required string Password { get; set; }
}