using Mediator;
using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using BlackKnights.Domain.Entities;
using BlackKnights.Domain.Exceptions;

namespace BlackKnights.Application.Features.Users.Commands;

public class ConfirmEmailChangeCommandHandler(IUserRepository userRepository,
    IVerificationCodeStore verificationCodeStore) : IRequestHandler<ConfirmEmailChangeCommand, User>
{
    public async ValueTask<User> Handle(ConfirmEmailChangeCommand request, CancellationToken cancellationToken)
    {
        if (!await verificationCodeStore.VerifyAsync(request.UserId, VerificationPurpose.EmailChange, request.Code, cancellationToken))
            throw new BadRequestException("Invalid or expired code", ErrorCodes.InvalidVerificationCode);

        return await userRepository.ConfirmEmailChangeAsync(request.UserId, cancellationToken);
    }
}
