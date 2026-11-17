using Terminal.Gui;
using CellColor = global::Terminal.Gui.Attribute;

namespace BlackKnights.Terminal;

/// <summary>A piece of one screen row in one color.</summary>
internal readonly record struct Span(string Text, CellColor Color);

internal static class Palette
{
    public static readonly CellColor Text = CellColor.Make(Color.Gray, Color.Black);
    public static readonly CellColor Dim = CellColor.Make(Color.DarkGray, Color.Black);
    public static readonly CellColor Bright = CellColor.Make(Color.White, Color.Black);
    public static readonly CellColor Gold = CellColor.Make(Color.BrightYellow, Color.Black);
    public static readonly CellColor Red = CellColor.Make(Color.BrightRed, Color.Black);
    public static readonly CellColor Blood = CellColor.Make(Color.Red, Color.Black);
    public static readonly CellColor Green = CellColor.Make(Color.BrightGreen, Color.Black);
    public static readonly CellColor Cyan = CellColor.Make(Color.BrightCyan, Color.Black);
    public static readonly CellColor Selected = CellColor.Make(Color.Black, Color.BrightYellow);
    public static readonly CellColor Field = CellColor.Make(Color.White, Color.DarkGray);
    public static readonly CellColor Alert = CellColor.Make(Color.White, Color.Red);
}

/// <summary>
/// The whole terminal as rows of colored spans, laid out in a centered column of <see cref="LayoutWidth"/>.
/// Only rows whose content changed are redrawn; a resize redraws everything.
/// </summary>
internal sealed partial class GameScreen : Toplevel
{
    public const int Rows = 24;
    public const int LayoutWidth = 76;

    private readonly Span[][] rows = new Span[Rows][];
    private readonly bool[] dirty = new bool[Rows];
    private Rect lastBounds;

    public GameScreen()
    {
        Width = Dim.Fill();
        Height = Dim.Fill();
    }

    public Func<ConsoleKeyInfo, bool>? HandleKey { get; set; }

    public override bool ProcessKey(KeyEvent keyEvent) =>
        (ToKeyInfo(keyEvent.Key) is { } key && HandleKey?.Invoke(key) == true) || base.ProcessKey(keyEvent);

    private static ConsoleKeyInfo? ToKeyInfo(Key key)
    {
        var shift = (key & Key.ShiftMask) != 0;
        var bare = key & ~Key.ShiftMask;
        if ((bare & (Key.CtrlMask | Key.AltMask)) != 0) return null;
        ConsoleKey? special = bare switch
        {
            Key.CursorUp => ConsoleKey.UpArrow,
            Key.CursorDown => ConsoleKey.DownArrow,
            Key.CursorLeft => ConsoleKey.LeftArrow,
            Key.CursorRight => ConsoleKey.RightArrow,
            Key.Enter => ConsoleKey.Enter,
            Key.Esc => ConsoleKey.Escape,
            Key.Tab => ConsoleKey.Tab,
            Key.Backspace or Key.Delete or Key.DeleteChar => ConsoleKey.Backspace,
            _ => null
        };
        if (bare == Key.BackTab) return new ConsoleKeyInfo('\0', ConsoleKey.Tab, true, false, false);
        if (special is { } named) return new ConsoleKeyInfo('\0', named, shift, false, false);
        if ((bare & Key.SpecialMask) != 0 || (uint)bare < 32) return null;

        var character = (char)(uint)bare;
        var consoleKey = char.IsAsciiLetterOrDigit(character) ? (ConsoleKey)char.ToUpperInvariant(character)
            : character == ' ' ? ConsoleKey.Spacebar : default;
        return new ConsoleKeyInfo(character, consoleKey, shift, false, false);
    }

    public void Exit() => Application.RequestStop();

    public void Reset()
    {
        for (var row = 0; row < Rows; row++) Set(row);
    }

    private void Set(int row, params Span[] spans)
    {
        if (row is < 0 or >= Rows) return;
        if (rows[row] is { } old && old.AsSpan().SequenceEqual(spans)) return;
        rows[row] = spans;
        dirty[row] = true;
        if (row < Bounds.Height) SetNeedsDisplay(new Rect(0, row, Bounds.Width, 1));
    }

    private void Set(int row, string text, CellColor color) => Set(row, new Span(text, color));

    private void Centered(int row, params Span[] spans)
    {
        var length = spans.Sum(span => span.Text.Length);
        Set(row, [Pad((LayoutWidth - length) / 2), .. spans]);
    }

    private static Span Pad(int columns) => new(new string(' ', Math.Max(0, columns)), Palette.Text);

    private static Span Ink(string text, CellColor? color = null) => new(text, color ?? Palette.Text);

    private void Rule(int row, string caption = "", CellColor? color = null)
    {
        if (caption.Length == 0)
        {
            Set(row, new string('─', LayoutWidth), Palette.Dim);
            return;
        }
        var left = (LayoutWidth - caption.Length - 2) / 2;
        Set(row, Ink(new string('─', left) + " ", Palette.Dim), Ink(caption, color ?? Palette.Text),
            Ink(" " + new string('─', LayoutWidth - left - caption.Length - 2), Palette.Dim));
    }

    public override void Redraw(Rect bounds)
    {
        var full = !lastBounds.Equals(Bounds) || !dirty.Contains(true);
        if (full)
        {
            Driver.SetAttribute(Palette.Text);
            Clear();
            lastBounds = Bounds;
        }

        var left = Math.Max(0, (Bounds.Width - LayoutWidth) / 2);
        var width = Bounds.Width - left;
        for (var row = 0; row < Rows && row < Bounds.Height; row++)
        {
            if (!full && !dirty[row]) continue;
            Move(0, row);
            Driver.SetAttribute(Palette.Text);
            Driver.AddStr(new string(' ', left));
            var used = 0;
            foreach (var span in rows[row] ?? [])
            {
                if (used >= width) break;
                var text = span.Text.Length > width - used ? span.Text[..(width - used)] : span.Text;
                Driver.SetAttribute(span.Color);
                Driver.AddStr(text);
                used += text.Length;
            }
            Driver.SetAttribute(Palette.Text);
            Driver.AddStr(new string(' ', width - used));
            dirty[row] = false;
        }
        ClearLayoutNeeded();
        ClearNeedsDisplay();
    }
}
