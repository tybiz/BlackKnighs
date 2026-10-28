using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

namespace BlackKnights.Api.Extensions;

public static class OpenApiSetup
{
    private const string BearerScheme = "Bearer";

    private static readonly (string Name, string Description)[] Tags =
    [
        ("Auth", "Registration, login, tokens, email confirmation and password reset."),
        ("Users", "The logged-in user's profile and email change."),
        ("Game", "Rules and knights. Matches themselves run over the SignalR hub at `/hubs/game`."),
        ("Players", "Ratings, ranks and statistics."),
        ("Matches", "Match history, live matches and replays.")
    ];

    public static IServiceCollection AddBlackKnightsOpenApi(this IServiceCollection services)
    {
        return services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, context, ct) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Black Knights API",
                    Version = "v1",
                    Description = "Log in with `POST /auth/login` and send the access token as `Authorization: Bearer <token>`. " +
                                  "Errors are returned as `{ error, code, errors }`."
                };

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
                {
                    [BearerScheme] = new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.Http,
                        Scheme = "bearer",
                        BearerFormat = "JWT",
                        Description = "Access token from `POST /auth/login`, valid for 15 minutes."
                    }
                };

                document.Tags = new HashSet<OpenApiTag>(
                    Tags.Select(t => new OpenApiTag { Name = t.Name, Description = t.Description }));
                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operation, context, ct) =>
            {
                var metadata = context.Description.ActionDescriptor.EndpointMetadata;
                if (!metadata.OfType<IAuthorizeData>().Any() || metadata.OfType<IAllowAnonymous>().Any())
                    return Task.CompletedTask;

                operation.Security ??= [];
                operation.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = []
                });

                operation.Responses ??= new OpenApiResponses();
                operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Missing or expired access token." });
                return Task.CompletedTask;
            });
        });
    }
}
