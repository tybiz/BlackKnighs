using BlackKnights.Core.Effects;

namespace BlackKnights.Core.Bots;

/// <summary>What changed during <see cref="LocalMatch.Advance"/>; <see cref="View"/> is null when nothing visible changed.</summary>
internal sealed record LocalUpdate(MatchView? View, IReadOnlyList<MatchEvent> Events, IReadOnlyList<CommandResult> Rejections, bool JustFinished)
{
    public static readonly LocalUpdate None = new(null, [], [], false);

    public bool IsEmpty => View is null && Events.Count == 0 && Rejections.Count == 0 && !JustFinished;
}

/// <summary>
/// Offline match of the player against a bot, driven by the client's clock (same shapes the server sends:
/// the player's view, public events, the player's rejected commands). Not thread-safe: use it from one thread.
/// </summary>
internal sealed class LocalMatch
{
    readonly List<Command> _pending = [];
    readonly long _tickLength;
    bool _started;
    bool _finishReported;

    public LocalMatch(MatchSetup setup, int playerIndex, BotDefinition bot, EffectRegistry? registry = null)
    {
        if (playerIndex is not (0 or 1)) throw new ArgumentOutOfRangeException(nameof(playerIndex));
        Match = Match.Create(setup, registry);
        PlayerIndex = playerIndex;
        // Derived from the match seed, so the same setup gives the same bot.
        Bot = new Bot(bot, setup.Knights[1 - playerIndex], setup.Seed ^ 0x9E3779B97F4A7C15UL);
        _tickLength = TimeSpan.TicksPerSecond / setup.Rules.TickRate;
    }

    public Match Match { get; }
    public int PlayerIndex { get; }
    public int BotIndex => 1 - PlayerIndex;
    public Bot Bot { get; }
    public bool IsFinished => Match.IsFinished;
    public MatchView View => Match.ViewFor(PlayerIndex);

    /// <summary>Queues a player command for the next simulated tick.</summary>
    public void Submit(Command command)
    {
        if (!Match.IsFinished) _pending.Add(command);
    }

    /// <summary>
    /// Simulates every tick due at <paramref name="elapsed"/> since the match started (tick 0 runs at zero).
    /// Pause the match by not advancing the elapsed time.
    /// </summary>
    public LocalUpdate Advance(TimeSpan elapsed)
    {
        if (_finishReported) return LocalUpdate.None;

        var dueTicks = elapsed.Ticks / _tickLength + 1;
        var changed = !_started;
        _started = true;
        var events = new List<MatchEvent>();
        var rejections = new List<CommandResult>();

        while (!Match.IsFinished && Match.State.Tick < dueTicks)
        {
            var batch = new List<PlayerCommand>(_pending.Count + 1);
            foreach (var command in _pending) batch.Add(new PlayerCommand(PlayerIndex, command));
            _pending.Clear();
            if (Bot.Decide(Match.ViewFor(BotIndex)) is { } botCommand)
                batch.Add(new PlayerCommand(BotIndex, botCommand));

            var step = Match.Step(batch);
            events.AddRange(step.Events);
            foreach (var result in step.Commands)
            {
                if (result.Accepted) changed = true;
                else if (result.Command.Player == PlayerIndex) rejections.Add(result);
            }
            if (step.Events.Count > 0) changed = true;
        }

        _finishReported = Match.IsFinished;
        if (!changed && rejections.Count == 0 && !_finishReported) return LocalUpdate.None;
        return new LocalUpdate(changed ? View : null, events, rejections, _finishReported);
    }
}
