using Mediator;
using BlackKnights.Application.Interfaces;
using BlackKnights.Domain.Entities;

namespace BlackKnights.Application.Features.Users.Queries;

public class GetUserByIdQueryHandler(IUserRepository userRepository): IRequestHandler<GetUserByIdQuery, User?>
{
    public async ValueTask<User?> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        return await userRepository.GetByIdAsync(request.UserId, cancellationToken);
    }
}