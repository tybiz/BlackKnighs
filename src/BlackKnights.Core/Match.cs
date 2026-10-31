using BlackKnights.Core.Cards;
using BlackKnights.Core.Content;
using BlackKnights.Core.Effects;

namespace BlackKnights.Core;

/// <summary>
/// Deterministic match simulation. <see cref="Step"/> is the only way to change state: it applies
/// the commands for the current tick, then advances one tick. Same setup + same log = same hash.
/// </summary>
internal sealed class Match
{
    Match(MatchState state, MatchLog log)
    {
        State = state;
        Log = log;
    }

    public MatchState State { get; }
    public MatchLog Log { get; }
    public bool IsFinished => State.Phase == MatchPhase.Finished;

    public static Match Create(MatchSetup setup, EffectRegistry? registry = null)
    {
        if (setup.Knights.Count != 2) throw new ArgumentException("A match needs exactly two knights.", nameof(setup));
        registry ??= EffectRegistry.CreateDefault();

        var players = new PlayerState[2];
        for (var i = 0; i < 2; i++)
        {
            var knight = setup.Knights[i];
            players[i] = new PlayerState(
                i,
                knight,
                knight.Passives.Select(registry.CreatePassive).ToArray(),
                knight.Skills.Select(s => new SkillState(s, registry.CreateSkill(s))).ToArray());
        }

        var state = new MatchState(setup.Rules, new Pcg32(setup.Seed), players);
        foreach (var player in players)
        {
            BuildDeck(state, player);
            state.Rng.Shuffle(player.Deck);
        }
        foreach (var player in players)
            for (var i = 0; i < setup.Rules.InitialHandSize; i++)
                DrawAtRoundStart(player);

        var match = new Match(state, new MatchLog(setup));
        match.StartRound([]);
        return match;
    }

    public StepResult Step(IReadOnlyList<PlayerCommand> commands)
    {
        var events = new List<MatchEvent>();
        var results = new List<CommandResult>(commands.Count);

        if (State.Phase == MatchPhase.Round && State.Tick >= State.PhaseEndTick) ResolveRound(events);
        if (State.Phase == MatchPhase.Intermission && State.Tick >= State.PhaseEndTick) StartRound(events);

        foreach (var command in commands)
        {
            Log.Add(State.Tick, command);
            results.Add(new CommandResult(command, Apply(command, events)));
        }

        if (State.Phase != MatchPhase.Finished && State.Players.Any(p => p.Forfeited)) EndByForfeit(events);
        if (State.Phase == MatchPhase.Round && State.Players.All(p => p.HasPassed)) ResolveRound(events);

        var result = new StepResult(State.Tick, results, events);
        State.Tick++;
        Log.EndTick = State.Tick;
        return result;
    }

    public MatchView ViewFor(int player) => MatchView.Create(State, player);

    public ObserverView ViewForObserver() => ObserverView.Create(State);

    public string ComputeHash() => StateHasher.Compute(State);

    RejectionReason? Apply(PlayerCommand command, List<MatchEvent> events)
    {
        if (command.Player is not (0 or 1)) return RejectionReason.InvalidPlayer;
        if (State.Phase == MatchPhase.Finished) return RejectionReason.MatchFinished;

        var player = State.Players[command.Player];
        if (command.Command is ForfeitCommand)
        {
            player.Forfeited = true;
            return null;
        }

        if (State.Phase != MatchPhase.Round) return RejectionReason.NotInRound;
        if (player.HasPassed) return RejectionReason.AlreadyPassed;

        if (command.Command is PassCommand)
        {
            player.HasPassed = true;
            player.ShowsPassed = true;
            if (!State.Opponent(player).HasPassed) ShortenRoundAfterPass();
            events.Add(new PlayerPassed(State.Tick, player.Index));
            return null;
        }

        var tick = State.Tick;
        if (tick < player.GlobalReadyTick) return RejectionReason.OnGlobalCooldown;

        return command.Command switch
        {
            DrawCommand => Draw(player, tick),
            DiscardCommand discard => Discard(player, discard.Card, tick),
            PlayCommand play => Play(player, play.Card, tick),
            UseSkillCommand skill => UseSkill(player, skill, tick),
            _ => throw new ArgumentOutOfRangeException(nameof(command), command.Command, "Unknown command."),
        };
    }

    /// <summary>Remaining time becomes <see cref="Ruleset.PassTimeLimitMs"/> × (remaining / round length); never longer than before.</summary>
    void ShortenRoundAfterPass()
    {
        var limit = State.Rules.MsToTicks(State.Rules.PassTimeLimitMs);
        var round = State.Rules.MsToTicks(State.Rules.RoundDurationMs);
        if (limit <= 0 || round <= 0) return;
        var remaining = Math.Max(0, State.PhaseEndTick - State.Tick);
        var shortened = (int)(((long)limit * remaining + round - 1) / round);
        State.PhaseEndTick = Math.Min(State.PhaseEndTick, State.Tick + shortened);
    }

    /// <summary>Locks all actions for the animation time, or longer if the action has a global cooldown.</summary>
    void LockActions(PlayerState player, int tick, int globalCooldownMs) =>
        player.GlobalReadyTick = tick + State.Rules.MsToTicks(Math.Max(State.Rules.ActionLockMs, globalCooldownMs));

    RejectionReason? Draw(PlayerState player, int tick)
    {
        if (tick < player.DrawReadyTick) return RejectionReason.OnCooldown;
        if (player.Hand.Count >= player.Knight.HandLimit) return RejectionReason.HandFull;
        if (player.Deck.Count == 0) return RejectionReason.DeckEmpty;

        player.Hand.Add(PopTop(player.Deck));
        var timing = State.Rules.Actions.Draw;
        player.DrawReadyTick = tick + State.Rules.MsToTicks(timing.CooldownMs);
        LockActions(player, tick, timing.GlobalCooldownMs);
        return null;
    }

    RejectionReason? Discard(PlayerState player, CardId id, int tick)
    {
        if (tick < player.DiscardReadyTick) return RejectionReason.OnCooldown;
        var card = player.FindInHand(id);
        if (card is null) return RejectionReason.CardNotInHand;

        player.Hand.Remove(card);
        player.DiscardPile.Add(card);
        var timing = State.Rules.Actions.Discard;
        player.DiscardReadyTick = tick + State.Rules.MsToTicks(timing.CooldownMs);
        LockActions(player, tick, timing.GlobalCooldownMs);
        return null;
    }

    RejectionReason? Play(PlayerState player, CardId id, int tick)
    {
        if (tick < player.PlayReadyTick) return RejectionReason.OnCooldown;
        var card = player.FindInHand(id);
        if (card is null) return RejectionReason.CardNotInHand;

        player.Hand.Remove(card);
        player.Table.Add(card);
        var timing = State.Rules.Actions.Play;
        player.PlayReadyTick = tick + State.Rules.MsToTicks(timing.CooldownMs);
        LockActions(player, tick, timing.GlobalCooldownMs);
        return null;
    }

    RejectionReason? UseSkill(PlayerState player, UseSkillCommand command, int tick)
    {
        var skill = player.Skills.FirstOrDefault(s => s.Definition.Id == command.SkillId);
        if (skill is null) return RejectionReason.UnknownSkill;
        if (!skill.IsReady(tick)) return RejectionReason.OnCooldown;
        if (skill.Definition.BlockedByOpponentPass && State.Opponent(player).HasPassed) return RejectionReason.OpponentPassed;

        var rejection = skill.Effect.Execute(new SkillContext(State, player, command.Cards));
        if (rejection is not null) return rejection;

        switch (skill.Definition.Cooldown.Scope)
        {
            case CooldownScope.Time:
                skill.ReadyTick = tick + State.Rules.MsToTicks(skill.Definition.Cooldown.Ms);
                break;
            case CooldownScope.Round:
                skill.UsedThisRound = true;
                break;
            case CooldownScope.Match:
                skill.UsedThisMatch = true;
                break;
        }
        LockActions(player, tick, skill.Definition.GlobalCooldownMs);
        return null;
    }

    void StartRound(List<MatchEvent> events)
    {
        State.Round++;
        if (State.Round > 1)
            foreach (var player in State.Players)
                for (var i = 0; i < State.Rules.CardsPerRound; i++)
                    DrawAtRoundStart(player);

        foreach (var player in State.Players)
        {
            player.HasPassed = false;
            player.ShowsPassed = false;
            foreach (var skill in player.Skills) skill.UsedThisRound = false;
        }

        State.Target = State.Rules.Target;
        State.Phase = MatchPhase.Round;
        State.PhaseEndTick = State.Tick + State.Rules.MsToTicks(State.Rules.RoundDurationMs);
        events.Add(new RoundStarted(State.Tick, State.Round, State.PhaseEndTick));
    }

    void ResolveRound(List<MatchEvent> events)
    {
        var (a, b) = (State.Players[0], State.Players[1]);
        var sums = new[] { State.TableSum(a), State.TableSum(b) };
        var (damageA, damageB) = DamageCalculator.Compute(sums[0], sums[1], State.Target, DamageStats.From(a.Knight), DamageStats.From(b.Knight));

        // Suit effects of every card on both tables, all at once: armor changes first, then
        // damage (absorbed by armor), then healing.
        var effects = new[] { SuitTotals(a), SuitTotals(b) };
        var armor = new[]
        {
            Math.Max(0, a.Armor + effects[0].Armor - effects[1].BreakArmor),
            Math.Max(0, b.Armor + effects[1].Armor - effects[0].BreakArmor),
        };
        var damage = new[]
        {
            damageA + ScaleTaken(effects[1].Damage, a),
            damageB + ScaleTaken(effects[0].Damage, b),
        };
        int HpAfter(int i) => Math.Min(State.Players[i].Knight.MaxHp,
            State.Players[i].Hp - Math.Max(0, damage[i] - armor[i]) + effects[i].Heal);

        // Overshoot damage lands first: if both would die, the bigger overshooter dies and the
        // other takes nothing, so busting hard can't buy a draw. Equal overshoot stays a draw.
        if (HpAfter(0) <= 0 && HpAfter(1) <= 0)
        {
            var overshootA = Math.Max(0, sums[0] - State.Target);
            var overshootB = Math.Max(0, sums[1] - State.Target);
            if (overshootA > overshootB) damage[1] = 0;
            else if (overshootB > overshootA) damage[0] = 0;
        }

        var healed = new int[2];
        for (var i = 0; i < 2; i++)
        {
            var player = State.Players[i];
            var hp = HpAfter(i);
            healed[i] = Math.Max(0, hp - (player.Hp - Math.Max(0, damage[i] - armor[i])));
            player.Armor = Math.Max(0, armor[i] - damage[i]);
            player.Hp = hp;
        }
        var (damageDealtA, damageDealtB) = (damage[0], damage[1]);
        IReadOnlyDictionary<Suit, int> SuitCounts(PlayerState player) =>
            player.Table.SelectMany(card => card.Suits).GroupBy(suit => suit).ToDictionary(g => g.Key, g => g.Count());
        var suits = new[] { SuitCounts(a), SuitCounts(b) };

        foreach (var player in State.Players)
        {
            player.DiscardPile.AddRange(player.Table);
            player.Table.Clear();
            player.RevealedToOpponent.Clear();
        }
        events.Add(new RoundResolved(State.Tick, State.Round, sums, [damageDealtA, damageDealtB], [a.Hp, b.Hp], [a.Armor, b.Armor], healed, suits));

        var result = CheckEnd();
        if (result is not null)
        {
            Finish(result, events);
            return;
        }

        State.Phase = MatchPhase.Intermission;
        State.PhaseEndTick = State.Tick + State.Rules.MsToTicks(State.Rules.IntermissionMs);
    }

    /// <summary>Forfeits in the same tick by both players end in a draw.</summary>
    void EndByForfeit(List<MatchEvent> events)
    {
        var (a, b) = (State.Players[0], State.Players[1]);
        var winner = a.Forfeited && b.Forfeited ? (int?)null : a.Forfeited ? 1 : 0;
        Finish(new MatchResult(winner, MatchEndReason.Forfeit), events);
    }

    void Finish(MatchResult result, List<MatchEvent> events)
    {
        State.Result = result;
        State.Phase = MatchPhase.Finished;
        events.Add(new MatchEnded(State.Tick, result));
    }

    SuitEffect SuitTotals(PlayerState player)
    {
        int armor = 0, breakArmor = 0, heal = 0, damage = 0;
        foreach (var suit in player.Table.SelectMany(card => card.Suits))
        {
            if (!State.Rules.SuitEffects.TryGetValue(suit, out var effect)) continue;
            armor += effect.Armor;
            breakArmor += effect.BreakArmor;
            heal += effect.Heal;
            damage += effect.Damage;
        }
        return new SuitEffect { Armor = armor, BreakArmor = breakArmor, Heal = heal, Damage = damage };
    }

    static int ScaleTaken(int damage, PlayerState target) =>
        (int)((long)damage * target.Knight.DamageTakenPercent / 100);

    MatchResult? CheckEnd()
    {
        var (a, b) = (State.Players[0], State.Players[1]);
        if (a.Hp <= 0 || b.Hp <= 0)
            return new MatchResult(a.Hp <= 0 && b.Hp <= 0 ? null : a.Hp <= 0 ? 1 : 0, MatchEndReason.HpDepleted);
        if (State.Players.All(p => p.Deck.Count == 0 && p.Hand.Count == 0))
            return new MatchResult(ByHp(a, b), MatchEndReason.OutOfCards);
        if (State.Round >= State.Rules.MaxRounds)
            return new MatchResult(ByHp(a, b), MatchEndReason.MaxRounds);
        return null;
    }

    static int? ByHp(PlayerState a, PlayerState b) => a.Hp == b.Hp ? null : a.Hp > b.Hp ? 0 : 1;

    /// <summary>Automatic draw: an empty deck gives nothing, a full hand sends the card to the discard pile.</summary>
    static void DrawAtRoundStart(PlayerState player)
    {
        if (player.Deck.Count == 0) return;
        var card = PopTop(player.Deck);
        (player.Hand.Count < player.Knight.HandLimit ? player.Hand : player.DiscardPile).Add(card);
    }

    static Card PopTop(List<Card> deck)
    {
        var card = deck[^1];
        deck.RemoveAt(deck.Count - 1);
        return card;
    }

    static void BuildDeck(MatchState state, PlayerState player)
    {
        var deck = player.Knight.Deck;
        for (var copy = 0; copy < deck.Copies; copy++)
            foreach (var (suit, rank) in deck.Cards())
                player.Deck.Add(state.CreateCard(suit, rank));
    }
}
