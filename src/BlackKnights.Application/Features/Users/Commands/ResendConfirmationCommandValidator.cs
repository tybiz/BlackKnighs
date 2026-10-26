using FluentValidation;

namespace BlackKnights.Application.Features.Users.Commands;

public class ResendConfirmationCommandValidator : AbstractValidator<ResendConfirmationCommand>
{
    public ResendConfirmationCommandValidator()
    {
        RuleFor(x => x.Email).EmailAddress();
    }
}
