using System.Text.Json.Serialization;
using BlackKnights.Core.Cards;

namespace BlackKnights.Core;

/// <summary>
/// A player action. In JSON the <c>type</c> discriminator must be the first property
/// (e.g. <c>{"type":"play","card":12}</c>).
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(DrawCommand), "draw")]
[JsonDerivedType(typeof(DiscardCommand), "discard")]
[JsonDerivedType(typeof(PlayCommand), "play")]
[JsonDerivedType(typeof(PassCommand), "pass")]
[JsonDerivedType(typeof(UseSkillCommand), "skill")]
[JsonDerivedType(typeof(ForfeitCommand), "forfeit")]
public abstract record Command;

public sealed record DrawCommand() : Command;

public sealed record DiscardCommand(CardId Card) : Command;

public sealed record PlayCommand(CardId Card) : Command;

public sealed record PassCommand() : Command;

/// <summary>Gives up the match. Accepted in any phase until the match is finished.</summary>
public sealed record ForfeitCommand() : Command;

public sealed record UseSkillCommand : Command
{
    [JsonConstructor]
    public UseSkillCommand(string skillId, IReadOnlyList<CardId>? cards = null)
    {
        SkillId = skillId;
        Cards = cards ?? [];
    }

    public string SkillId { get; }
    public IReadOnlyList<CardId> Cards { get; }

    public bool Equals(UseSkillCommand? other) =>
        other is not null && SkillId == other.SkillId && Cards.SequenceEqual(other.Cards);

    public override int GetHashCode() => HashCode.Combine(SkillId, Cards.Count);
}

public readonly record struct PlayerCommand(int Player, Command Command);

public enum RejectionReason
{
    InvalidPlayer,
    NotInRound,
    MatchFinished,
    AlreadyPassed,
    OnGlobalCooldown,
    OnCooldown,
    HandFull,
    DeckEmpty,
    CardNotInHand,
    UnknownSkill,
    OpponentPassed,
    InvalidTarget,
}

public readonly record struct CommandResult(PlayerCommand Command, RejectionReason? Rejection)
{
    public bool Accepted => Rejection is null;
}
