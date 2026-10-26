using FluentValidation;
using BlackKnights.Application.Features.Users.Commands;

namespace BlackKnights.Application.Validators;

public class CreateUserCommandValidator: AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.Email).EmailAddress();
        RuleFor(x => x.Username).MinimumLength(2).MaximumLength(16);
        RuleFor(x => x.Password).StrongPassword();
    }
}