using FluentValidation;

namespace BlackKnights.Application.Features.Users.Commands;

public class UpdateUserCommandValidator: AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.OldPassword).NotEmpty();
        RuleFor(x => x.Email).EmailAddress().When(x => x.Email != null);
        RuleFor(x => x.Username).MinimumLength(2).MaximumLength(16).When(x => x.Username != null);
        RuleFor(x => x.NewPassword).StrongPassword().When(x => x.NewPassword != null);
    }
}