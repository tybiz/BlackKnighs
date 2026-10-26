using BlackKnights.Api.Models;

namespace BlackKnights.Api.Extensions;

public static class OpenApiExtensions
{
    public static RouteHandlerBuilder ProducesErrors(this RouteHandlerBuilder builder, params int[] statusCodes)
    {
        foreach (var statusCode in statusCodes)
            builder.Produces<ErrorResponse>(statusCode);

        return builder;
    }
}
