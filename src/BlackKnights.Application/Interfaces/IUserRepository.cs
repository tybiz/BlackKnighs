using BlackKnights.Application.Interfaces.Base;
using BlackKnights.Domain.Entities;

namespace BlackKnights.Application.Interfaces;

/// <summary>Repository for users.</summary>
public interface IUserRepository : IBaseRepository<User>
{
    /// <summary>Soft-deletes the user.</summary>
    new Task DeleteAsync(Guid id, CancellationToken cancellationToken);
    /// <summary>Gets the user by email.</summary>
    /// <returns>The user, or null if not found.</returns>
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken);
    /// <summary>Gets the user by username.</summary>
    /// <returns>The user, or null if not found.</returns>
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken);
    /// <summary>Checks if the email is taken.</summary>
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken);
    /// <summary>Checks if the username is taken.</summary>
    Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken);
    /// <summary>Confirms the user's email.</summary>
    /// <returns>The updated user.</returns>
    Task<User> ConfirmEmailAsync(Guid userId, CancellationToken cancellationToken);
    /// <summary>Sets the user's pending email.</summary>
    /// <returns>The updated user; throws if the email is taken.</returns>
    Task<User> RequestEmailChangeAsync(Guid userId, string newEmail, CancellationToken cancellationToken);
    /// <summary>Replaces the user's email with the pending one.</summary>
    /// <returns>The updated user; throws if no change is pending.</returns>
    Task<User> ConfirmEmailChangeAsync(Guid userId, CancellationToken cancellationToken);
}
