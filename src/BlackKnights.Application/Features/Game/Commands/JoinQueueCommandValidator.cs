using BlackKnights.Domain.Entities;
using FluentValidation;
using BlackKnights.Core;

namespace BlackKnights.Application.Features.Game.Commands;

public class JoinQueueCommandValidator : AbstractValidator<JoinQueueCommand>
{
    public JoinQueueCommandValidator()
    {
        RuleFor(x => x.Mode).Must(m => m is MatchMode.Ranked or MatchMode.Casual)
            .WithMessage("Only ranked and casual matches use the queue; private matches use an invite code");
        RuleFor(x => x.KnightId).NotEmpty();
    }
}
