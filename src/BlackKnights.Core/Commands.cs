using BlackKnights.Core.Cards;

namespace BlackKnights.Core;

public abstract record Command;

public sealed record DrawCommand() : Command;

public sealed record DiscardCommand(CardId Card) : Command;

public sealed record PlayCommand(CardId Card) : Command;

public sealed record PassCommand() : Command;

public sealed record UseSkillCommand(string SkillId, IReadOnlyList<CardId> Cards) : Command
{
    public UseSkillCommand(string skillId) : this(skillId, Array.Empty<CardId>()) { }

    public bool Equals(UseSkillCommand? other) =>
        other is not null && SkillId == other.SkillId && Cards.SequenceEqual(other.Cards);

    public override int GetHashCode() => HashCode.Combine(SkillId, Cards.Count);
}

public readonly record struct PlayerCommand(int Player, Command Command);

public enum RejectionReason
{
    InvalidPlayer,
    NotInRound,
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
