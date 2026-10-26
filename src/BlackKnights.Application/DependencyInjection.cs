using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using BlackKnights.Application.Behaviors;

namespace BlackKnights.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        // Handlers are wired at compile time by the Mediator source generator in this project.
        // Scoped, because handlers depend on scoped repositories (DbContext).
        services.AddMediator(options =>
        {
            options.ServiceLifetime = ServiceLifetime.Scoped;
            options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
        });

        return services;
    }
}
