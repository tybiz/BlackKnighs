using System.ComponentModel.DataAnnotations;
using Mediator;
using BlackKnights.Domain.Entities;

namespace BlackKnights.Application.Features.Users.Commands;

/// <summary>Registers a user.</summary>
/// <remarks>Used by <c>POST /auth/register</c> (Register).</remarks>
public class CreateUserCommand:IRequest<User>
{
    public required string Username { get; set; }
    public required string Email { get; set; }
    public required string Password { get; set; }
}