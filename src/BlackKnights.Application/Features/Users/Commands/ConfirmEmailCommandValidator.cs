using FluentValidation;

namespace BlackKnights.Application.Features.Users.Commands;

public class ConfirmEmailCommandValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailCommandValidator()
    {
        RuleFor(x => x.Email).EmailAddress();
        RuleFor(x => x.Code).NotEmpty();
    }
}
