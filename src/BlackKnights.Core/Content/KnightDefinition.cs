using System.Text.Json;
using System.Text.Json.Serialization;
using BlackKnights.Core.Cards;

namespace BlackKnights.Core.Content;

public sealed class KnightDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required int MaxHp { get; init; }
    public int HandLimit { get; init; } = 4;

    /// <summary>Scales comparison damage this knight deals.</summary>
    public int DamageDealtPercent { get; init; } = 100;

    /// <summary>Scales all damage this knight receives.</summary>
    public int DamageTakenPercent { get; init; } = 100;

    /// <summary>Scales damage this knight takes for its own overshoot.</summary>
    public int OvershootDamagePercent { get; init; } = 100;

    public DeckDefinition Deck { get; init; } = new();
    public IReadOnlyList<EffectDefinition> Passives { get; init; } = [];
    public IReadOnlyList<SkillDefinition> Skills { get; init; } = [];
}

public sealed class DeckDefinition
{
    public IReadOnlyList<Suit> Suits { get; init; } = [Suit.Clubs, Suit.Diamonds, Suit.Hearts, Suit.Spades];
    public IReadOnlyList<Rank> Ranks { get; init; } = Enum.GetValues<Rank>();
    public int Copies { get; init; } = 1;
}

public sealed class EffectDefinition
{
    public required string Effect { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public JsonElement Params { get; init; }
}

public sealed class SkillDefinition
{
    public required string Id { get; init; }
    public string? Name { get; init; }
    public required string Effect { get; init; }
    public SkillCooldown Cooldown { get; init; } = new();

    /// <summary>Optional lock on all actions after use; most skills leave it at 0.</summary>
    public int GlobalCooldownMs { get; init; }

    /// <summary>When true the skill cannot be used once the opponent has really passed.</summary>
    public bool BlockedByOpponentPass { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public JsonElement Params { get; init; }
}

public enum CooldownScope
{
    /// <summary>Recharges after <see cref="SkillCooldown.Ms"/>.</summary>
    Time,
    /// <summary>Once per round.</summary>
    Round,
    /// <summary>Once per match.</summary>
    Match,
}

public sealed class SkillCooldown
{
    public CooldownScope Scope { get; init; } = CooldownScope.Time;
    public int Ms { get; init; }
}
