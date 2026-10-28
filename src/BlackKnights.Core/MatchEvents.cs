using System.Text.Json.Serialization;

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

public sealed record RoundResolved(int Tick, int Round, IReadOnlyList<int> Sums, IReadOnlyList<int> Damage, IReadOnlyList<int> Hp) : MatchEvent(Tick);

public sealed record MatchEnded(int Tick, MatchResult Result) : MatchEvent(Tick);

public sealed record StepResult(int Tick, IReadOnlyList<CommandResult> Commands, IReadOnlyList<MatchEvent> Events);
