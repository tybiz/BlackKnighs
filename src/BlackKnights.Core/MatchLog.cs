using BlackKnights.Core.Content;
using BlackKnights.Core.Effects;

namespace BlackKnights.Core;

public sealed record MatchSetup(ulong Seed, Ruleset Rules, IReadOnlyList<KnightDefinition> Knights);

public readonly record struct LoggedCommand(int Tick, PlayerCommand Command);

/// <summary>
/// Everything needed to reproduce a match: setup plus every submitted command (including rejected
/// ones) with its tick, in submission order.
/// </summary>
public sealed class MatchLog
{
    readonly List<LoggedCommand> _commands = [];

    public MatchLog(MatchSetup setup) => Setup = setup;

    public MatchSetup Setup { get; }
    public IReadOnlyList<LoggedCommand> Commands => _commands;

    /// <summary>Number of ticks stepped so far.</summary>
    public int EndTick { get; internal set; }

    internal void Add(int tick, PlayerCommand command) => _commands.Add(new LoggedCommand(tick, command));
}

internal static class MatchReplayer
{
    /// <summary>Re-runs a log from scratch, up to <paramref name="untilTick"/> (default: the end of the log).</summary>
    public static Match Replay(MatchLog log, EffectRegistry? registry = null, int? untilTick = null)
    {
        var match = Match.Create(log.Setup, registry);
        var end = untilTick ?? log.EndTick;
        var commands = log.Commands;
        var next = 0;
        var batch = new List<PlayerCommand>();

        while (match.State.Tick < end)
        {
            batch.Clear();
            while (next < commands.Count && commands[next].Tick == match.State.Tick)
                batch.Add(commands[next++].Command);
            match.Step(batch);
        }
        return match;
    }
}
