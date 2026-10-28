using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using BlackKnights.Api.Hubs;
using BlackKnights.Application.Models;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using BlackKnights.Contracts;

namespace BlackKnights.Api.IntegrationTests;

/// <summary>
/// A registered, logged-in player connected to the game hub, the way a real client does it.
/// Needs a running stack: <c>BK_API_URL</c> (e.g. http://localhost:8081) and optionally <c>BK_MAILPIT_URL</c>.
/// </summary>
internal sealed partial class TestPlayer : IAsyncDisposable
{
    public static readonly string? ApiUrl = Environment.GetEnvironmentVariable("BK_API_URL")?.TrimEnd('/');
    static readonly string MailpitUrl = (Environment.GetEnvironmentVariable("BK_MAILPIT_URL") ?? "http://localhost:8026").TrimEnd('/');
    static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    TestPlayer(Guid id, string username, string token)
    {
        Id = id;
        Username = username;
        Token = token;
        Http = new HttpClient { BaseAddress = new Uri(ApiUrl!) };
        Http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public Guid Id { get; }
    public string Username { get; }
    public string Token { get; }
    public HttpClient Http { get; }
    public HubConnection Hub { get; private set; } = null!;

    public Channel<MatchFoundDto> Found { get; } = Channel.CreateUnbounded<MatchFoundDto>();
    public Channel<MatchViewMessage> Views { get; } = Channel.CreateUnbounded<MatchViewMessage>();
    public Channel<ObserverViewMessage> ObserverViews { get; } = Channel.CreateUnbounded<ObserverViewMessage>();
    public Channel<CommandRejectedMessage> Rejections { get; } = Channel.CreateUnbounded<CommandRejectedMessage>();
    public Channel<MatchEndedDto> Ended { get; } = Channel.CreateUnbounded<MatchEndedDto>();

    public static async Task<TestPlayer> CreateAsync()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl!) };
        var username = "it" + Guid.NewGuid().ToString("N")[..10];
        var email = $"{username}@blackknights.local";
        var password = $"It-{Guid.NewGuid().ToString("N")[..20]}A1!";

        var register = await http.PostAsJsonAsync("/auth/register", new { email, username, password });
        register.EnsureSuccessStatusCode();
        var user = await register.Content.ReadFromJsonAsync<JsonElement>();

        var code = await ReadConfirmationCodeAsync(email);
        var confirm = await http.PostAsJsonAsync("/auth/confirm-email", new { email, code });
        confirm.EnsureSuccessStatusCode();
        var auth = (await confirm.Content.ReadFromJsonAsync<AuthResponse>(Json))!;

        var player = new TestPlayer(Guid.Empty, username, auth.AccessToken);
        var profile = (await player.Http.GetFromJsonAsync<PlayerProfileResponse>("/players/me", Json))!;
        var withId = new TestPlayer(profile.UserId, username, auth.AccessToken);
        player.Http.Dispose();
        await withId.ConnectAsync();
        return withId;
    }

    public async Task ConnectAsync()
    {
        Hub = new HubConnectionBuilder()
            .WithUrl($"{ApiUrl}/hubs/game", options => options.AccessTokenProvider = () => Task.FromResult<string?>(Token))
            .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .Build();
        Hub.On<MatchFoundDto>(nameof(IGameClient.MatchFound), m => Found.Writer.TryWrite(m));
        Hub.On<MatchViewMessage>(nameof(IGameClient.MatchView), m => Views.Writer.TryWrite(m));
        Hub.On<ObserverViewMessage>(nameof(IGameClient.ObserverView), m => ObserverViews.Writer.TryWrite(m));
        Hub.On<CommandRejectedMessage>(nameof(IGameClient.CommandRejected), m => Rejections.Writer.TryWrite(m));
        Hub.On<MatchEndedDto>(nameof(IGameClient.MatchEnded), m => Ended.Writer.TryWrite(m));
        await Hub.StartAsync();
    }

    public async Task DisconnectAsync() => await Hub.DisposeAsync();

    /// <summary>Waits for the first message matching the predicate, skipping others.</summary>
    public static async Task<T> NextAsync<T>(Channel<T> channel, Func<T, bool>? predicate = null)
    {
        using var cts = new CancellationTokenSource(Timeout);
        while (true)
        {
            var message = await channel.Reader.ReadAsync(cts.Token);
            if (predicate is null || predicate(message))
                return message;
        }
    }

    static async Task<string> ReadConfirmationCodeAsync(string email)
    {
        using var mailpit = new HttpClient { BaseAddress = new Uri(MailpitUrl) };
        var deadline = DateTime.UtcNow + Timeout;
        while (DateTime.UtcNow < deadline)
        {
            var search = await mailpit.GetFromJsonAsync<JsonElement>($"/api/v1/search?query=to:{Uri.EscapeDataString(email)}");
            var messages = search.GetProperty("messages");
            if (messages.GetArrayLength() > 0)
            {
                var id = messages[0].GetProperty("ID").GetString();
                var message = await mailpit.GetFromJsonAsync<JsonElement>($"/api/v1/message/{id}");
                return SixDigits().Match(message.GetProperty("Text").GetString()!).Value;
            }
            await Task.Delay(250);
        }
        throw new TimeoutException($"No confirmation email for {email}.");
    }

    [GeneratedRegex(@"\b\d{6}\b")]
    private static partial Regex SixDigits();

    public async ValueTask DisposeAsync()
    {
        if (Hub is not null) await Hub.DisposeAsync();
        Http.Dispose();
    }
}
