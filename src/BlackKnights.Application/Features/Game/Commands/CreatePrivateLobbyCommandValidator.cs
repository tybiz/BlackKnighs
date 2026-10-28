using FluentValidation;

namespace BlackKnights.Application.Features.Game.Commands;

public class CreatePrivateLobbyCommandValidator : AbstractValidator<CreatePrivateLobbyCommand>
{
    public CreatePrivateLobbyCommandValidator()
    {
        RuleFor(x => x.KnightId).NotEmpty();
    }
}
