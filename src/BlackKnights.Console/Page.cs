namespace BlackKnights.Terminal;

/// <summary>
/// A menu or form screen: optional text above a list of items the player moves through with the arrows.
/// Without items the arrows scroll the text.
/// </summary>
internal sealed class Page
{
    public required string Title { get; init; }
    public string Subtitle { get; set; } = "";

    /// <summary>The big logo instead of the title (home screen).</summary>
    public bool Banner { get; init; }

    /// <summary>Centers every text line instead of aligning it left.</summary>
    public bool CenterBody { get; init; }

    public IReadOnlyList<Span[]> Body { get; set; } = [];
    public IReadOnlyList<PageItem> Items { get; set; } = [];
    public int Focus { get; set; }
    public int Scroll { get; set; }
    public string Error { get; set; } = "";
    public string Notice { get; set; } = "";
    public string? Footer { get; init; }
    public required Action Back { get; init; }

    public PageItem? Focused => Focus < Items.Count ? Items[Focus] : null;

    public void FocusOn(PageItem item) => Focus = Math.Max(0, Items.ToList().IndexOf(item));
}

internal abstract class PageItem
{
    public string? Description { get; init; }
}

internal sealed class ButtonItem(string text, Action select) : PageItem
{
    public string Text { get; set; } = text;
    public Action Select { get; } = select;
}

/// <summary>Text the player types; Enter runs <see cref="Submit"/> or moves to the next item.</summary>
internal sealed class FieldItem(string label) : PageItem
{
    public string Label { get; } = label;
    public string Value { get; set; } = "";
    public bool Secret { get; init; }
    public int MaxLength { get; init; } = 64;
    public Action? Submit { get; set; }
}

/// <summary>One of several options, switched with the left and right arrows.</summary>
internal sealed class ChoiceItem(string label, IReadOnlyList<string> options) : PageItem
{
    public string Label { get; } = label;
    public IReadOnlyList<string> Options { get; } = options;
    public int Index { get; set; }
    public Action<int>? Changed { get; init; }
}
