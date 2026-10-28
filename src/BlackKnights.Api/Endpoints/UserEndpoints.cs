using BlackKnights.Api.Extensions;

namespace BlackKnights.Api.Endpoints;

using System.Security.Claims;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using Models;
using Application.Features.Users.Commands;
using Application.Features.Users.Queries;
using Application.Models;
using BlackKnights.Contracts;


public static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/users/me").RequireAuthorization().WithTags("Users");

        group.MapGet("/", async (ClaimsPrincipal principal, IMediator mediator, CancellationToken ct) =>
        {
            var user = await mediator.Send(new GetUserByIdQuery { UserId = principal.GetUserId() }, ct);
            return user == null
                ? Results.NotFound()
                : Results.Ok(user.ToResponse());
        })
        .WithName("GetMe")
        .WithSummary("Get my profile")
        .Produces<UserResponse>()
        .Produces(StatusCodes.Status404NotFound);

        group.MapPatch("/", async ([FromBody] UpdateUserRequest request,
            ClaimsPrincipal principal, IMediator mediator, CancellationToken ct) =>
        {
            var user = await mediator.Send(new UpdateUserCommand
            {
                UserId = principal.GetUserId(),
                Username = request.Username,
                Email = request.Email,
                OldPassword = request.OldPassword ?? "",
                NewPassword = request.NewPassword
            }, ct);

            return Results.Ok(user.ToResponse());
        })
        .WithName("UpdateMe")
        .WithSummary("Update my profile")
        .WithDescription("Changes the username, password or email; `oldPassword` is always required. " +
                         "A new email isn't applied right away: a code is sent to it, and the change is finished " +
                         "with `POST /users/me/email/confirm`. Changing the password logs out all sessions.")
        .Produces<UserResponse>()
        .ProducesErrors(400, 404, 409);

        group.MapPost("/email/confirm", async ([FromBody] ConfirmEmailChangeRequest request,
            ClaimsPrincipal principal, IMediator mediator, CancellationToken ct) =>
        {
            var user = await mediator.Send(new ConfirmEmailChangeCommand
            {
                UserId = principal.GetUserId(),
                Code = request.Code
            }, ct);

            return Results.Ok(user.ToResponse());
        })
        .WithName("ConfirmEmailChange")
        .WithSummary("Confirm email change")
        .WithDescription("Makes the pending email the account email, using the code sent to it. " +
                         "Returns 400 with code `invalid_verification_code` if the code is wrong, " +
                         "409 if no change is pending or the email was taken in the meantime.")
        .Produces<UserResponse>()
        .ProducesErrors(400, 404, 409);

        group.MapDelete("/", async ([FromBody] DeleteUserRequest request,
            ClaimsPrincipal principal, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new DeleteUserCommand
            {
                UserId = principal.GetUserId(),
                Password = request.Password
            }, ct);

            return Results.NoContent();
        })
        .WithName("DeleteMe")
        .WithSummary("Delete my account")
        .WithDescription("Requires the current password and logs out all sessions.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesErrors(400, 404);
    }
}
