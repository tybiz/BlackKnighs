using FluentValidation;

namespace BlackKnights.Application.Features.Game.Commands;

public class JoinPrivateLobbyCommandValidator : AbstractValidator<JoinPrivateLobbyCommand>
{
    public JoinPrivateLobbyCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(16);
        RuleFor(x => x.KnightId).NotEmpty();
    }
}
