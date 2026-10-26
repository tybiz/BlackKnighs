using BlackKnights.Domain.Entities.Base;
using BlackKnights.Domain.Exceptions;

namespace BlackKnights.Domain.Entities;

public class User : BaseEntity
{
    public required string Username { get; set; }
    public required string Email { get; set; }
    public required string HashedPassword { get; set; }
    public bool IsEmailConfirmed { get; set; }
    public string? PendingEmail { get; set; }
    public bool IsDeleted { get; set; }

    public void ConfirmEmail() => IsEmailConfirmed = true;

    public void RequestEmailChange(string newEmail) => PendingEmail = newEmail;

    public void ConfirmEmailChange()
    {
        Email = PendingEmail
                ?? throw new ConflictException("There is no pending email change", ErrorCodes.NoPendingEmailChange);
        PendingEmail = null;
        IsEmailConfirmed = true;
    }
}