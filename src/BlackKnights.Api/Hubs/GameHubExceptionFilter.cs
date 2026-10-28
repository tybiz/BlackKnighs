using BlackKnights.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.SignalR;

namespace BlackKnights.Api.Hubs;

/// <summary>
/// Turns expected errors into <see cref="HubException"/>s, whose message reaches the client as
/// <c>"{code}: {message}"</c> (other exceptions only show a generic error).
/// </summary>
public sealed class GameHubExceptionFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        try
        {
            return await next(invocationContext);
        }
        catch (ValidationException ex)
        {
            throw new HubException($"{ErrorCodes.ValidationFailed}: {string.Join(" ", ex.Errors.Select(e => e.ErrorMessage))}");
        }
        catch (DomainException ex)
        {
            throw new HubException(ex.Code is null ? ex.Message : $"{ex.Code}: {ex.Message}");
        }
    }
}
