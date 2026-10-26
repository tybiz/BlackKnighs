namespace BlackKnights.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using Application.Interfaces;
using Domain.Entities;
using Domain.Exceptions;


public class UserRepository(AppDbContext context)
    : RepositoryBase<User>(context), IUserRepository
{
    /// <inheritdoc />
    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        return await Set.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        return await Set.FirstOrDefaultAsync(u => u.Username == username, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken)
    {
        return await Set.AnyAsync(u => u.Email == email, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        return await Set.AnyAsync(u => u.Username == username, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<User> ConfirmEmailAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await GetOrThrowAsync(userId, cancellationToken);
        user.ConfirmEmail();
        await Context.SaveChangesAsync(cancellationToken);
        return user;
    }

    /// <inheritdoc />
    public async Task<User> RequestEmailChangeAsync(Guid userId, string newEmail, CancellationToken cancellationToken)
    {
        var user = await GetOrThrowAsync(userId, cancellationToken);

        if (await Set.AnyAsync(u => u.Email == newEmail && u.Id != userId, cancellationToken))
            throw new ConflictException("Email is already taken");

        user.RequestEmailChange(newEmail);
        await Context.SaveChangesAsync(cancellationToken);
        return user;
    }

    /// <inheritdoc />
    public async Task<User> ConfirmEmailChangeAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await GetOrThrowAsync(userId, cancellationToken);
        user.ConfirmEmailChange();
        await Context.SaveChangesAsync(cancellationToken);
        return user;
    }

    private async Task<User> GetOrThrowAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await GetByIdAsync(userId, cancellationToken)
               ?? throw new NotFoundException("User not found");
    }

    /// <inheritdoc />
    public override async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await GetOrThrowAsync(id, cancellationToken);

        user.IsDeleted = true;
        await Context.SaveChangesAsync(cancellationToken);
    }
}