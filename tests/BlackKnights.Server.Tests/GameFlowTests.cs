using BlackKnights.Application.Features.Game.Commands;
using BlackKnights.Application.Features.Game.Queries;
using BlackKnights.Application.Game;
using BlackKnights.Core;
using BlackKnights.Domain.Entities;
using BlackKnights.Domain.Exceptions;
using FluentValidation;

namespace BlackKnights.Server.Tests;

/// <summary>Queue → match → result through the real Mediator handlers and match runner.</summary>
public class GameFlowTests
{
    [Fact]
    public async Task Queued_players_get_matched_and_a_ranked_forfeit_updates_ratings()
    {
        await using var host = new TestHost();
        var alice = host.Users.Add("alice");
        var bob = host.Users.Add("bob");

        await host.SendAsync(new JoinQueueCommand { UserId = alice.Id, Mode = MatchMode.Ranked, KnightId = "spyglass" });
        await host.SendAsync(new JoinQueueCommand { UserId = bob.Id, Mode = MatchMode.Ranked, KnightId = "ace" });
        await host.Matchmaker.TickAsync(CancellationToken.None);

        Assert.Empty(host.Queue.Entries);
        Assert.Equal(2, host.Notifier.Found.Count);
        var session = host.Runner.FindByUser(alice.Id)!;
        Assert.Same(session, host.Runner.FindByUser(bob.Id));

        await host.TickAsync();
        Assert.Contains(host.Notifier.Views, v => v.UserId == alice.Id);
        Assert.NotEmpty(host.Notifier.ObserverViews);

        host.Runner.Submit(alice.Id, session.Id, new ForfeitCommand());
        await host.TickAsync();
        await host.Notifier.ObserversEnded.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        var aliceEnd = host.Notifier.Ended.Single(e => e.UserId == alice.Id).Result;
        var bobEnd = host.Notifier.Ended.Single(e => e.UserId == bob.Id).Result;
        Assert.Equal(MatchOutcome.Loss, aliceEnd.Outcome);
        Assert.Equal(MatchOutcome.Win, bobEnd.Outcome);
        Assert.True(bobEnd.RatingAfter > bobEnd.RatingBefore);
        Assert.True(aliceEnd.RatingAfter < aliceEnd.RatingBefore);

        var record = host.Matches.Records[session.Id];
        Assert.Equal(MatchMode.Ranked, record.Mode);
        Assert.Equal("Forfeit", record.EndReason);
        Assert.Equal(1, host.Profiles.Profiles[bob.Id].RankedWins);
        Assert.False(host.Runner.IsInMatch(alice.Id));

        var replayJson = await host.SendAsync(new GetReplayQuery { UserId = bob.Id, MatchId = session.Id });
        var replay = MatchReplayer.Replay(MatchLogSerializer.Deserialize(replayJson));
        Assert.Equal(MatchEndReason.Forfeit, replay.State.Result!.Reason);
    }

    [Fact]
    public async Task Casual_results_do_not_touch_the_rating()
    {
        await using var host = new TestHost();
        var alice = host.Users.Add("alice");
        var bob = host.Users.Add("bob");
        var session = await StartAsync(host, MatchMode.Casual, alice, bob);

        host.Runner.Submit(bob.Id, session.Id, new ForfeitCommand());
        await host.TickAsync(2);
        await host.Notifier.ObserversEnded.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.All(host.Notifier.Ended, e => Assert.Null(e.Result.RatingAfter));
        Assert.Equal(1500, host.Profiles.Profiles[alice.Id].Rating);
        Assert.Equal(1, host.Profiles.Profiles[alice.Id].MatchesPlayed);
        Assert.Equal(0, host.Profiles.Profiles[alice.Id].RankedWins);
    }

    [Fact]
    public async Task Ranked_draw_keeps_ratings()
    {
        await using var host = new TestHost();
        var alice = host.Users.Add("alice");
        var bob = host.Users.Add("bob");
        var session = await StartAsync(host, MatchMode.Ranked, alice, bob);

        host.Runner.Submit(alice.Id, session.Id, new ForfeitCommand());
        host.Runner.Submit(bob.Id, session.Id, new ForfeitCommand());
        await host.TickAsync(2);
        await host.Notifier.ObserversEnded.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.All(host.Notifier.Ended, e => Assert.Equal(MatchOutcome.Draw, e.Result.Outcome));
        Assert.Equal(1500, host.Profiles.Profiles[alice.Id].Rating);
        Assert.Equal(1, host.Profiles.Profiles[alice.Id].RankedDraws);
        Assert.Null(host.Matches.Records[session.Id].Player0RatingAfter);
    }

    [Fact]
    public async Task Queue_rejects_unknown_knights_double_joins_and_private_mode()
    {
        await using var host = new TestHost();
        var alice = host.Users.Add("alice");

        var unknown = await Assert.ThrowsAsync<BadRequestException>(() =>
            host.SendAsync(new JoinQueueCommand { UserId = alice.Id, Mode = MatchMode.Casual, KnightId = "nope" }));
        Assert.Equal(ErrorCodes.UnknownKnight, unknown.Code);

        await Assert.ThrowsAsync<ValidationException>(() =>
            host.SendAsync(new JoinQueueCommand { UserId = alice.Id, Mode = MatchMode.Private, KnightId = "spyglass" }));

        await host.SendAsync(new JoinQueueCommand { UserId = alice.Id, Mode = MatchMode.Casual, KnightId = "spyglass" });
        var twice = await Assert.ThrowsAsync<ConflictException>(() =>
            host.SendAsync(new JoinQueueCommand { UserId = alice.Id, Mode = MatchMode.Ranked, KnightId = "spyglass" }));
        Assert.Equal(ErrorCodes.AlreadyQueued, twice.Code);

        Assert.True(await host.SendAsync(new LeaveQueueCommand { UserId = alice.Id }));
        Assert.Empty(host.Queue.Entries);
    }

    [Fact]
    public async Task Private_match_starts_when_the_guest_joins_with_the_code()
    {
        await using var host = new TestHost();
        var alice = host.Users.Add("alice");
        var bob = host.Users.Add("bob");

        var lobby = await host.SendAsync(new CreatePrivateLobbyCommand { UserId = alice.Id, KnightId = "spyglass" });
        var own = await Assert.ThrowsAsync<BadRequestException>(() =>
            host.SendAsync(new JoinPrivateLobbyCommand { UserId = alice.Id, Code = lobby.Code, KnightId = "ace" }));
        Assert.Equal(ErrorCodes.CannotJoinOwnLobby, own.Code);
        var queued = await Assert.ThrowsAsync<ConflictException>(() =>
            host.SendAsync(new JoinQueueCommand { UserId = alice.Id, Mode = MatchMode.Casual, KnightId = "spyglass" }));
        Assert.Equal(ErrorCodes.LobbyAlreadyOpen, queued.Code);

        var matchId = await host.SendAsync(new JoinPrivateLobbyCommand { UserId = bob.Id, Code = lobby.Code.ToLowerInvariant(), KnightId = "ace" });

        var session = host.Runner.Find(matchId)!;
        Assert.Equal(MatchMode.Private, session.Mode);
        Assert.Empty(host.Lobbies.Lobbies);
        Assert.Empty(await host.SendAsync(new GetLiveMatchesQuery()));

        var gone = await Assert.ThrowsAsync<NotFoundException>(() =>
            host.SendAsync(new JoinPrivateLobbyCommand { UserId = Guid.NewGuid(), Code = lobby.Code, KnightId = "ace" }));
        Assert.Equal(ErrorCodes.LobbyNotFound, gone.Code);
    }

    [Fact]
    public async Task Players_in_a_match_cannot_queue()
    {
        await using var host = new TestHost();
        var alice = host.Users.Add("alice");
        var bob = host.Users.Add("bob");
        await StartAsync(host, MatchMode.Casual, alice, bob);

        var error = await Assert.ThrowsAsync<ConflictException>(() =>
            host.SendAsync(new JoinQueueCommand { UserId = alice.Id, Mode = MatchMode.Casual, KnightId = "spyglass" }));
        Assert.Equal(ErrorCodes.AlreadyInMatch, error.Code);
    }

    [Fact]
    public async Task Replays_are_only_for_players_and_expire()
    {
        await using var host = new TestHost();
        var alice = host.Users.Add("alice");
        var bob = host.Users.Add("bob");
        var session = await StartAsync(host, MatchMode.Casual, alice, bob);
        host.Runner.Submit(alice.Id, session.Id, new ForfeitCommand());
        await host.TickAsync(2);
        await host.Notifier.ObserversEnded.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.SendAsync(new GetReplayQuery { UserId = Guid.NewGuid(), MatchId = session.Id }));

        host.Time.Advance(TimeSpan.FromDays(7));
        var expired = await Assert.ThrowsAsync<NotFoundException>(() =>
            host.SendAsync(new GetReplayQuery { UserId = alice.Id, MatchId = session.Id }));
        Assert.Equal(ErrorCodes.ReplayNotAvailable, expired.Code);
        Assert.Equal(1, await host.SendAsync(new DeleteExpiredReplaysCommand()));
    }

    static async Task<MatchSession> StartAsync(TestHost host, MatchMode mode, User a, User b)
    {
        await host.SendAsync(new JoinQueueCommand { UserId = a.Id, Mode = mode, KnightId = "spyglass" });
        await host.SendAsync(new JoinQueueCommand { UserId = b.Id, Mode = mode, KnightId = "diamond" });
        await host.Matchmaker.TickAsync(CancellationToken.None);
        return host.Runner.FindByUser(a.Id)!;
    }
}
