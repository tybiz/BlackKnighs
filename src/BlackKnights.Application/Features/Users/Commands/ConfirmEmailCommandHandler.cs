using Mediator;
using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using BlackKnights.Domain.Exceptions;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Users.Commands;

public class ConfirmEmailCommandHandler(IUserRepository userRepository, IVerificationCodeStore verificationCodeStore,
    IJwtTokenGenerator jwtTokenGenerator, IRefreshTokenService refreshTokenService)
    : IRequestHandler<ConfirmEmailCommand, AuthResponse>
{
    public async ValueTask<AuthResponse> Handle(ConfirmEmailCommand request, CancellationToken cancellationToken)
    {
        var exception = new BadRequestException("Invalid or expired code", ErrorCodes.InvalidVerificationCode);
        var user = await userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (user == null || user.IsEmailConfirmed)
            throw exception;

        if (!await verificationCodeStore.VerifyAsync(user.Id, VerificationPurpose.EmailConfirmation, request.Code, cancellationToken))
            throw exception;

        user = await userRepository.ConfirmEmailAsync(user.Id, cancellationToken);
        return await AuthTokens.IssueAsync(user, jwtTokenGenerator, refreshTokenService, cancellationToken);
    }
}
