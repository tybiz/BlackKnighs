using Mediator;
using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using BlackKnights.Domain.Entities;
using BlackKnights.Domain.Exceptions;

namespace BlackKnights.Application.Features.Users.Commands;

public class UpdateUserCommandHandler(IUserRepository userRepository, IRefreshTokenService refreshTokenService,
    IVerificationCodeStore verificationCodeStore, IEmailService emailService): IRequestHandler<UpdateUserCommand , User>
{
    public async ValueTask<User> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user == null)
            throw new NotFoundException("User not found");

        var isOldPasswordCorrect = BCrypt.Net.BCrypt.Verify(request.OldPassword, user.HashedPassword);
        if (!isOldPasswordCorrect)
            throw new BadRequestException("Old password is incorrect");
        
        user.Username = request.Username ?? user.Username; 
        if (request.NewPassword != null)
            user.HashedPassword = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

        var newEmail = request.Email != null && !string.Equals(request.Email, user.Email, StringComparison.OrdinalIgnoreCase)
            ? request.Email
            : null;
        
        user = newEmail != null
            ? await userRepository.RequestEmailChangeAsync(user.Id, newEmail, cancellationToken)
            : await userRepository.UpdateAsync(user, cancellationToken);

        if (request.NewPassword != null)
            await refreshTokenService.RevokeAllForUser(user.Id, cancellationToken);

        if (newEmail != null)
        {
            var code = await verificationCodeStore.CreateAsync(user.Id, VerificationPurpose.EmailChange, cancellationToken);
            if (code != null)
                await EmailDispatch.TrySendAsync(() =>
                    emailService.SendEmailChangeCodeAsync(newEmail,user.Username, code, cancellationToken));
        }

        return user;
    }
}
