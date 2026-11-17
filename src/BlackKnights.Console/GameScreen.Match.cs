using BlackKnights.Client.Sessions;
using BlackKnights.Core;
using BlackKnights.Core.Cards;
using CellColor = global::Terminal.Gui.Attribute;

namespace BlackKnights.Terminal;

/// <summary>Everything the match screen shows in one frame.</summary>
/// <param name="Knights">Knight names by player index.</param>
/// <param name="Resolved">The last resolved round, kept until the next one starts.</param>
/// <param name="Clock">Seconds since the screen opened, for animations.</param>
internal sealed record MatchFrame(
    IGameSession Session,
    MatchView View,
    IReadOnlyList<string> Knights,
    CardId? Selection,
    IReadOnlyList<CardId> Targets,
    RoundResolved? Resolved,
    string Prompt,
    string Message,
    ResultPanel? Result,
    double Clock);

internal sealed record ResultPanel(string Title, CellColor Color, IReadOnlyList<string> Lines, string Keys);

internal sealed partial class GameScreen
{
    private enum Look { Normal, Selected, Target, Hidden, Revealed }

    private const int CardWidth = 7;
    private const int SumColumn = 58;
    private const int HpBarCells = 20;

    public void RenderMatch(MatchFrame frame)
    {
        var view = frame.View;
        var you = view.You;
        var opponent = view.Opponent;
        var replay = frame.Session as ReplaySession;
        var players = frame.Session.Players;

        Set(0);
        Set(1, Header(frame, replay));
        Set(2);

        Set(3, PlayerHeader("FOE", Palette.Red, players[opponent.Index].Name, frame.Knights[opponent.Index],
            opponent.Hp, opponent.MaxHp, opponent.Armor, opponent.ShowsPassed));
        Set(4, Pad(7), Ink("Hand ", Palette.Dim), Ink(new string('▮', opponent.HandCount), Palette.Text),
            Ink($"   Discarded {opponent.DiscardCount}", Palette.Dim));

        var hidden = Math.Max(0, opponent.TableCount - opponent.RevealedTable.Count);
        var theirCards = opponent.RevealedTable.Select(card => ((CardView?)card, Look.Revealed))
            .Concat(Enumerable.Repeat(((CardView?)null, Look.Hidden), hidden));
        var theirs = frame.Resolved is { } resolvedTheirs
            ? Sum(resolvedTheirs.Sums[opponent.Index].ToString(), SumColor(resolvedTheirs.Sums[opponent.Index], view.Target), resolvedTheirs.Suits[opponent.Index])
            : Sum("?", Palette.Bright, Count(opponent.RevealedTable));
        TableRows(5, theirCards, theirs);

        Set(8, Separator(frame));

        var yours = frame.Resolved is { } resolvedYours
            ? Sum(resolvedYours.Sums[you.Index].ToString(), SumColor(resolvedYours.Sums[you.Index], view.Target), resolvedYours.Suits[you.Index])
            : Sum(you.TableSum.ToString(), SumColor(you.TableSum, view.Target), Count(you.Table));
        TableRows(9, you.Table.Select(card => ((CardView?)card, Look.Normal)), yours);

        Set(12, PlayerHeader("YOU", Palette.Gold, players[you.Index].Name, frame.Knights[you.Index],
            you.Hp, you.MaxHp, you.Armor, you.HasPassed));
        Set(13, Pad(7), Ink(replay is null ? $"Deck {you.DeckCount}   Discarded {you.DiscardCount}" : $"Discarded {you.DiscardCount}", Palette.Dim));

        if (frame.Result is { } result)
        {
            ResultRows(result);
        }
        else
        {
            var focused = you.Hand.FirstOrDefault(card => card.Id == frame.Selection);
            Set(14, Ink($"  HAND {you.Hand.Count}/{you.HandLimit}", Palette.Gold),
                Ink(focused is null ? "" : $"   selected {Face(focused)} · values {string.Join('/', focused.Values)}", Palette.Dim));
            HandRows(15, you.Hand, frame.Selection, frame.Targets);
            if (replay is null) ActionRows(frame);
            else ReplayRows(replay, players[you.Index].Name);
        }

        Centered(21, frame.Message.Length > 0 ? Ink(frame.Message, Palette.Red) : Ink(frame.Prompt, Palette.Cyan));
        Rule(22);
        Centered(23, Ink(MatchKeys(frame, replay), Palette.Dim));
    }

    private static Span[] Header(MatchFrame frame, ReplaySession? replay)
    {
        var view = frame.View;
        var spans = new List<Span>
        {
            Ink("═══ ", Palette.Dim),
            Ink(replay is null ? "" : "REPLAY · ", Palette.Cyan),
            Ink($"ROUND {view.Round}", Palette.Gold),
            Ink($" · {Texts.Phase(view.Phase)} ", Palette.Text)
        };
        var right = new List<Span> { Ink(" Target ", Palette.Dim), Ink(view.Target.ToString(), Palette.Bright) };
        if (view.Phase != MatchPhase.Finished)
        {
            var left = frame.Session.SecondsUntil(view.PhaseEndTick);
            // Under five seconds the clock turns red and flashes at every whole second.
            var color = view.Phase != MatchPhase.Round ? Palette.Dim
                : left >= 5 ? Palette.Bright
                : left % 1 > 0.8 ? Palette.Alert : Palette.Red;
            right.Add(Ink(" ═══ ", Palette.Dim));
            right.Add(Ink($" {left:0.00} s ", color));
        }
        right.Add(Ink(" ═══", Palette.Dim));
        var fill = LayoutWidth - spans.Sum(s => s.Text.Length) - right.Sum(s => s.Text.Length);
        return [.. spans, Ink(new string('═', Math.Max(0, fill)), Palette.Dim), .. right];
    }

    private static Span[] PlayerHeader(string role, CellColor roleColor, string name, string knight,
        int hp, int maxHp, int armor, bool passed)
    {
        Span[] left = [Ink($"  {role,-5}", roleColor), Ink(name, Palette.Bright), Ink($" · {knight}", Palette.Dim)];
        var ratio = maxHp == 0 ? 0 : (double)hp / maxHp;
        var filled = (int)Math.Ceiling(HpBarCells * Math.Clamp(ratio, 0, 1));
        var barColor = ratio > 0.5 ? Palette.Green : ratio > 0.25 ? Palette.Gold : Palette.Red;
        Span[] right =
        [
            Ink(passed ? " PASSED " : "        ", passed ? Palette.Selected : Palette.Text),
            Ink("  HP ", Palette.Dim),
            Ink(new string('█', filled), barColor),
            Ink(new string('░', HpBarCells - filled), Palette.Dim),
            Ink($" {hp,2}/{maxHp,-2}", Palette.Bright),
            Ink($"  ◆{armor}", armor > 0 ? Palette.Cyan : Palette.Dim)
        ];
        return Join(left, right);
    }

    /// <summary>Left spans, then right spans ending at the layout's right edge.</summary>
    private static Span[] Join(Span[] left, Span[] right)
    {
        var gap = LayoutWidth - left.Sum(s => s.Text.Length) - right.Sum(s => s.Text.Length);
        return [.. left, Pad(gap), .. right];
    }

    private static Span[] Separator(MatchFrame frame)
    {
        if (frame.Resolved is not { } resolved) return [Ink(new string('─', LayoutWidth), Palette.Dim)];
        int me = frame.View.You.Index, them = frame.View.Opponent.Index;
        string Change(int i) => resolved.Healed[i] > 0 ? $"−{resolved.Damage[i]} +{resolved.Healed[i]}" : $"−{resolved.Damage[i]}";
        var caption = $" Round {resolved.Round}: {resolved.Sums[me]} vs {resolved.Sums[them]}  ·  you {Change(me)}  ·  foe {Change(them)} ";
        var color = resolved.Damage[me] > resolved.Damage[them] ? Palette.Red
            : resolved.Damage[me] < resolved.Damage[them] ? Palette.Green : Palette.Bright;
        var left = (LayoutWidth - caption.Length) / 2;
        return
        [
            Ink(new string('─', left), Palette.Dim), Ink(caption, color),
            Ink(new string('─', Math.Max(0, LayoutWidth - left - caption.Length)), Palette.Dim)
        ];
    }

    private static IReadOnlyDictionary<Suit, int> Count(IEnumerable<CardView> cards) =>
        cards.SelectMany(card => card.Suits).GroupBy(suit => suit).ToDictionary(group => group.Key, group => group.Count());

    private static CellColor SumColor(int sum, int target) =>
        sum > target ? Palette.Red : sum == target ? Palette.Green : Palette.Bright;

    /// <summary>The three rows of the total shown next to a table: caption, sum, suit counts.</summary>
    private static Span[][] Sum(string sum, CellColor color, IReadOnlyDictionary<Suit, int> suits)
    {
        var counts = new List<Span>();
        foreach (var suit in new[] { Suit.Clubs, Suit.Diamonds, Suit.Hearts, Suit.Spades })
        {
            var count = suits.GetValueOrDefault(suit);
            counts.Add(Ink($"{Texts.Symbol(suit)}{count} ", count == 0 ? Palette.Dim : Texts.IsRed(suit) ? Palette.Red : Palette.Bright));
        }
        return [[Ink("TOTAL", Palette.Dim)], [Ink(sum, color)], [.. counts]];
    }

    private void TableRows(int row, IEnumerable<(CardView? Card, Look Look)> cards, Span[][] sum)
    {
        var drawn = Cards(cards.ToArray());
        string[] labels = ["", "  Table ", ""];
        for (var i = 0; i < 3; i++)
        {
            Span[] left = [Ink(labels[i].PadRight(8), Palette.Dim), .. (drawn.Length > 0 ? drawn[i] : i == 1 ? [Ink("—", Palette.Dim)] : [])];
            var used = left.Sum(s => s.Text.Length);
            Set(row + i, [.. left, Pad(SumColumn - used), .. sum[i]]);
        }
    }

    /// <summary>The hand in four rows; the selected card sits one row higher than the rest.</summary>
    private void HandRows(int row, IReadOnlyList<CardView> hand, CardId? selection, IReadOnlyList<CardId> targets)
    {
        var lines = Enumerable.Range(0, 4).Select(_ => new List<Span> { Pad(2) }).ToArray();
        foreach (var card in hand)
        {
            var look = card.Id == selection ? Look.Selected : targets.Contains(card.Id) ? Look.Target : Look.Normal;
            var drawn = Cards([(card, look)]);
            var lift = look == Look.Selected ? 0 : 1;
            for (var i = 0; i < 4; i++)
            {
                var part = i - lift;
                lines[i].AddRange(part is >= 0 and < 3 ? drawn[part] : [Pad(CardWidth + 1)]);
            }
        }
        if (hand.Count == 0) lines[1].Add(Ink("Empty hand: draw a card (Q).", Palette.Dim));
        for (var i = 0; i < 4; i++) Set(row + i, lines[i].ToArray());
    }

    /// <summary>Cards side by side as three rows of spans (top edge, face, bottom edge).</summary>
    private static Span[][] Cards(IReadOnlyList<(CardView? Card, Look Look)> cards)
    {
        if (cards.Count == 0) return [];
        var rows = new[] { new List<Span>(), new List<Span>(), new List<Span>() };
        foreach (var (card, look) in cards)
        {
            var border = look switch
            {
                Look.Selected => Palette.Gold,
                Look.Target or Look.Revealed => Palette.Cyan,
                Look.Hidden => Palette.Dim,
                _ => Palette.Text
            };
            rows[0].Add(Ink("┌─────┐", border));
            rows[1].Add(Ink("│", border));
            if (card is null) rows[1].Add(Ink("░░░░░", Palette.Dim));
            else
            {
                var face = Face(card);
                var pad = Math.Max(0, 5 - face.Length);
                rows[1].Add(Pad(pad / 2));
                rows[1].Add(Ink(Texts.RankLabel(card.Rank), look == Look.Selected ? Palette.Gold : Palette.Bright));
                foreach (var suit in card.Suits.Take(5 - Texts.RankLabel(card.Rank).Length))
                    rows[1].Add(Ink(Texts.Symbol(suit).ToString(), Texts.IsRed(suit) ? Palette.Red : Palette.Bright));
                rows[1].Add(Pad(pad - pad / 2));
            }
            rows[1].Add(Ink("│", border));
            rows[2].Add(Ink(look == Look.Target ? "└──✓──┘" : "└─────┘", border));
            for (var i = 0; i < 3; i++) rows[i].Add(Pad(1));
        }
        return rows.Select(row => row.ToArray()).ToArray();
    }

    private static string Face(CardView card) => Texts.RankLabel(card.Rank) + new string(card.Suits.Select(Texts.Symbol).ToArray());

    private void ActionRows(MatchFrame frame)
    {
        var view = frame.View;
        var you = view.You;
        var session = frame.Session;

        Span Ready(int tick)
        {
            var seconds = session.SecondsUntil(Math.Max(you.GlobalReadyTick, tick));
            return seconds >= 0.05 ? Ink($"{seconds:0.0}s", Palette.Dim) : Ink("✓", Palette.Green);
        }

        Set(19, Pad(2),
            Ink("[Q] ", Palette.Gold), Ink("Draw "), Ready(you.DrawReadyTick),
            Ink("   [Enter] ", Palette.Gold), Ink("Play "), Ready(you.PlayReadyTick),
            Ink("   [E] ", Palette.Gold), Ink("Discard "), Ready(you.DiscardReadyTick),
            Ink("   [R] ", Palette.Gold), you.HasPassed ? Ink("Passed", Palette.Dim) : Ink("Pass"));

        var skills = new List<Span> { Pad(2) };
        for (var i = 0; i < you.Skills.Count; i++)
        {
            var skill = you.Skills[i];
            skills.Add(Ink($"[{i + 1}] ", Palette.Gold));
            skills.Add(Ink($"{skill.Name ?? skill.Id} "));
            skills.Add(skill.UsedThisMatch ? Ink("used", Palette.Dim)
                : skill.UsedThisRound ? Ink("used this round", Palette.Dim)
                : skill.IsReady ? Ready(skill.ReadyTick)
                : Ink($"{session.SecondsUntil(skill.ReadyTick):0.0}s", Palette.Dim));
            skills.Add(Pad(3));
        }
        Set(20, skills.ToArray());
    }

    private void ReplayRows(ReplaySession replay, string perspective)
    {
        const int bar = 40;
        var progress = replay.EndTick == 0 ? 1 : Math.Clamp((double)replay.Tick / replay.EndTick, 0, 1);
        var filled = (int)Math.Round(bar * progress);
        var playing = replay.IsPlaying && replay.Tick < replay.EndTick;
        Set(19, Pad(2), Ink(playing ? "▶ " : "❚❚ ", Palette.Gold),
            Ink(new string('█', filled), Palette.Cyan), Ink(new string('░', bar - filled), Palette.Dim),
            Ink($"  {(double)replay.Tick / replay.TickRate:0.0} / {(double)replay.EndTick / replay.TickRate:0.0} s", Palette.Bright));
        Set(20, Pad(2), Ink("Seen by: ", Palette.Dim), Ink(perspective, Palette.Bright));
    }

    private void ResultRows(ResultPanel result)
    {
        const int width = 52;
        Set(14);
        Centered(15, Ink("╔" + new string('═', width - 2) + "╗", result.Color));
        Centered(16, Ink("║", result.Color), Ink(Center(result.Title, width - 2), result.Color), Ink("║", result.Color));
        for (var i = 0; i < 2; i++)
        {
            var line = i < result.Lines.Count ? result.Lines[i] : "";
            Centered(17 + i, Ink("║", result.Color), Ink(Center(line, width - 2), Palette.Bright), Ink("║", result.Color));
        }
        Centered(19, Ink("╚" + new string('═', width - 2) + "╝", result.Color));
        Centered(20, Ink(result.Keys, Palette.Gold));
    }

    private static string Center(string text, int width)
    {
        if (text.Length >= width) return text[..width];
        var left = (width - text.Length) / 2;
        return new string(' ', left) + text + new string(' ', width - text.Length - left);
    }

    private static string MatchKeys(MatchFrame frame, ReplaySession? replay)
    {
        if (replay is not null) return "Space pause  ·  ←/→ ±5 s  ·  P switch player  ·  R restart  ·  Esc back";
        if (frame.Result is not null) return "";
        if (frame.Prompt.Length > 0) return "←/→ card  ·  Enter pick  ·  Esc cancel";
        return "←/→ select card  ·  1–9 skills  ·  Esc pause and forfeit";
    }
}
