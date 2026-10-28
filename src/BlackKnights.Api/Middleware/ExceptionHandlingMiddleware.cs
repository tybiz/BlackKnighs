namespace BlackKnights.Api.Middleware;

using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Domain.Exceptions;
using Npgsql;
using Models;
using BlackKnights.Contracts;

public class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger,
    IHostEnvironment env)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ValidationException ex)
        {
            await Write(context, 400, new ErrorResponse("Validation failed", ErrorCodes.ValidationFailed,
                ex.Errors.Select(e => e.ErrorMessage).ToList()));
        }
        catch (DomainException ex)
        {
            var status = ex switch
            {
                NotFoundException => 404,
                UnauthorizedException => 401,
                ForbiddenException => 403,
                ConflictException => 409,
                _ => 400
            };
            await Write(context, status, new ErrorResponse(ex.Message, ex.Code));
        }
        catch (UnauthorizedAccessException ex)
        {
            await Write(context, 401, new ErrorResponse(ex.Message, null));
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await Write(context, 409, new ErrorResponse("Resource already exists", null));
        }
        catch (DbUpdateConcurrencyException)
        {
            await Write(context, 409, new ErrorResponse("The resource was modified by another request", null));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception");
            await Write(context, 500, env.IsDevelopment()
                ? new { error = ex.Message, details = ex.InnerException?.Message }
                : new { error = "Internal server error" });
        }
    }

    private static Task Write(HttpContext context, int status, object body)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(body);
    }
}