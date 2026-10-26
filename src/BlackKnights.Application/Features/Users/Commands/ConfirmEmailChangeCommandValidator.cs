using FluentValidation;

namespace BlackKnights.Application.Features.Users.Commands;

public class ConfirmEmailChangeCommandValidator : AbstractValidator<ConfirmEmailChangeCommand>
{
    public ConfirmEmailChangeCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty();
    }
}
