using BlackKnights.Application;
using BlackKnights.Application.Game;
using BlackKnights.Application.Interfaces;
using Mediator;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace BlackKnights.Server.Tests;

/// <summary>The real Application services (Mediator, handlers, runner) with in-memory fakes around them.</summary>
internal sealed class TestHost : IAsyncDisposable
{
    readonly ServiceProvider _services;

    public TestHost(Dictionary<string, string?>? settings = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Game:StartDelaySeconds"] = "0" })
            .AddInMemoryCollection(settings ?? [])
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<TimeProvider>(Time);
        services.AddApplication(configuration);
        services.AddSingleton<IGameContent>(TestContent.Instance);
        services.AddSingleton<IMatchNotifier>(Notifier);
        services.AddSingleton<IUserRepository>(Users);
        services.AddSingleton<IPlayerProfileRepository>(Profiles);
        services.AddSingleton<IMatchRecordRepository>(Matches);
        services.AddSingleton<IMatchReplayRepository>(Matches);
        services.AddSingleton<IMatchmakingQueue>(Queue);
        services.AddSingleton<IPrivateLobbyStore>(Lobbies);
        _services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
    public FakeNotifier Notifier { get; } = new();
    public FakeUsers Users { get; } = new();
    public FakeProfiles Profiles { get; } = new();
    public FakeMatches Matches { get; } = new();
    public FakeQueue Queue { get; } = new();
    public FakeLobbies Lobbies { get; } = new();

    public MatchRunner Runner => _services.GetRequiredService<MatchRunner>();
    public Matchmaker Matchmaker => _services.GetRequiredService<Matchmaker>();

    public async Task<T> SendAsync<T>(IRequest<T> request)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request);
    }

    /// <summary>Advances time in ticks of the default rules and runs the match loop each time.</summary>
    public async Task TickAsync(int ticks = 1)
    {
        for (var i = 0; i < ticks; i++)
        {
            Time.Advance(TimeSpan.FromMilliseconds(50));
            await Runner.TickAsync(CancellationToken.None);
        }
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();
}
