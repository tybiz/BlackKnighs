using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using BlackKnights.Contracts;
using BlackKnights.Core;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace BlackKnights.Client.Online;

public enum ConnectionStatus { Disconnected, Connecting, Connected, Reconnecting }

/// <summary>An error the game server reported for a hub call; <see cref="Code"/> as listed in docs/server.md.</summary>
public sealed class GameServerException(string? code, string message, Exception? inner = null) : Exception(message, inner)
{
    public string? Code { get; } = code;
}

/// <summary>
/// Real-time connection to the game server: queue, private matches, observing, and routing of match
/// messages to <see cref="OnlineSession"/>s. Reconnects automatically; the server then resends the
/// running match, which continues in the same session object.
/// </summary>
/// <remarks>
/// Call <see cref="Update"/> every frame from the main thread: connection events (<see cref="MatchStarted"/>,
/// <see cref="StatusChanged"/>, <see cref="Error"/>) are raised there. Sessions have their own Update.
/// </remarks>
public sealed class GameConnection : IAsyncDisposable
{
    static readonly JsonSerializerOptions CommandJson = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    readonly HubConnection _hub;
    readonly ConcurrentQueue<Action> _inbox = new();
    readonly ConcurrentDictionary<Guid, OnlineSession> _sessions = new();
    readonly ConcurrentDictionary<Guid, ObserverSession> _observers = new();

    public GameConnection(ApiClient api)
    {
        _hub = new HubConnectionBuilder()
            .WithUrl(new Uri(api.BaseAddress, IGameHub.Path), options =>
                options.AccessTokenProvider = async () => await api.GetAccessTokenAsync())
            .WithAutomaticReconnect()
            .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .Build();

        // SignalR invokes handlers one at a time, in order, on a background thread.
        _hub.On<MatchFoundDto>(nameof(IGameClient.MatchFound), OnMatchFound);
        _hub.On<MatchViewMessage>(nameof(IGameClient.MatchView), m => SessionOf(m.MatchId)?.ReceiveView(m.View));
        _hub.On<MatchEventsMessage>(nameof(IGameClient.MatchEvents), m =>
        {
            SessionOf(m.MatchId)?.ReceiveEvents(m.Events);
            _observers.GetValueOrDefault(m.MatchId)?.ReceiveEvents(m.Events);
        });
        _hub.On<CommandRejectedMessage>(nameof(IGameClient.CommandRejected), m => SessionOf(m.MatchId)?.ReceiveRejection(m.Command, m.Reason));
        _hub.On<ObserverViewMessage>(nameof(IGameClient.ObserverView), m => _observers.GetValueOrDefault(m.MatchId)?.ReceiveView(m.View));
        _hub.On<MatchEndedDto>(nameof(IGameClient.MatchEnded), OnMatchEnded);

        _hub.Reconnecting += _ => SetStatusLater(ConnectionStatus.Reconnecting);
        _hub.Reconnected += _ => SetStatusLater(ConnectionStatus.Connected);
        _hub.Closed += _ => SetStatusLater(ConnectionStatus.Disconnected);
    }

    public ConnectionStatus Status { get; private set; }

    /// <summary>The match you're playing, if any.</summary>
    public OnlineSession? CurrentMatch => _sessions.Values.FirstOrDefault(s => !s.IsFinished);

    public event Action<ConnectionStatus>? StatusChanged;

    /// <summary>A match was found (queue or private match). Not raised again when reconnecting to it.</summary>
    public event Action<OnlineSession>? MatchStarted;

    /// <summary>A background hub call failed (e.g. sending a command).</summary>
    public event Action<GameServerException>? Error;

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        SetStatus(ConnectionStatus.Connecting);
        try
        {
            await _hub.StartAsync(cancellationToken);
            SetStatus(ConnectionStatus.Connected);
        }
        catch
        {
            SetStatus(ConnectionStatus.Disconnected);
            throw;
        }
    }

    public async Task DisconnectAsync()
    {
        await _hub.StopAsync();
        SetStatus(ConnectionStatus.Disconnected);
    }

    /// <summary>Raises queued connection events; call every frame from the main thread.</summary>
    public void Update()
    {
        while (_inbox.TryDequeue(out var action))
            action();
    }

    // ---- Hub calls (all throw GameServerException with the server's error code) ----

    public Task JoinQueueAsync(MatchMode mode, string knightId) => InvokeAsync(nameof(IGameHub.JoinQueue), mode, knightId);

    public Task LeaveQueueAsync() => InvokeAsync(nameof(IGameHub.LeaveQueue));

    /// <returns>The invite code to give to the opponent.</returns>
    public Task<string> CreatePrivateMatchAsync(string knightId) => InvokeAsync<string>(nameof(IGameHub.CreatePrivateMatch), knightId);

    /// <summary>Joins by invite code; <see cref="MatchStarted"/> follows.</summary>
    public Task JoinPrivateMatchAsync(string code, string knightId) => InvokeAsync<Guid>(nameof(IGameHub.JoinPrivateMatch), code, knightId);

    public Task CancelPrivateMatchAsync() => InvokeAsync(nameof(IGameHub.CancelPrivateMatch));

    /// <summary>Starts watching a live match (ids from <c>ApiClient.GetLiveMatchesAsync</c>). Dispose the session to stop.</summary>
    public async Task<ObserverSession> ObserveAsync(Guid matchId)
    {
        var view = await InvokeAsync<ObserverView>(nameof(IGameHub.Observe), matchId);
        var session = new ObserverSession(this, matchId, view);
        _observers[matchId] = session;
        return session;
    }

    public async ValueTask DisposeAsync() => await _hub.DisposeAsync();

    /// <summary>
    /// The command goes as JSON serialized as <see cref="Command"/>, so it always carries its <c>"type"</c>; some
    /// SignalR client versions serialize arguments by their runtime type, which leaves it out.
    /// </summary>
    internal void SendCommand(Guid matchId, Command command) =>
        _ = RunInBackgroundAsync(() => InvokeAsync(nameof(IGameHub.SendCommand), matchId, JsonSerializer.SerializeToElement(command, CommandJson)));

    internal void StopObserving(Guid matchId)
    {
        _observers.TryRemove(matchId, out _);
        _ = RunInBackgroundAsync(() => InvokeAsync(nameof(IGameHub.StopObserving), matchId));
    }

    void OnMatchFound(MatchFoundDto match)
    {
        // After a reconnect the server resends MatchFound for the running match: keep the same session.
        if (_sessions.ContainsKey(match.MatchId)) return;
        var session = new OnlineSession(this, match);
        _sessions[match.MatchId] = session;
        _inbox.Enqueue(() => MatchStarted?.Invoke(session));
    }

    void OnMatchEnded(MatchEndedDto ended)
    {
        if (ended.YourIndex is null)
        {
            if (_observers.TryRemove(ended.MatchId, out var observer)) observer.ReceiveEnd(ended.Result);
            return;
        }
        if (_sessions.TryRemove(ended.MatchId, out var session)) session.ReceiveEnd(ended);
    }

    OnlineSession? SessionOf(Guid matchId) => _sessions.GetValueOrDefault(matchId);

    async Task RunInBackgroundAsync(Func<Task> call)
    {
        try
        {
            await call();
        }
        catch (GameServerException ex)
        {
            _inbox.Enqueue(() => Error?.Invoke(ex));
        }
        catch (Exception ex)
        {
            _inbox.Enqueue(() => Error?.Invoke(new GameServerException(null, ex.Message, ex)));
        }
    }

    async Task InvokeAsync(string method, params object?[] args)
    {
        try
        {
            await _hub.InvokeCoreAsync(method, args);
        }
        catch (HubException ex)
        {
            throw ToServerException(ex);
        }
    }

    async Task<T> InvokeAsync<T>(string method, params object?[] args)
    {
        try
        {
            return await _hub.InvokeCoreAsync<T>(method, args);
        }
        catch (HubException ex)
        {
            throw ToServerException(ex);
        }
    }

    static GameServerException ToServerException(HubException ex)
    {
        var (code, message) = HubErrors.Parse(ex.Message);
        return new GameServerException(code, message, ex);
    }

    void SetStatus(ConnectionStatus status)
    {
        if (Status == status) return;
        Status = status;
        _inbox.Enqueue(() => StatusChanged?.Invoke(status));
    }

    Task SetStatusLater(ConnectionStatus status)
    {
        SetStatus(status);
        return Task.CompletedTask;
    }
}
