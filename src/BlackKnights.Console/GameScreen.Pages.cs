namespace BlackKnights.Terminal;

internal sealed partial class GameScreen
{
    private const int ItemsWidth = 48;
    private const int LastBodyRow = 19;

    private static readonly Dictionary<char, string[]> Glyphs = new()
    {
        ['B'] = ["███ ", "█  █", "███ ", "█  █", "███ "],
        ['L'] = ["█   ", "█   ", "█   ", "█   ", "████"],
        ['A'] = [" ██ ", "█  █", "████", "█  █", "█  █"],
        ['C'] = [" ███", "█   ", "█   ", "█   ", " ███"],
        ['K'] = ["█  █", "█ █ ", "██  ", "█ █ ", "█  █"],
        ['N'] = ["█  █", "██ █", "█ ██", "█  █", "█  █"],
        ['I'] = ["███", " █ ", " █ ", " █ ", "███"],
        ['G'] = [" ███", "█   ", "█ ██", "█  █", " ███"],
        ['H'] = ["█  █", "█  █", "████", "█  █", "█  █"],
        ['T'] = ["█████", "  █  ", "  █  ", "  █  ", "  █  "],
        ['S'] = [" ███", "█   ", " ██ ", "   █", "███ "],
        [' '] = ["  ", "  ", "  ", "  ", "  "]
    };

    /// <summary>"BLACK KNIGHTS" in block letters, five rows.</summary>
    private static readonly string[] Logo = Enumerable.Range(0, 5)
        .Select(row => string.Join(' ', "BLACK KNIGHTS".Select(letter => Glyphs[letter][row])))
        .ToArray();

    private const string Ornament = "─────────────  ♠  ♥  ♣  ♦  ─────────────";

    /// <summary>The logo wiped in from the left; <paramref name="progress"/> runs from 0 to 1.</summary>
    public void RenderSplash(double progress, string status)
    {
        var shown = (int)Math.Round(Logo[0].Length * Math.Clamp(progress, 0, 1));
        for (var row = 0; row < Rows; row++)
        {
            var logoRow = row - 7;
            if (logoRow is >= 0 and < 5)
            {
                var line = Logo[logoRow];
                Set(row, Pad((LayoutWidth - line.Length) / 2), Ink(line[..shown], Palette.Gold),
                    Ink(shown < line.Length ? "▌" : "", Palette.Bright));
            }
            else if (row == 13) Centered(row, Ink(progress >= 1 ? Ornament : "", Palette.Dim));
            else if (row == 16) Centered(row, Ink(status, Palette.Dim));
            else Set(row);
        }
    }

    public void RenderPage(Page page)
    {
        int bodyStart;
        if (page.Banner)
        {
            Set(0);
            for (var i = 0; i < Logo.Length; i++) Centered(1 + i, Ink(Logo[i], Palette.Gold));
            Centered(6, Ink(Ornament, Palette.Dim));
            Centered(7, Ink(page.Subtitle, Palette.Dim));
            Set(8);
            bodyStart = 9;
        }
        else
        {
            Set(0);
            Centered(1, Ink("═══  ", Palette.Dim), Ink(page.Title.ToUpperInvariant(), Palette.Gold), Ink("  ═══", Palette.Dim));
            Centered(2, Ink(page.Subtitle, Palette.Dim));
            Set(3);
            bodyStart = 4;
        }

        var row = bodyStart;
        var bodyRows = page.Items.Count == 0 ? LastBodyRow - bodyStart + 1 : page.Body.Count;
        page.Scroll = Math.Clamp(page.Scroll, 0, Math.Max(0, page.Body.Count - bodyRows));
        foreach (var line in page.Body.Skip(page.Scroll).Take(bodyRows))
        {
            if (page.CenterBody) Centered(row++, line);
            else Set(row++, [Pad(2), .. line]);
        }
        if (page.Body.Count > 0 && page.Items.Count > 0) Set(row++);

        var itemRows = Math.Max(0, LastBodyRow - row + 1);
        var first = Math.Clamp(page.Focus - itemRows + 1, 0, Math.Max(0, page.Items.Count - itemRows));
        for (var index = first; index < page.Items.Count && index < first + itemRows; index++)
            Set(row++, [Pad((LayoutWidth - ItemsWidth) / 2), .. Item(page.Items[index], index == page.Focus)]);
        while (row <= LastBodyRow) Set(row++);

        Centered(20, Ink(page.Focused?.Description ?? "", Palette.Dim));
        Centered(21, page.Error.Length > 0 ? Ink(page.Error, Palette.Red) : Ink(page.Notice, Palette.Green));
        Rule(22);
        Centered(23, Ink(page.Footer ?? Footer(page), Palette.Dim));
    }

    private static string Footer(Page page)
    {
        if (page.Items.Count == 0) return "↑/↓ scroll  ·  Esc back";
        if (page.Items.Any(item => item is FieldItem)) return "↑/↓ or Tab field  ·  type to enter text  ·  Enter next  ·  Esc back";
        if (page.Items.Any(item => item is ChoiceItem)) return "↑/↓ select  ·  ←/→ change  ·  Enter confirm  ·  Esc back";
        return "↑/↓ select  ·  Enter confirm  ·  Esc back";
    }

    private static Span[] Item(PageItem item, bool focused)
    {
        switch (item)
        {
            case ButtonItem button:
                return focused
                    ? [Ink($" ▶ {button.Text}".PadRight(ItemsWidth), Palette.Selected)]
                    : [Ink($"   {button.Text}")];
            case FieldItem field:
            {
                const int box = 30;
                var value = field.Secret ? new string('•', field.Value.Length) : field.Value;
                // While typing the end of a long value stays visible, otherwise its start.
                var shown = value.Length <= box - 2 ? value : focused ? value[^(box - 2)..] : value[..(box - 3)] + "…";
                return
                [
                    Ink($"   {field.Label}".PadRight(ItemsWidth - box), focused ? Palette.Gold : Palette.Text),
                    Ink($" {shown}{(focused ? "▌" : "")}".PadRight(box), focused ? Palette.Selected : Palette.Field)
                ];
            }
            case ChoiceItem choice:
            {
                var value = choice.Options.Count > 0 ? choice.Options[choice.Index] : "";
                return
                [
                    Ink($"   {choice.Label}".PadRight(18), focused ? Palette.Gold : Palette.Text),
                    Ink("◀ ", focused ? Palette.Gold : Palette.Dim),
                    Ink(value, focused ? Palette.Bright : Palette.Text),
                    Ink(" ▶", focused ? Palette.Gold : Palette.Dim)
                ];
            }
            default:
                return [];
        }
    }

    /// <summary>Splits text into lines of at most <paramref name="width"/> columns, keeping its line breaks.</summary>
    public static IEnumerable<string> Wrap(string text, int width = LayoutWidth - 8)
    {
        foreach (var paragraph in text.Split('\n'))
        {
            var line = "";
            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.Length > 0 && line.Length + 1 + word.Length > width)
                {
                    yield return line;
                    line = word;
                }
                else line = line.Length == 0 ? word : $"{line} {word}";
            }
            yield return line;
        }
    }
}
