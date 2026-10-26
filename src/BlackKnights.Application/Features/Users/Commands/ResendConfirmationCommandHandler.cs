using Mediator;
using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;

namespace BlackKnights.Application.Features.Users.Commands;

public class ResendConfirmationCommandHandler(IUserRepository userRepository,
    IVerificationCodeStore verificationCodeStore, IEmailService emailService)
    : IRequestHandler<ResendConfirmationCommand, Unit>
{
    public async ValueTask<Unit> Handle(ResendConfirmationCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (user == null || user.IsEmailConfirmed)
            return Unit.Value;

        var code = await verificationCodeStore.CreateAsync(user.Id, VerificationPurpose.EmailConfirmation, cancellationToken);
        if (code != null)
            await EmailDispatch.TrySendAsync(() =>
                emailService.SendEmailConfirmationCodeAsync(user.Email, user.Username, code, cancellationToken));

        return Unit.Value;
    }
}
