using Mediator;
using BlackKnights.Application.Interfaces;

namespace BlackKnights.Application.Features.Users.Commands;

public class LogoutCommandHandler(IRefreshTokenService refreshTokenService) : IRequestHandler<LogoutCommand, Unit>
{
    public async ValueTask<Unit> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        await refreshTokenService.Revoke(request.RefreshToken, cancellationToken);
        return Unit.Value;
    }
}
