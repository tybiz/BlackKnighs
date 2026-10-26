using Mediator;
using BlackKnights.Application.Interfaces;
using BlackKnights.Domain.Exceptions;

namespace BlackKnights.Application.Features.Users.Commands;

public class DeleteUserCommandHandler(IUserRepository userRepository, IRefreshTokenService refreshTokenService) : IRequestHandler<DeleteUserCommand , Unit>
{
    public async ValueTask<Unit> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user == null)
            throw new NotFoundException("User not found");
        
        var password = BCrypt.Net.BCrypt.Verify(request.Password, user.HashedPassword);
        if (!password)
            throw new BadRequestException("Password is incorrect");
        
        await userRepository.DeleteAsync(request.UserId, cancellationToken);
        await refreshTokenService.RevokeAllForUser(request.UserId, cancellationToken);

        return Unit.Value;
    }
}