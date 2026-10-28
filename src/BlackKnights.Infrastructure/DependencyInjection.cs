using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using BlackKnights.Infrastructure.Security;
using BlackKnights.Application.Interfaces;
using BlackKnights.Infrastructure.Email;
using BlackKnights.Infrastructure.Game;
using BlackKnights.Infrastructure.Persistence;
using BlackKnights.Infrastructure.Persistence.Repositories;
using StackExchange.Redis;

namespace BlackKnights.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var postgres = configuration.GetConnectionString("DefaultConnection")
                       ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");
        var redis = configuration["Redis:ConnectionString"]
                    ?? throw new InvalidOperationException("Redis:ConnectionString is not configured.");

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseNpgsql(postgres).UseSnakeCaseNamingConvention();
            options.ConfigureWarnings(w => w.Ignore(
                CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning));
        });

        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

        services.AddSingleton<IRefreshTokenService, RedisRefreshTokenService>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IPlayerProfileRepository, PlayerProfileRepository>();
        services.AddScoped<IMatchRecordRepository, MatchRecordRepository>();
        services.AddScoped<IMatchReplayRepository, MatchReplayRepository>();

        services.AddSingleton<IConnectionMultiplexer>(
            ConnectionMultiplexer.Connect(redis));

        //Email + verification codes
        services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));
        services.Configure<VerificationCodeSettings>(configuration.GetSection(VerificationCodeSettings.SectionName));
        services.AddSingleton<IVerificationCodeGenerator, VerificationCodeGenerator>();
        services.AddSingleton<IVerificationCodeStore, RedisVerificationCodeStore>();
        services.AddSingleton<SmtpEmailService>();
        services.AddSingleton<EmailQueue>();
        services.AddSingleton<IEmailService, QueuedEmailService>();
        services.AddHostedService<EmailSenderWorker>();

        //Game: content, matchmaking queue and lobbies in Redis, match loop
        services.AddSingleton<IGameContent, FileGameContent>();
        services.AddSingleton<IMatchmakingQueue, RedisMatchmakingQueue>();
        services.AddSingleton<IPrivateLobbyStore, RedisPrivateLobbyStore>();
        services.AddHostedService<MatchLoopWorker>();
        services.AddHostedService<MatchmakingWorker>();
        services.AddHostedService<ReplayCleanupWorker>();

        return services;
    }
}