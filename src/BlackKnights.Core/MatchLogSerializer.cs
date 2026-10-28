using System.Text.Json;
using BlackKnights.Core.Content;

namespace BlackKnights.Core;

/// <summary>
/// Stable JSON format for match logs (replays). The document embeds the ruleset and knight
/// definitions used, so a replay keeps working after content changes.
/// </summary>
public static class MatchLogSerializer
{
    public const int FormatVersion = 1;

    public static byte[] SerializeToUtf8Bytes(MatchLog log) =>
        JsonSerializer.SerializeToUtf8Bytes(ToDocument(log), ContentLoader.JsonOptions);

    public static string Serialize(MatchLog log) =>
        JsonSerializer.Serialize(ToDocument(log), ContentLoader.JsonOptions);

    public static MatchLog Deserialize(ReadOnlySpan<byte> utf8Json) =>
        FromDocument(JsonSerializer.Deserialize<ReplayDocument>(utf8Json, ContentLoader.JsonOptions));

    public static MatchLog Deserialize(string json) =>
        FromDocument(JsonSerializer.Deserialize<ReplayDocument>(json, ContentLoader.JsonOptions));

    static ReplayDocument ToDocument(MatchLog log) => new(
        FormatVersion,
        log.Setup.Seed,
        log.Setup.Rules,
        log.Setup.Knights,
        log.EndTick,
        log.Commands.Select(c => new ReplayCommand(c.Tick, c.Command.Player, c.Command.Command)).ToArray());

    static MatchLog FromDocument(ReplayDocument? document)
    {
        if (document is null) throw new InvalidDataException("Empty replay.");
        if (document.FormatVersion != FormatVersion)
            throw new InvalidDataException($"Unsupported replay format version {document.FormatVersion}.");

        var log = new MatchLog(new MatchSetup(document.Seed, document.Rules, document.Knights));
        var previousTick = -1;
        foreach (var command in document.Commands)
        {
            if (command.Tick < previousTick || command.Tick >= document.EndTick)
                throw new InvalidDataException($"Replay command at tick {command.Tick} is out of order.");
            previousTick = command.Tick;
            log.Add(command.Tick, new PlayerCommand(command.Player, command.Command));
        }
        log.EndTick = document.EndTick;
        return log;
    }

    sealed record ReplayDocument(
        int FormatVersion,
        ulong Seed,
        Ruleset Rules,
        IReadOnlyList<KnightDefinition> Knights,
        int EndTick,
        IReadOnlyList<ReplayCommand> Commands);

    sealed record ReplayCommand(int Tick, int Player, Command Command);
}
