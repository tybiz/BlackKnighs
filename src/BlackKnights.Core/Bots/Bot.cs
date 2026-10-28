using BlackKnights.Core.Cards;
using BlackKnights.Core.Content;

namespace BlackKnights.Core.Bots;

/// <summary>
/// Plays from the same <see cref="MatchView"/> a human gets, so it can't cheat. Call <see cref="Decide"/>
/// every tick: it returns at most one command, after a human-like reaction pause. All randomness comes
/// from its own seeded RNG, and its commands end up in the match log, so bot matches replay exactly.
/// </summary>
public sealed class Bot
{
    readonly Pcg32 _rng;
    int _round = -1;
    int _nextActionTick;

    public Bot(BotDefinition definition, KnightDefinition knight, ulong seed)
    {
        if (definition.Knight != knight.Id)
            throw new ArgumentException($"Bot '{definition.Id}' plays '{definition.Knight}', not '{knight.Id}'.", nameof(knight));
        Definition = definition;
        Knight = knight;
        _rng = new Pcg32(seed, stream: 0xB07);
    }

    public BotDefinition Definition { get; }
    public KnightDefinition Knight { get; }

    public Command? Decide(MatchView view)
    {
        var me = view.You;
        if (view.Phase != MatchPhase.Round || me.HasPassed) return null;

        if (view.Round != _round)
        {
            // Take a moment to look at the new round before the first action.
            _round = view.Round;
            _nextActionTick = view.Tick + ReactionTicks(view.TickRate);
            return null;
        }
        if (view.Tick < _nextActionTick || view.Tick < me.GlobalReadyTick) return null;

        var command = Roll(Definition.MistakePercent) ? RandomAction(view) ?? Choose(view) : Choose(view);
        // No command means waiting for a cooldown: act as soon as it's over.
        if (command is not null) _nextActionTick = view.Tick + ReactionTicks(view.TickRate);
        return command;
    }

    /// <summary>The sensible action for this view, or null to wait for a cooldown.</summary>
    internal Command? Choose(MatchView view)
    {
        var me = view.You;
        var canPlay = view.Tick >= me.PlayReadyTick;
        var canDraw = view.Tick >= me.DrawReadyTick;
        var canDiscard = view.Tick >= me.DiscardReadyTick;

        var best = BestCardToPlay(view);
        if (SkillCommand(view, anyCardFits: best is not null) is { } skill) return skill;

        // A higher total that stays within the target is never worse, so play the best fitting card.
        if (best is not null) return canPlay ? new PlayCommand(best.Id) : null;
        if (view.Target - me.TableSum <= Definition.StandMargin) return new PassCommand();

        var deckLeft = me.DeckCount > 0;
        if (deckLeft && me.Hand.Count < me.HandLimit) return canDraw ? new DrawCommand() : null;
        if (deckLeft && me.Hand.Count >= me.HandLimit)
        {
            // Every card in hand would bust: make room for a new one.
            var highest = me.Hand.MaxBy(c => c.Values.Min())!;
            return canDiscard ? new DiscardCommand(highest.Id) : null;
        }
        return new PassCommand();
    }

    static CardView? BestCardToPlay(MatchView view)
    {
        var table = view.You.Table.Select(c => c.Values).ToList();
        CardView? best = null;
        var bestSum = view.You.TableSum;
        foreach (var card in view.You.Hand)
        {
            var sum = SumEvaluator.Best(table.Append(card.Values), view.Target);
            if (sum <= view.Target && sum > bestSum)
            {
                best = card;
                bestSum = sum;
            }
        }
        return best;
    }

    Command? SkillCommand(MatchView view, bool anyCardFits)
    {
        foreach (var skill in view.You.Skills)
        {
            if (!skill.IsReady) continue;
            var definition = Knight.Skills.FirstOrDefault(s => s.Id == skill.Id);
            if (definition is null) continue;

            Command? command = definition.Effect switch
            {
                "PeekOpponentTable" when WantsPeek(view, definition) => new UseSkillCommand(definition.Id),
                "MergeCards" when !anyCardFits && MergePair(view, definition) is { } pair => new UseSkillCommand(definition.Id, pair),
                _ => null,
            };
            if (command is not null && Roll(Definition.SkillPercent)) return command;
        }
        return null;
    }

    static bool WantsPeek(MatchView view, SkillDefinition skill)
    {
        var opponent = view.Opponent;
        return opponent.TableCount > opponent.RevealedTable.Count && !(skill.BlockedByOpponentPass && opponent.ShowsPassed);
    }

    /// <summary>With a full hand, merges the two lowest cards of the required suit to free a slot.</summary>
    static IReadOnlyList<CardId>? MergePair(MatchView view, SkillDefinition skill)
    {
        if (view.You.Hand.Count < view.You.HandLimit) return null;

        Suit? requiredSuit = skill.Params.ValueKind == System.Text.Json.JsonValueKind.Object
                             && skill.Params.TryGetProperty("requiredSuit", out var suit)
                             && Enum.TryParse<Suit>(suit.GetString(), ignoreCase: true, out var parsed)
            ? parsed
            : null;
        var candidates = view.You.Hand
            .Where(c => requiredSuit is null || c.Suit == requiredSuit)
            .OrderBy(c => c.Values.Min())
            .Take(2)
            .ToArray();
        return candidates.Length == 2 ? [candidates[0].Id, candidates[1].Id] : null;
    }

    /// <summary>
    /// A human-looking mistake: a random card (may bust), an extra draw, or passing a little early.
    /// Never a giveaway pass far below the target.
    /// </summary>
    Command? RandomAction(MatchView view)
    {
        var me = view.You;
        var earlyPassMargin = Definition.StandMargin + 4;
        return _rng.NextInt(3) switch
        {
            0 when me.Hand.Count > 0 && view.Tick >= me.PlayReadyTick => new PlayCommand(me.Hand[_rng.NextInt(me.Hand.Count)].Id),
            1 when me.Hand.Count < me.HandLimit && me.DeckCount > 0 && view.Tick >= me.DrawReadyTick => new DrawCommand(),
            2 when view.Target - me.TableSum <= earlyPassMargin => new PassCommand(),
            _ => null,
        };
    }

    int ReactionTicks(int tickRate)
    {
        var (min, max) = (Definition.ReactionMs.Min, Math.Max(Definition.ReactionMs.Min, Definition.ReactionMs.Max));
        var ms = min + _rng.NextInt(max - min + 1);
        return ms * tickRate / 1000;
    }

    bool Roll(int percent) => percent > 0 && _rng.NextInt(100) < percent;
}
