using System.Net;
using System.Net.Http.Json;
using BlackKnights.Application.Models;
using BlackKnights.Core;
using BlackKnights.Core.Cards;
using BlackKnights.Domain.Entities;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using BlackKnights.Contracts;

namespace BlackKnights.Api.IntegrationTests;

/// <summary>
/// End-to-end tests against a running stack (<c>docker compose up</c>), skipped unless <c>BK_API_URL</c> is set.
/// One class, so the tests run one after another and queued players can't be paired across tests.
/// </summary>
public class GameHubTests
{
    public GameHubTests() =>
        Assert.SkipUnless(TestPlayer.ApiUrl is not null, "Set BK_API_URL (e.g. http://localhost:8081) to run against a running stack.");

    [Fact]
    public async Task Casual_match_plays_commands_ends_by_forfeit_and_has_a_replay()
    {
        await using var alice = await TestPlayer.CreateAsync();
        await using var bob = await TestPlayer.CreateAsync();

        await alice.Hub.InvokeAsync("JoinQueue", MatchMode.Casual, "spyglass", TestContext.Current.CancellationToken);
        await bob.Hub.InvokeAsync("JoinQueue", MatchMode.Casual, "diamond", TestContext.Current.CancellationToken);
        var aliceMatch = await TestPlayer.NextAsync(alice.Found);
        var bobMatch = await TestPlayer.NextAsync(bob.Found);
        Assert.Equal(aliceMatch.MatchId, bobMatch.MatchId);
        Assert.NotEqual(aliceMatch.YourIndex, bobMatch.YourIndex);
        var matchId = aliceMatch.MatchId;

        var first = await TestPlayer.NextAsync(alice.Views);
        Assert.Equal(2, first.View.You.Hand.Count);
        Assert.Equal("diamond", first.View.Opponent.KnightId);

        await alice.Hub.InvokeAsync("SendCommand", matchId, (Command)new DrawCommand(), TestContext.Current.CancellationToken);
        await TestPlayer.NextAsync(alice.Views, v => v.View.You.Hand.Count == 3);
        await TestPlayer.NextAsync(bob.Views, v => v.View.Opponent.HandCount == 3);

        await bob.Hub.InvokeAsync("SendCommand", matchId, (Command)new PlayCommand(new CardId(99999)), TestContext.Current.CancellationToken);
        var rejected = await TestPlayer.NextAsync(bob.Rejections);
        Assert.Equal(RejectionReason.CardNotInHand, rejected.Reason);
        Assert.IsType<PlayCommand>(rejected.Command);

        await alice.Hub.InvokeAsync("Forfeit", matchId, TestContext.Current.CancellationToken);
        var aliceEnd = await TestPlayer.NextAsync(alice.Ended);
        var bobEnd = await TestPlayer.NextAsync(bob.Ended);
        Assert.Equal(MatchOutcome.Loss, aliceEnd.Outcome);
        Assert.Equal(MatchOutcome.Win, bobEnd.Outcome);
        Assert.Equal(MatchEndReason.Forfeit, bobEnd.Result.Reason);
        Assert.Null(bobEnd.RatingAfter);

        var history = await alice.Http.GetFromJsonAsync<List<MatchHistoryEntry>>("/matches/me", TestPlayer.Json, TestContext.Current.CancellationToken);
        var entry = Assert.Single(history!);
        Assert.Equal(matchId, entry.MatchId);
        Assert.Equal(MatchOutcome.Loss, entry.Outcome);
        Assert.Equal(bob.Username, entry.OpponentUsername);
        Assert.True(entry.ReplayAvailable);

        var replayJson = await bob.Http.GetByteArrayAsync($"/matches/{matchId}/replay", TestContext.Current.CancellationToken);
        var replay = MatchReplayer.Replay(MatchLogSerializer.Deserialize(replayJson));
        Assert.Equal(new MatchResult(bobMatch.YourIndex, MatchEndReason.Forfeit), replay.State.Result);
        Assert.Contains(replay.Log.Commands, c => c.Command.Command is DrawCommand);
    }

    [Fact]
    public async Task Ranked_win_raises_the_winners_rating()
    {
        await using var carol = await TestPlayer.CreateAsync();
        await using var dave = await TestPlayer.CreateAsync();

        await carol.Hub.InvokeAsync("JoinQueue", MatchMode.Ranked, "ace", TestContext.Current.CancellationToken);
        await dave.Hub.InvokeAsync("JoinQueue", MatchMode.Ranked, "spyglass", TestContext.Current.CancellationToken);
        var match = await TestPlayer.NextAsync(dave.Found);
        await TestPlayer.NextAsync(carol.Found);
        Assert.Equal(MatchMode.Ranked, match.Mode);

        await dave.Hub.InvokeAsync("Forfeit", match.MatchId, TestContext.Current.CancellationToken);
        var carolEnd = await TestPlayer.NextAsync(carol.Ended);
        var daveEnd = await TestPlayer.NextAsync(dave.Ended);

        Assert.True(carolEnd.RatingAfter > carolEnd.RatingBefore);
        Assert.True(daveEnd.RatingAfter < daveEnd.RatingBefore);
        var profile = await carol.Http.GetFromJsonAsync<PlayerProfileResponse>("/players/me", TestPlayer.Json, TestContext.Current.CancellationToken);
        Assert.Equal(1, profile!.RankedWins);
        Assert.Equal(carolEnd.RatingAfter, profile.Rating);
        Assert.Equal(carolEnd.Rank, profile.Rank);
    }

    [Fact]
    public async Task Private_match_with_code_observer_and_reconnect()
    {
        await using var host = await TestPlayer.CreateAsync();
        await using var guest = await TestPlayer.CreateAsync();
        await using var watcher = await TestPlayer.CreateAsync();

        var code = await host.Hub.InvokeAsync<string>("CreatePrivateMatch", "diamond", TestContext.Current.CancellationToken);
        Assert.Matches("^[A-Z2-9]{6}$", code);
        var matchId = await guest.Hub.InvokeAsync<Guid>("JoinPrivateMatch", code.ToLowerInvariant(), "ace", TestContext.Current.CancellationToken);
        Assert.Equal(matchId, (await TestPlayer.NextAsync(host.Found)).MatchId);
        Assert.Equal(MatchMode.Private, (await TestPlayer.NextAsync(guest.Found)).Mode);

        var live = await watcher.Http.GetFromJsonAsync<List<LiveMatchDto>>("/matches/live", TestPlayer.Json, TestContext.Current.CancellationToken);
        Assert.DoesNotContain(live!, m => m.MatchId == matchId);

        var observed = await watcher.Hub.InvokeAsync<ObserverView>("Observe", matchId, TestContext.Current.CancellationToken);
        Assert.Equal(2, observed.Players.Count);
        await TestPlayer.NextAsync(watcher.ObserverViews, v => v.MatchId == matchId);

        await host.DisconnectAsync();
        await host.ConnectAsync();
        var resumed = await TestPlayer.NextAsync(host.Found);
        Assert.Equal(matchId, resumed.MatchId);
        await TestPlayer.NextAsync(host.Views, v => v.MatchId == matchId);

        await guest.Hub.InvokeAsync("Forfeit", matchId, TestContext.Current.CancellationToken);
        var watched = await TestPlayer.NextAsync(watcher.Ended);
        Assert.Null(watched.YourIndex);
        Assert.Equal(MatchEndReason.Forfeit, watched.Result.Reason);
        Assert.Equal(MatchOutcome.Win, (await TestPlayer.NextAsync(host.Ended)).Outcome);

        var replay = await watcher.Http.GetAsync($"/matches/{matchId}/replay", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Forbidden, replay.StatusCode);
    }

    [Fact]
    public async Task Hub_errors_carry_machine_readable_codes()
    {
        await using var erin = await TestPlayer.CreateAsync();

        var unknownKnight = await Assert.ThrowsAsync<HubException>(() =>
            erin.Hub.InvokeAsync("JoinQueue", MatchMode.Casual, "nobody", TestContext.Current.CancellationToken));
        Assert.Contains("unknown_knight:", unknownKnight.Message);

        var noLobby = await Assert.ThrowsAsync<HubException>(() =>
            erin.Hub.InvokeAsync<Guid>("JoinPrivateMatch", "ZZZZZZ", "ace", TestContext.Current.CancellationToken));
        Assert.Contains("lobby_not_found:", noLobby.Message);

        await erin.Hub.InvokeAsync("JoinQueue", MatchMode.Casual, "ace", TestContext.Current.CancellationToken);
        var twice = await Assert.ThrowsAsync<HubException>(() =>
            erin.Hub.InvokeAsync("CreatePrivateMatch", "ace", TestContext.Current.CancellationToken));
        Assert.Contains("already_queued:", twice.Message);
        await erin.Hub.InvokeAsync("LeaveQueue", TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Content_is_public()
    {
        using var http = new HttpClient { BaseAddress = new Uri(TestPlayer.ApiUrl!) };

        var content = await http.GetFromJsonAsync<GameContentResponse>("/content", TestPlayer.Json, TestContext.Current.CancellationToken);

        Assert.Equal(21, content!.Rules.Target);
        Assert.Contains(content.Knights, k => k.Id == "spyglass");
    }
}
