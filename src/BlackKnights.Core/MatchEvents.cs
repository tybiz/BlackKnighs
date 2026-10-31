using System.Text.Json.Serialization;
using BlackKnights.Core.Cards;

namespace BlackKnights.Core;

/// <summary>Public events (visible to both players) produced by a step, for presentation.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(RoundStarted), "roundStarted")]
[JsonDerivedType(typeof(PlayerPassed), "playerPassed")]
[JsonDerivedType(typeof(RoundResolved), "roundResolved")]
[JsonDerivedType(typeof(MatchEnded), "matchEnded")]
public abstract record MatchEvent(int Tick);

public sealed record RoundStarted(int Tick, int Round, int EndTick) : MatchEvent(Tick);

public sealed record PlayerPassed(int Tick, int Player) : MatchEvent(Tick);

/// <param name="Damage">Damage each player received (table result and spades), before armor absorbed it.</param>
/// <param name="Armor">Armor after the round.</param>
/// <param name="Healed">HP each player healed from hearts.</param>
/// <param name="Suits">How many of each suit each player had on the table (a merged card counts all its suits).</param>
public sealed record RoundResolved(int Tick, int Round, IReadOnlyList<int> Sums, IReadOnlyList<int> Damage, IReadOnlyList<int> Hp,
    IReadOnlyList<int> Armor, IReadOnlyList<int> Healed, IReadOnlyList<IReadOnlyDictionary<Suit, int>> Suits) : MatchEvent(Tick);

public sealed record MatchEnded(int Tick, MatchResult Result) : MatchEvent(Tick);

internal sealed record StepResult(int Tick, IReadOnlyList<CommandResult> Commands, IReadOnlyList<MatchEvent> Events);
