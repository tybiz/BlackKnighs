using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using BlackKnights.Client.Online;
using BlackKnights.Client.Sessions;
using BlackKnights.Core;

namespace BlackKnights.Client.Tests;

/// <summary>
/// The client library against a running stack (<c>docker compose up</c>), driven the way a game loop drives it:
/// Update every frame on one thread. Skipped unless <c>BK_API_URL</c> is set.
/// </summary>
public partial class OnlineSessionTests
{
    static readonly string? ApiUrl = Environment.GetEnvironmentVariable("BK_API_URL");
    static readonly string MailpitUrl = Environment.GetEnvironmentVariable("BK_MAILPIT_URL") ?? "http://localhost:8026";

    public OnlineSessionTests() =>
        Assert.SkipUnless(ApiUrl is not null, "Set BK_API_URL (e.g. http://localhost:8081) to run against a running stack.");

    sealed class Player : IAsyncDisposable
    {
        public required ApiClient Api { get; init; }
        public required GameConnection Connection { get; init; }
        public OnlineSession? Match { get; set; }
        public Recorder? Recorder { get; set; }

        public void Frame()
        {
            Connection.Update();
            Match?.Update(TimeSpan.FromMilliseconds(20));
        }

        public async ValueTask DisposeAsync()
        {
            await Connection.DisposeAsync();
            Api.Dispose();
        }
    }

    [Fact]
    public async Task Queue_match_commands_forfeit_and_replay()
    {
        await using var alice = await NewPlayerAsync();
        await using var bob = await NewPlayerAsync();

        await alice.Connection.JoinQueueAsync(MatchMode.Casual, "spyglass");
        await bob.Connection.JoinQueueAsync(MatchMode.Casual, "diamond");
        await PumpUntil(() => alice.Match is not null && bob.Match is not null, alice, bob);
        Assert.Equal(alice.Match!.MatchId, bob.Match!.MatchId);
        Assert.Equal(["spyglass", "diamond"], alice.Match.Players.OrderBy(p => p.KnightId == "diamond").Select(p => p.KnightId));

        await PumpUntil(() => alice.Match.View is not null, alice, bob);
        Assert.Equal(2, alice.Match.View!.You.Hand.Count);
        Assert.True(alice.Match.SecondsUntil(alice.Match.View.PhaseEndTick) > 20);

        alice.Match.Send(new DrawCommand());
        await PumpUntil(() => alice.Match.View!.You.Hand.Count == 3, alice, bob);

        bob.Match.Send(new PlayCommand(new Core.Cards.CardId(99999)));
        await PumpUntil(() => bob.Recorder!.Rejections.Count > 0, alice, bob);
        Assert.Equal(RejectionReason.CardNotInHand, bob.Recorder!.Rejections[0].Reason);

        alice.Match.Forfeit();
        await PumpUntil(() => alice.Match.IsFinished && bob.Match.IsFinished, alice, bob);
        Assert.Equal(MatchOutcome.Loss, alice.Match.Result!.Outcome);
        Assert.Equal(MatchOutcome.Win, bob.Match.Result!.Outcome);
        Assert.Null(alice.Connection.CurrentMatch);

        var history = await alice.Api.GetMatchHistoryAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(alice.Match.MatchId, history[0].MatchId);

        var replay = ReplaySession.FromJson(await bob.Api.GetReplayAsync(bob.Match.MatchId, TestContext.Current.CancellationToken));
        replay.Update(TimeSpan.Zero);
        replay.Update(TimeSpan.FromHours(1));
        Assert.Equal(bob.Match.Result.Result, replay.Result!.Result);
    }

    [Fact]
    public async Task Server_errors_carry_their_code()
    {
        await using var erin = await NewPlayerAsync();

        var error = await Assert.ThrowsAsync<GameServerException>(() => erin.Connection.JoinQueueAsync(MatchMode.Casual, "nobody"));

        Assert.Equal("unknown_knight", error.Code);
    }

    static async Task<Player> NewPlayerAsync()
    {
        var api = new ApiClient(new Uri(ApiUrl!));
        var username = "cl" + Guid.NewGuid().ToString("N")[..10];
        var email = $"{username}@blackknights.local";
        await api.RegisterAsync(username, email, $"Cl-{Guid.NewGuid().ToString("N")[..20]}A1!");
        await api.ConfirmEmailAsync(email, await ReadCodeAsync(email));

        var connection = new GameConnection(api);
        var player = new Player { Api = api, Connection = connection };
        connection.MatchStarted += session =>
        {
            player.Match = session;
            player.Recorder = new Recorder(session);
        };
        await connection.ConnectAsync();
        return player;
    }

    /// <summary>Runs "frames" until the condition holds, like a game loop.</summary>
    static async Task PumpUntil(Func<bool> condition, params Player[] players)
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException("Condition not met in time.");
            foreach (var player in players) player.Frame();
            await Task.Delay(20);
        }
    }

    static async Task<string> ReadCodeAsync(string email)
    {
        using var mailpit = new HttpClient { BaseAddress = new Uri(MailpitUrl) };
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            var search = await mailpit.GetFromJsonAsync<JsonElement>($"/api/v1/search?query=to:{Uri.EscapeDataString(email)}");
            if (search.GetProperty("messages").GetArrayLength() > 0)
            {
                var id = search.GetProperty("messages")[0].GetProperty("ID").GetString();
                var message = await mailpit.GetFromJsonAsync<JsonElement>($"/api/v1/message/{id}");
                return SixDigits().Match(message.GetProperty("Text").GetString()!).Value;
            }
            await Task.Delay(250);
        }
        throw new TimeoutException($"No confirmation email for {email}.");
    }

    [GeneratedRegex(@"\b\d{6}\b")]
    private static partial Regex SixDigits();
}
