namespace BlackKnights.Core.Bots;

/// <summary>A bot profile from <c>content/bots/*.json</c>: which character it plays and how.</summary>
public sealed class BotDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }

    /// <summary>Id of the knight (or campaign enemy) the bot plays.</summary>
    public required string Knight { get; init; }

    /// <summary>Pause before each action, picked randomly in this range.</summary>
    public ReactionTime ReactionMs { get; init; } = new();

    /// <summary>Passes once the table total is within this distance of the target (4 → stands at 17 of 21).</summary>
    public int StandMargin { get; init; } = 4;

    /// <summary>Chance that an action is a random one instead of the sensible one.</summary>
    public int MistakePercent { get; init; } = 10;

    /// <summary>Chance to use a skill when it would help.</summary>
    public int SkillPercent { get; init; } = 80;
}

public sealed class ReactionTime
{
    public int Min { get; init; } = 800;
    public int Max { get; init; } = 1600;
}
