using Mediator;
using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;

namespace BlackKnights.Application.Features.Users.Commands;

public class ForgotPasswordCommandHandler(IUserRepository userRepository,
    IVerificationCodeStore verificationCodeStore, IEmailService emailService)
    : IRequestHandler<ForgotPasswordCommand, Unit>
{
    public async ValueTask<Unit> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (user == null)
            return Unit.Value;

        var code = await verificationCodeStore.CreateAsync(user.Id, VerificationPurpose.PasswordReset, cancellationToken);
        if (code != null)
            await EmailDispatch.TrySendAsync(() =>
                emailService.SendPasswordResetCodeAsync(user.Email, user.Username, code, cancellationToken));

        return Unit.Value;
    }
}
