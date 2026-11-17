using System.Diagnostics;
using BlackKnights.Client.Online;
using BlackKnights.Client.Sessions;
using BlackKnights.Core;
using BlackKnights.Core.Bots;
using BlackKnights.Core.Cards;
using BlackKnights.Core.Content;

namespace BlackKnights.Terminal;

internal sealed partial class GameController
{
    /// <summary>Where a match came from, which decides what "again" and "back" do after it.</summary>
    private abstract record MatchContext;
    private sealed record QuickMatch(KnightDefinition Knight, BotDefinition Bot) : MatchContext;
    private sealed record CampaignMatch(CampaignLevelDefinition Level, KnightDefinition Knight) : MatchContext;
    private sealed record OnlineMatch : MatchContext;
    private sealed record ReplayView(Action Back) : MatchContext;

    private sealed record CardAction(string Title, int Count, Func<IReadOnlyList<CardId>, Command> Create);

    /// <summary>A result other than a forfeit waits this long, so the last round stays readable.</summary>
    private const double ResultDelaySeconds = 1.2;
    private const double MessageSeconds = 2.5;

    private readonly List<CardId> targets = [];
    private IGameSession? session;
    private MatchContext? context;
    private IReadOnlyList<string> knightNames = [];
    private RoundResolved? resolved;
    private CardAction? pending;
    private CardId? selectedCard;
    private string message = "";
    private double messageUntil;
    private double? finishedAt;
    private string resultNote = "";
    private long lastUpdate = Stopwatch.GetTimestamp();

    private void StartQuickMatch(KnightDefinition knight, BotDefinition bot) =>
        StartMatch(new LocalSession(catalog, knight.Id, bot.Id, PlayerName), new QuickMatch(knight, bot));

    private string PlayerName => username ?? "You";

    private void StartMatch(IGameSession next, MatchContext from)
    {
        EndMatch();
        session = next;
        context = from;
        knightNames = next.Players.Select(player => catalog.FindKnight(player.KnightId)?.Name
            ?? catalog.Enemies.FirstOrDefault(enemy => enemy.Id == player.KnightId)?.Name ?? player.KnightId).ToArray();
        resolved = null;
        pending = null;
        selectedCard = null;
        targets.Clear();
        message = "";
        finishedAt = null;
        resultNote = "";
        next.CommandRejected += (_, reason) => ShowMessage(Texts.Rejection(reason));
        next.EventsReceived += events =>
        {
            foreach (var matchEvent in events)
            {
                if (matchEvent is RoundStarted) resolved = null;
                else if (matchEvent is RoundResolved round) resolved = round;
            }
        };
        next.Ended += OnEnded;
        mode = Mode.Match;
        pageTick = null;
        lastUpdate = Stopwatch.GetTimestamp();
        next.Update(TimeSpan.Zero);
        Render();
    }

    private void OnEnded(SessionResult result)
    {
        finishedAt = Now;
        if (context is CampaignMatch campaign && result.Outcome == MatchOutcome.Win)
        {
            data.CompletedLevels.Add(campaign.Level.Id);
            data.Save();
            resultNote = $"Level completed: {campaign.Level.Title}";
        }
        else if (result.RatingAfter is { } after)
        {
            resultNote = $"Rating {result.RatingBefore} → {after}  ({Texts.Tier(result.Rank)})";
        }
    }

    private void EndMatch()
    {
        session?.Dispose();
        session = null;
        context = null;
    }

    private void AdvanceMatch()
    {
        var now = Stopwatch.GetTimestamp();
        var delta = Stopwatch.GetElapsedTime(lastUpdate, now);
        lastUpdate = now;
        session?.Update(delta);
        if (message.Length > 0 && Now >= messageUntil) message = "";
    }

    private void ShowMessage(string text)
    {
        message = text;
        messageUntil = Now + MessageSeconds;
    }

    private bool ResultShown => session?.Result is { } result
        && (result.Result.Reason == MatchEndReason.Forfeit || Now - (finishedAt ?? Now) >= ResultDelaySeconds);

    private bool HandleMatch(ConsoleKeyInfo key)
    {
        switch (session)
        {
            case null:
                return false;
            case ReplaySession replay:
                return HandleReplay(key, replay);
            case { View: null }:
                if (key.Key == ConsoleKey.Escape) Pause();
                return true;
            case { IsFinished: true }:
                if (ResultShown) HandleResult(key);
                return true;
        }

        if (key.Key == ConsoleKey.Escape)
        {
            if (pending is not null) CancelSelection();
            else Pause();
            return true;
        }

        var live = session;
        if (live.View is not { } view) return false;
        var hand = view.You.Hand;
        switch (key.Key)
        {
            case ConsoleKey.LeftArrow: MoveSelection(hand, -1); break;
            case ConsoleKey.RightArrow: MoveSelection(hand, 1); break;
            case ConsoleKey.Enter:
                if (pending is not null) PickTarget(live);
                else if (selectedCard is { } play) live.Send(new PlayCommand(play));
                break;
            case ConsoleKey.E:
                CancelSelection();
                if (selectedCard is { } discard) live.Send(new DiscardCommand(discard));
                break;
            case ConsoleKey.Q: CancelSelection(); live.Send(new DrawCommand()); break;
            case ConsoleKey.R: CancelSelection(); live.Send(new PassCommand()); break;
            case >= ConsoleKey.D1 and <= ConsoleKey.D9:
                var index = key.Key - ConsoleKey.D1;
                if (index >= view.You.Skills.Count) return false;
                UseSkill(live, view.You.Skills[index]);
                break;
            default: return false;
        }
        return true;
    }

    private bool HandleReplay(ConsoleKeyInfo key, ReplaySession replay)
    {
        switch (key.Key)
        {
            case ConsoleKey.Escape:
                var back = (context as ReplayView)?.Back ?? (() => ShowHome());
                EndMatch();
                back();
                return true;
            case ConsoleKey.Spacebar: replay.IsPlaying = !replay.IsPlaying; break;
            case ConsoleKey.LeftArrow: Seek(replay, -5 * replay.TickRate); break;
            case ConsoleKey.RightArrow: Seek(replay, 5 * replay.TickRate); break;
            case ConsoleKey.P: replay.Perspective = 1 - replay.Perspective; break;
            case ConsoleKey.R: Seek(replay, -replay.Tick); replay.IsPlaying = true; break;
            default: return false;
        }
        return true;
    }

    private void Seek(ReplaySession replay, int ticks)
    {
        replay.Seek(replay.Tick + ticks);
        resolved = null;
    }

    private void HandleResult(ConsoleKeyInfo key)
    {
        switch (key.Key)
        {
            case ConsoleKey.Enter:
                Again();
                break;
            case ConsoleKey.S when session is LocalSession local:
                SaveReplay(local);
                break;
            case ConsoleKey.Escape:
                if (context is OnlineMatch) ShowLobby();
                else ShowHome();
                break;
        }
    }

    /// <summary>Enter on the result: the same duel again, the next campaign level, or the lobby.</summary>
    private void Again()
    {
        var won = session?.Result?.Outcome == MatchOutcome.Win;
        switch (context)
        {
            case QuickMatch quick:
                StartQuickMatch(quick.Knight, quick.Bot);
                break;
            case CampaignMatch when won:
                StartCampaign();
                break;
            case CampaignMatch campaign:
                StartCampaignMatch(campaign.Level, campaign.Knight);
                break;
            case OnlineMatch:
                ShowLobby();
                break;
            default:
                ShowHome();
                break;
        }
    }

    private void UseSkill(IGameSession live, SkillView skill)
    {
        CancelSelection();
        if (skill.CardTargets == 0) live.Send(new UseSkillCommand(skill.Id));
        else pending = new(skill.Name ?? skill.Id, skill.CardTargets, cards => new UseSkillCommand(skill.Id, cards));
    }

    private void PickTarget(IGameSession live)
    {
        if (pending is not { } action || selectedCard is not { } card || targets.Contains(card)) return;
        targets.Add(card);
        if (targets.Count < action.Count) return;
        live.Send(action.Create(targets.ToArray()));
        CancelSelection();
    }

    private void CancelSelection()
    {
        pending = null;
        targets.Clear();
    }

    private void MoveSelection(IReadOnlyList<CardView> hand, int direction)
    {
        if (hand.Count == 0) return;
        var index = hand.ToList().FindIndex(card => card.Id == selectedCard);
        selectedCard = hand[(index + direction + hand.Count) % hand.Count].Id;
    }

    /// <summary>The menu over a match: local matches stop meanwhile, online ones go on.</summary>
    private void Pause()
    {
        if (session is not { } live) return;
        if (live is LocalSession local) local.IsPaused = true;
        Show(new Page
        {
            Title = "Paused",
            Subtitle = live is LocalSession ? "The duel is paused" : "The online match goes on!",
            Items =
            [
                Button("Resume", Resume),
                Button("Forfeit", () =>
                {
                    live.Send(new ForfeitCommand());
                    Resume();
                }, "You lose at once.")
            ],
            Back = Resume
        }, () =>
        {
            if (live.IsFinished) Resume();
        });

        void Resume()
        {
            if (live is LocalSession paused) paused.IsPaused = false;
            mode = Mode.Match;
            pageTick = null;
        }
    }

    private void SaveReplay(LocalSession local)
    {
        try
        {
            var file = replays.Save(local.Log);
            ShowMessage($"Replay saved: {ReplayTitle(file)}");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ShowMessage($"Can't save: {error.Message}");
        }
    }

    private void RenderMatch()
    {
        if (session is null) return;
        if (session.View is not { } view)
        {
            RenderCountdown();
            return;
        }

        var hand = view.You.Hand;
        if (!hand.Any(card => card.Id == selectedCard)) selectedCard = hand.FirstOrDefault()?.Id;
        targets.RemoveAll(id => !hand.Any(card => card.Id == id));
        var prompt = pending is { } action
            ? $"{action.Title}: pick cards ({targets.Count}/{action.Count}), Enter on each."
            : session is ReplaySession && view.Result is { } ended ? $"{ReplayOutcome(ended, view.You.Index)} · {Texts.EndReason(ended.Reason)}"
            : "";
        screen.RenderMatch(new MatchFrame(session, view, knightNames, selectedCard, targets, resolved, prompt, message,
            ResultShown && session is not ReplaySession ? Result(session.Result!) : null, Now));
    }

    private static string ReplayOutcome(MatchResult result, int player) =>
        Texts.Outcome(result.Winner is null ? MatchOutcome.Draw : result.Winner == player ? MatchOutcome.Win : MatchOutcome.Loss);

    private ResultPanel Result(SessionResult result)
    {
        var color = result.Outcome switch
        {
            MatchOutcome.Win => Palette.Gold,
            MatchOutcome.Loss => Palette.Red,
            _ => Palette.Bright
        };
        var rounds = session?.View?.Round ?? 0;
        var save = session is LocalSession ? "  ·  S save replay" : "";
        var keys = context switch
        {
            CampaignMatch when result.Outcome == MatchOutcome.Win => $"Enter continue{save}  ·  Esc menu",
            OnlineMatch => "Enter or Esc: back to the lobby",
            _ => $"Enter play again{save}  ·  Esc menu"
        };
        return new ResultPanel(Texts.Outcome(result.Outcome), color,
            [$"{Texts.EndReason(result.Result.Reason)}  ·  rounds: {rounds}", resultNote], keys);
    }

    /// <summary>An online match found but not started yet: who plays whom and the countdown.</summary>
    private void RenderCountdown()
    {
        if (session is not OnlineSession online) return;
        var left = Math.Max(0, (online.StartsAtUtc - DateTime.UtcNow).TotalSeconds);
        var players = online.Players;
        Span[] Line(SessionPlayer player) =>
        [
            new(player.Index == online.YourIndex ? "YOU   " : "FOE   ", player.Index == online.YourIndex ? Palette.Gold : Palette.Red),
            new(player.Name, Palette.Bright),
            new($"  ·  {knightNames[player.Index]}", Palette.Dim),
            new(player.Rating is { } rating ? $"  ·  {rating} ({Texts.Tier(player.Rank)})" : "", Palette.Dim)
        ];
        screen.RenderPage(new Page
        {
            Title = "Match found",
            Subtitle = $"{Texts.Mode(online.Mode)} match",
            CenterBody = true,
            Body =
            [
                .. players.Select(Line),
                [],
                [new Span($"Starts in {left:0.0} s", Palette.Gold)]
            ],
            Footer = "Esc menu",
            Back = () => { }
        });
    }
}
