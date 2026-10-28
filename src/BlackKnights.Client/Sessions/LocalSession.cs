using System.Security.Cryptography;
using BlackKnights.Core;
using BlackKnights.Core.Bots;
using BlackKnights.Core.Content;

namespace BlackKnights.Client.Sessions;

/// <summary>Offline match against a bot (quick play, campaign). The player is always index 0.</summary>
public sealed class LocalSession : GameSessionBase
{
    readonly LocalMatch _match;
    TimeSpan _elapsed;

    /// <param name="knightId">The player's knight.</param>
    /// <param name="botId">Bot profile from <c>content/bots</c>; it decides the opponent's character.</param>
    /// <param name="rules">Rules override, e.g. for a campaign duel; defaults to the content rules.</param>
    public LocalSession(ContentCatalog content, string knightId, string botId, string playerName = "You",
        ulong? seed = null, Ruleset? rules = null)
    {
        var bot = content.Bot(botId);
        var setup = new MatchSetup(seed ?? RandomSeed(), rules ?? content.Rules, [content.Character(knightId), content.CharacterOf(bot)]);
        _match = new LocalMatch(setup, playerIndex: 0, bot);
        YourIndex = 0;
        Players = [new SessionPlayer(0, playerName, knightId), new SessionPlayer(1, bot.Name, bot.Knight)];
    }

    public override SessionKind Kind => SessionKind.Local;

    /// <summary>Freezes the match (pause menu); the bot doesn't act either.</summary>
    public bool IsPaused { get; set; }

    /// <summary>The match log so far; save it with <see cref="MatchLogSerializer"/> to keep a local replay.</summary>
    public MatchLog Log => _match.Match.Log;

    protected override double ClockRate => IsPaused || IsFinished ? 0 : 1;

    public override void Send(Command command)
    {
        if (!IsFinished) _match.Submit(command);
    }

    protected override void OnUpdate(TimeSpan delta)
    {
        if (IsPaused || IsFinished) return;

        _elapsed += delta;
        var update = _match.Advance(_elapsed);
        foreach (var rejection in update.Rejections)
            PublishRejected(rejection.Command.Command, rejection.Rejection!.Value);
        if (update.View is { } view) PublishView(view);
        PublishEvents(update.Events);
        if (update.JustFinished && _match.Match.State.Result is { } result)
            PublishEnded(new SessionResult(result, OutcomeFor(result, YourIndex)));
    }

    static ulong RandomSeed() => BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(sizeof(ulong)), 0);
}
