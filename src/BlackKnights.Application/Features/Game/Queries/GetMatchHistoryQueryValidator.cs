using FluentValidation;

namespace BlackKnights.Application.Features.Game.Queries;

public class GetMatchHistoryQueryValidator : AbstractValidator<GetMatchHistoryQuery>
{
    public GetMatchHistoryQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
