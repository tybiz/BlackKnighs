using Mediator;
using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using BlackKnights.Domain.Exceptions;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Users.Commands;

public class LoginUserCommandHandler (IUserRepository userRepository, IJwtTokenGenerator jwtTokenGenerator, 
    IRefreshTokenService refreshTokenService): IRequestHandler<LoginUserCommand , AuthResponse>
{
    public async ValueTask<AuthResponse> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        var exception = new UnauthorizedException("Invalid email or password");
        var user = await userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (user == null)
            throw exception;

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.HashedPassword))
            throw exception;

        if (!user.IsEmailConfirmed)
            throw new ForbiddenException("Email is not confirmed", ErrorCodes.EmailNotConfirmed);

        return await AuthTokens.IssueAsync(user, jwtTokenGenerator, refreshTokenService, cancellationToken);
    }
}
