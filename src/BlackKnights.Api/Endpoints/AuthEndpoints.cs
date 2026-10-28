namespace BlackKnights.Api.Endpoints;

using Mediator;
using BlackKnights.Api.Extensions;
using BlackKnights.Api.Models;
using BlackKnights.Application.Features.Users.Commands;
using BlackKnights.Application.Models;
using BlackKnights.Contracts;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/auth").WithTags("Auth");

        group.MapPost("/register", async (RegisterRequest request, IMediator mediator, CancellationToken ct) =>
        {
            var command = new CreateUserCommand
            {
                Email = request.Email,
                Username = request.Username,
                Password = request.Password
            };
            var user = await mediator.Send(command, ct);
            
            return Results.Ok(user.ToResponse());
        })
        .WithName("Register")
        .WithSummary("Register")
        .WithDescription("Creates an account and emails a confirmation code. " +
                         "The user can't log in until the email is confirmed with `POST /auth/confirm-email`.")
        .Produces<UserResponse>()
        .ProducesErrors(400, 409);

        group.MapPost("/login", async (LoginRequest request, IMediator mediator, CancellationToken ct) =>
        {
            var command = new LoginUserCommand
            {
                Email = request.Email,
                Password = request.Password
            };
            var response = await mediator.Send(command, ct);
            
            return Results.Ok(response);
        })
        .WithName("Login")
        .WithSummary("Log in")
        .WithDescription("Returns an access token (15 min) and a refresh token (30 days). " +
                         "Returns 403 with code `email_not_confirmed` if the email isn't confirmed yet.")
        .Produces<AuthResponse>()
        .ProducesErrors(400, 401, 403);

        group.MapPost("/refresh", async (RefreshTokenRequest request, IMediator mediator, CancellationToken ct) =>
        {
            var command = new RefreshTokenCommand
            {
                RefreshToken = request.RefreshToken
            };
            var response = await mediator.Send(command, ct);
            
            return Results.Ok(response);
        })
        .WithName("RefreshToken")
        .WithSummary("Refresh tokens")
        .WithDescription("Exchanges a refresh token for a new token pair. The old refresh token stops working.")
        .Produces<AuthResponse>()
        .ProducesErrors(401);

        group.MapPost("/logout", async (LogoutRequest request, IMediator mediator, CancellationToken ct) =>
        {
            var command = new LogoutCommand
            {
                RefreshToken = request.RefreshToken
            };
            await mediator.Send(command, ct);

            return Results.NoContent();
        })
        .WithName("Logout")
        .WithSummary("Log out")
        .WithDescription("Revokes the refresh token. The access token stays valid until it expires.")
        .Produces(StatusCodes.Status204NoContent);

        group.MapPost("/confirm-email", async (ConfirmEmailRequest request, IMediator mediator, CancellationToken ct) =>
        {
            var response = await mediator.Send(new ConfirmEmailCommand
            {
                Email = request.Email,
                Code = request.Code
            }, ct);

            return Results.Ok(response);
        })
        .WithName("ConfirmEmail")
        .WithSummary("Confirm email")
        .WithDescription("Confirms the email with the code from the confirmation email and logs the user in. " +
                         "Returns 400 with code `invalid_verification_code` if the code is wrong, expired or used up.")
        .Produces<AuthResponse>()
        .ProducesErrors(400);

        group.MapPost("/resend-confirmation", async (ResendConfirmationRequest request, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new ResendConfirmationCommand { Email = request.Email }, ct);
            return Results.NoContent();
        })
        .WithName("ResendConfirmation")
        .WithSummary("Resend confirmation code")
        .WithDescription("Emails a new confirmation code and invalidates the old one. " +
                         "Always returns 204, also when the account doesn't exist or a code was sent less than a minute ago.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesErrors(400);

        group.MapPost("/forgot-password", async (ForgotPasswordRequest request, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new ForgotPasswordCommand { Email = request.Email }, ct);
            return Results.NoContent();
        })
        .WithName("ForgotPassword")
        .WithSummary("Request password reset")
        .WithDescription("Emails a password reset code. " +
                         "Always returns 204, also when the account doesn't exist or a code was sent less than a minute ago.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesErrors(400);

        group.MapPost("/reset-password", async (ResetPasswordRequest request, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new ResetPasswordCommand
            {
                Email = request.Email,
                Code = request.Code,
                NewPassword = request.NewPassword
            }, ct);

            return Results.NoContent();
        })
        .WithName("ResetPassword")
        .WithSummary("Reset password")
        .WithDescription("Sets a new password with the code from the reset email and logs out all sessions. " +
                         "Also confirms the email. Returns 400 with code `invalid_verification_code` if the code is wrong.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesErrors(400);
    }
}
