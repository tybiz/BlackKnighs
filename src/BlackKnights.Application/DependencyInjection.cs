using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using BlackKnights.Application.Behaviors;
using BlackKnights.Application.Game;
using BlackKnights.Domain.Ranking;

namespace BlackKnights.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        // Handlers are wired at compile time by the Mediator source generator in this project.
        // Scoped, because handlers depend on scoped repositories (DbContext).
        services.AddMediator(options =>
        {
            options.ServiceLifetime = ServiceLifetime.Scoped;
            options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
        });

        services.Configure<GameSettings>(configuration.GetSection(GameSettings.SectionName));
        services.Configure<RankingSettings>(configuration.GetSection(RankingSettings.SectionName));
        services.AddSingleton(sp => new RankTable(sp.GetRequiredService<IOptions<RankingSettings>>().Value.Tiers));
        services.TryAddSingleton(TimeProvider.System);

        // Live matches are held in memory by this instance.
        services.AddSingleton<PlayerPresence>();
        services.AddSingleton<MatchRunner>();
        services.AddSingleton<Matchmaker>();
        services.AddScoped<MatchFactory>();

        return services;
    }
}
