using Mediator;
using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using BlackKnights.Domain.Exceptions;

namespace BlackKnights.Application.Features.Users.Commands;

public class ResetPasswordCommandHandler(IUserRepository userRepository,
    IVerificationCodeStore verificationCodeStore, IRefreshTokenService refreshTokenService)
    : IRequestHandler<ResetPasswordCommand, Unit>
{
    public async ValueTask<Unit> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var exception = new BadRequestException("Invalid or expired code", ErrorCodes.InvalidVerificationCode);
        var user = await userRepository.GetByEmailAsync(request.Email, cancellationToken)
                   ?? throw exception;

        if (!await verificationCodeStore.VerifyAsync(user.Id, VerificationPurpose.PasswordReset, request.Code, cancellationToken))
            throw exception;

        user.HashedPassword = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.ConfirmEmail();
        await userRepository.UpdateAsync(user, cancellationToken);

        await refreshTokenService.RevokeAllForUser(user.Id, cancellationToken);
        return Unit.Value;
    }
}
