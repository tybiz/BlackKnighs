using Mediator;
using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using BlackKnights.Domain.Entities;
using BlackKnights.Domain.Exceptions;

namespace BlackKnights.Application.Features.Users.Commands;

public class CreateUserCommandHandler(IUserRepository userRepository, IVerificationCodeStore verificationCodeStore,
    IEmailService emailService): IRequestHandler<CreateUserCommand , User>
{
    public async ValueTask<User> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        if (await userRepository.ExistsByEmailAsync(request.Email, cancellationToken))
            throw new ConflictException("Email is already taken");

        if (await userRepository.ExistsByUsernameAsync(request.Username, cancellationToken))
            throw new ConflictException("Username is already taken");

        var user = new User
        {
            Username = request.Username,
            Email = request.Email,
            HashedPassword = BCrypt.Net.BCrypt.HashPassword(request.Password),
        };
        
        user = await userRepository.CreateAsync(user, cancellationToken);

        var code = await verificationCodeStore.CreateAsync(user.Id, VerificationPurpose.EmailConfirmation, cancellationToken);
        if (code != null)
            await EmailDispatch.TrySendAsync(() =>
                emailService.SendEmailConfirmationCodeAsync(user.Email, user.Username, code, cancellationToken));

        return user;
    }
}
