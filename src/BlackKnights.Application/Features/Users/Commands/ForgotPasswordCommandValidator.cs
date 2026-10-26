using FluentValidation;

namespace BlackKnights.Application.Features.Users.Commands;

public class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email).EmailAddress();
    }
}
