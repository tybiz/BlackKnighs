namespace BlackKnights.Core.Content;

/// <summary>
/// One campaign duel from <c>content/campaign/*.json</c>: lore shown before it and the bot to beat. Levels are
/// played in <see cref="Order"/>.
/// </summary>
public sealed class CampaignLevelDefinition
{
    public required string Id { get; init; }
    public required int Order { get; init; }
    public required string Title { get; init; }

    /// <summary>Story part the level belongs to, e.g. "The tournament".</summary>
    public string? Chapter { get; init; }

    /// <summary>Lore pages shown one after another before the duel.</summary>
    public IReadOnlyList<LorePage> Lore { get; init; } = [];

    /// <summary>Id of the bot the player duels.</summary>
    public required string Opponent { get; init; }
}

public sealed class LorePage
{
    public string? Title { get; init; }
    public required string Text { get; init; }

    /// <summary>Art name; the game looks it up in its campaign art (a placeholder when missing).</summary>
    public string? Image { get; init; }
}
