using BlackKnights.Core.Bots;
using BlackKnights.Core.Cards;
using BlackKnights.Core.Content;

namespace BlackKnights.Core.Tests;

internal static class TestData
{
    public static readonly string ContentDir = Path.Combine(AppContext.BaseDirectory, "content");

    static readonly Lazy<IReadOnlyList<KnightDefinition>> Knights =
        new(() => ContentLoader.LoadKnights(Path.Combine(ContentDir, "knights")));

    static readonly Lazy<IReadOnlyList<KnightDefinition>> Enemies =
        new(() => ContentLoader.LoadKnights(Path.Combine(ContentDir, "enemies")));

    static readonly Lazy<IReadOnlyList<BotDefinition>> Bots =
        new(() => ContentLoader.LoadBots(Path.Combine(ContentDir, "bots")));

    public static Ruleset DefaultRules => ContentLoader.LoadRuleset(Path.Combine(ContentDir, "rules", "default.json"));

    /// <summary>Durations in round tick counts (20 ticks/s) that are easy to reason about in tests.</summary>
    public static Ruleset SimpleRules => new()
    {
        TickRate = 20,
        RoundDurationMs = 10_000,  // 200 ticks
        IntermissionMs = 1_000,    // 20 ticks
        ActionLockMs = 500,        // 10 ticks
        Actions = new ActionTimings // 20 ticks each, no global cooldown
        {
            Draw = new ActionTiming { CooldownMs = 1_000 },
            Discard = new ActionTiming { CooldownMs = 1_000 },
            Play = new ActionTiming { CooldownMs = 1_000 },
        },
        Decay = new DecayRules { StartRound = 4, ValuePerRound = 1 },
        SuitEffects = [], // suit effects have their own tests; the rest checks plain totals
    };

    public static KnightDefinition Knight(string id) => Knights.Value.Single(k => k.Id == id);

    /// <summary>A playable knight or a campaign enemy.</summary>
    public static KnightDefinition Character(string id) => Knights.Value.Concat(Enemies.Value).Single(k => k.Id == id);

    public static BotDefinition Bot(string id) => Bots.Value.Single(b => b.Id == id);

    public static Match NewMatch(string knight0 = "spyglass", string knight1 = "spyglass", ulong seed = 1, Ruleset? rules = null) =>
        Match.Create(new MatchSetup(seed, rules ?? SimpleRules, [Character(knight0), Character(knight1)]));

    public static StepResult Do(this Match match, params PlayerCommand[] commands) => match.Step(commands);

    public static RejectionReason? Do(this Match match, int player, Command command) =>
        match.Step([new PlayerCommand(player, command)]).Commands[0].Rejection;

    public static void Idle(this Match match, int ticks)
    {
        for (var i = 0; i < ticks; i++) match.Step([]);
    }

    public static void IdleUntil(this Match match, int tick)
    {
        while (match.State.Tick < tick) match.Step([]);
    }

    public static Card Add(this Match match, List<Card> pile, Suit suit, Rank rank)
    {
        var card = match.State.CreateCard(suit, rank);
        pile.Add(card);
        return card;
    }

    public static void SetTable(this Match match, int player, params Rank[] ranks)
    {
        var table = match.State.Players[player].Table;
        table.Clear();
        foreach (var rank in ranks) match.Add(table, Suit.Spades, rank);
    }
}
