using Mediator;
using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using BlackKnights.Domain.Exceptions;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Users.Commands;

public class RefreshTokenCommandHandler(IUserRepository userRepository, IJwtTokenGenerator jwtTokenGenerator, 
    IRefreshTokenService refreshTokenService): IRequestHandler<RefreshTokenCommand, AuthResponse>
{
    public async ValueTask<AuthResponse> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var exception = new UnauthorizedException("Refresh token expired or invalid");
        var userId = await refreshTokenService.ValidateRefreshToken(request.RefreshToken, cancellationToken);
        if (userId == null)
            throw exception;

        var user = await userRepository.GetByIdAsync(userId.Value, cancellationToken);
        if (user == null)
            throw exception;

        await refreshTokenService.Revoke(request.RefreshToken, cancellationToken);
        return await AuthTokens.IssueAsync(user, jwtTokenGenerator, refreshTokenService, cancellationToken);
    }
}