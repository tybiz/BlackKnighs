using BlackKnights.Client.Sessions;
using BlackKnights.Core;
using BlackKnights.Core.Cards;
using Terminal.Gui;
using CellColor = global::Terminal.Gui.Attribute;

namespace BlackKnights.Terminal;

internal sealed class GameScreen : Toplevel
{
    private const int MenuRows = 8;
    private sealed record Row(string Text, CellColor Color);

    private readonly Row?[] rows = new Row[22];
    private readonly bool[] dirty = new bool[22];
    private readonly CellColor standard = CellColor.Make(Color.Gray, Color.Black);
    private readonly CellColor accent = CellColor.Make(Color.BrightCyan, Color.Black);
    private readonly CellColor selected = CellColor.Make(Color.Black, Color.BrightCyan);
    private readonly CellColor highlight = CellColor.Make(Color.White, Color.Black);
    private readonly CellColor feedback = CellColor.Make(Color.White, Color.DarkGray);
    private Rect lastBounds;

    public GameScreen()
    {
        Width = Dim.Fill();
        Height = Dim.Fill();
    }

    public Func<ConsoleKey, bool>? HandleKey { get; set; }

    public override bool ProcessKey(KeyEvent keyEvent)
    {
        var key = keyEvent.Key switch
        {
            Key.CursorUp => ConsoleKey.UpArrow,
            Key.CursorDown => ConsoleKey.DownArrow,
            Key.CursorLeft => ConsoleKey.LeftArrow,
            Key.CursorRight => ConsoleKey.RightArrow,
            Key.Enter => ConsoleKey.Enter,
            Key.Esc => ConsoleKey.Escape,
            _ when (uint)keyEvent.Key is >= 32 and <= 126 => (ConsoleKey)char.ToUpperInvariant((char)keyEvent.Key),
            _ => default
        };
        return (key != default && HandleKey?.Invoke(key) == true) || base.ProcessKey(keyEvent);
    }

    public void Exit() => Application.RequestStop();

    public void Reset()
    {
        for (var row = 0; row < rows.Length; row++) Line(row, "");
    }

    public void RenderMenu(string title, string details, IReadOnlyList<string> choices, int selection)
    {
        Line(1, title.ToUpperInvariant(), accent);
        var first = Math.Clamp(selection - MenuRows + 1, 0, Math.Max(0, choices.Count - MenuRows));
        for (var i = 0; i < MenuRows; i++)
        {
            var index = first + i;
            var text = index < choices.Count ? $" {(index == selection ? ">" : " ")}  {choices[index]}  " : "";
            Line(3 + i, text, index == selection && index < choices.Count ? selected : standard);
        }

        var detailLines = details.Split('\n');
        for (var i = 0; i < detailLines.Length && i <= 7; i++)
            Line(12 + i, detailLines[i], highlight);

        Line(21, choices.Count > 0 ? "↑/↓ wybór  ·  Enter zatwierdza  ·  Esc powrót" : "Esc powrót");
    }

    public void RenderMatch(IGameSession session, MatchView match, CardId? selection,
        IReadOnlyList<CardId> targets, string roundResult, string prompt, string message)
    {
        var you = match.You;
        var opponent = match.Opponent;
        var replay = session as ReplaySession;
        var phase = match.Phase switch
        {
            MatchPhase.Round => "Pojedynek",
            MatchPhase.Intermission => "Przerwa",
            _ => "Koniec meczu"
        };
        var prefix = replay is null ? "" : "POWTÓRKA  |  ";
        var time = match.Phase == MatchPhase.Finished ? "" : $"  |  {session.SecondsUntil(match.PhaseEndTick),4:0.0} s";
        Line(1, $"{prefix}Runda {match.Round}  |  {phase}{time}  |  Cel {match.Target}", accent);

        Line(3, $"Wróg: {session.Players[opponent.Index].Name}  |  HP {opponent.Hp}/{opponent.MaxHp}  |  Pancerz {opponent.Armor}{Passed(opponent.ShowsPassed)}", highlight);
        Line(4, $"Ręka: {opponent.HandCount} kart  |  Odrzucone: {opponent.DiscardCount}");
        var hidden = Enumerable.Repeat("[??]", Math.Max(0, opponent.TableCount - opponent.RevealedTable.Count));
        Line(5, $"Stół: {string.Join(' ', opponent.RevealedTable.Select(CardTag).Concat(hidden).DefaultIfEmpty("—"))}");

        Line(7, $"Ty: {session.Players[you.Index].Name}  |  HP {you.Hp}/{you.MaxHp}  |  Pancerz {you.Armor}{Passed(you.HasPassed)}", highlight);
        Line(8, $"Talia: {you.DeckCount}  |  Odrzucone: {you.DiscardCount}");
        Line(9, $"Stół: {string.Join(' ', you.Table.Select(CardTag).DefaultIfEmpty("—"))}  |  Suma: {you.TableSum}");

        Line(11, $"Ręka ({you.Hand.Count}/{you.HandLimit})", accent);
        Line(12, string.Join(' ', you.Hand.Select(_ => "+------+")));
        Line(13, string.Join(' ', you.Hand.Select(card => $"|{CardFace(card),-6}|")));
        Line(14, string.Join(' ', you.Hand.Select(card => card.Id == selection ? "+--^^--+" : targets.Contains(card.Id) ? "+--**--+" : "+------+")));
        var focused = you.Hand.FirstOrDefault(card => card.Id == selection);
        Line(15, focused is null ? "" : $"Wybrana karta: {CardFace(focused)}  |  wartości: {string.Join('/', focused.Values)}");

        Line(16, replay is null
            ? $"Dobranie {Cooldown(you.DrawReadyTick)}  |  Zagranie {Cooldown(you.PlayReadyTick)}  |  Odrzucenie {Cooldown(you.DiscardReadyTick)}"
            : $"Czas powtórki: {(double)replay.Tick / replay.TickRate:0.0}/{(double)replay.EndTick / replay.TickRate:0.0} s");
        Line(17, replay is null
            ? string.Join("  |  ", you.Skills.Select((skill, i) => $"{i + 1} {skill.Name ?? skill.Id} [{SkillState(skill)}]"))
            : replay.IsPlaying && replay.Tick < replay.EndTick ? "Odtwarzanie" : "Powtórka zatrzymana");
        Line(18, roundResult);

        var outcome = Outcome(match.Result, you.Index);
        Line(19, outcome.Length > 0 ? outcome : prompt, accent);
        Line(20, message, message.Length == 0 ? standard : feedback);
        Line(21, replay is not null
            ? "Spacja pauza  ·  ←/→ ±5 s  ·  P perspektywa  ·  R restart  ·  Esc wróć"
            : match.Phase == MatchPhase.Finished ? "S zapisz powtórkę  ·  Enter/Esc menu"
            : "←/→ karta · Enter zagraj · Q dobierz · E odrzuć · R pas · Esc pauza");

        string Cooldown(int tick)
        {
            var seconds = session.SecondsUntil(Math.Max(you.GlobalReadyTick, tick));
            return seconds >= 0.05 ? $"{seconds:0.0}s" : "✓";
        }

        string SkillState(SkillView skill)
        {
            if (skill.UsedThisMatch) return "zużyta";
            if (skill.UsedThisRound) return "w tej rundzie";
            return skill.IsReady ? Cooldown(skill.ReadyTick) : $"{session.SecondsUntil(skill.ReadyTick):0.0}s";
        }
    }

    private static string Passed(bool passed) => passed ? "  |  PAS" : "";

    private static string Outcome(MatchResult? result, int player)
    {
        if (result is null) return "";
        var summary = result.Winner is null ? "REMIS" : result.Winner == player ? "ZWYCIĘSTWO" : "PORAŻKA";
        var reason = result.Reason switch
        {
            MatchEndReason.Forfeit => "poddanie",
            MatchEndReason.HpDepleted => "utrata HP",
            MatchEndReason.MaxRounds => "limit rund",
            MatchEndReason.OutOfCards => "brak kart",
            _ => ""
        };
        return $"{summary}  |  {reason}";
    }

    private static string CardTag(CardView card) => $"[{CardFace(card)}]";

    private static string CardFace(CardView card)
    {
        var rank = card.Rank switch
        {
            Rank.Ace => "A",
            Rank.Jack => "J",
            Rank.Queen => "Q",
            Rank.King => "K",
            { } number => ((int)number).ToString(),
            _ => "+"
        };
        var suits = new string(card.Suits.Select(suit => suit switch
        {
            Suit.Clubs => '♣',
            Suit.Diamonds => '♦',
            Suit.Hearts => '♥',
            _ => '♠'
        }).ToArray());
        return rank + suits;
    }

    public static string Rejection(RejectionReason reason) => reason switch
    {
        RejectionReason.NotInRound => "Poczekaj na następną rundę.",
        RejectionReason.AlreadyPassed => "Już spasowano w tej rundzie.",
        RejectionReason.OnGlobalCooldown or RejectionReason.OnCooldown => "Akcja jeszcze się odnawia.",
        RejectionReason.HandFull => "Ręka jest pełna.",
        RejectionReason.DeckEmpty => "Talia jest pusta.",
        RejectionReason.CardNotInHand => "Karty już nie ma na ręce.",
        RejectionReason.OpponentPassed => "Przeciwnik spasował.",
        RejectionReason.InvalidTarget => "Wybierz inne karty.",
        RejectionReason.MatchFinished => "Mecz już się zakończył.",
        _ => "Ta akcja jest niedostępna."
    };

    public override void Redraw(Rect bounds)
    {
        var full = !lastBounds.Equals(Bounds) || !dirty.Contains(true);
        if (full)
        {
            Driver.SetAttribute(standard);
            Clear();
            lastBounds = Bounds;
        }

        var width = Math.Max(0, Bounds.Width - 4);
        for (var row = 0; row < rows.Length && row < Bounds.Height; row++)
        {
            if (!full && !dirty[row]) continue;
            var line = rows[row];
            var text = line?.Text ?? "";
            Driver.SetAttribute(line?.Color ?? standard);
            Driver.Move(2, row);
            Driver.AddStr(text.Length > width ? text[..width] : text.PadRight(width));
            dirty[row] = false;
        }
        ClearLayoutNeeded();
        ClearNeedsDisplay();
    }

    private void Line(int row, string text, CellColor? color = null)
    {
        var next = new Row(text, color ?? standard);
        if (rows[row] == next) return;
        rows[row] = next;
        dirty[row] = true;
        if (row < Bounds.Height && Bounds.Width > 4)
            SetNeedsDisplay(new Rect(2, row, Bounds.Width - 4, 1));
    }
}
