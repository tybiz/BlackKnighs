using Godot;

namespace BlackKnights.Game.Presentation;

/// <summary>Palette from docs/art-direction.md.</summary>
public static class Palette
{
    public static readonly Color Black = Color.FromHtml("#000000");
    public static readonly Color White = Color.FromHtml("#FFFFFF");
    public static readonly Color Stone = Color.FromHtml("#6B6B73");
    public static readonly Color Ash = Color.FromHtml("#A9A9B0");
    public static readonly Color Blood = Color.FromHtml("#B3202A");
    public static readonly Color Diamond = Color.FromHtml("#3FA0D9");
    public static readonly Color Ember = Color.FromHtml("#E8892B");
    public static readonly Color Gold = Color.FromHtml("#D9B44A");
}

/// <summary>
/// For the few nodes that depend on content and are created at runtime (knight and bot lists, cards).
/// Styling comes from themes/theme.tres; static layout belongs in the scenes.
/// </summary>
public static class Ui
{
    public static Label Label(string text, int size = 8, Color? color = null)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        if (size != 8) label.AddThemeFontSizeOverride("font_size", size);
        if (color is { } c) label.AddThemeColorOverride("font_color", c);
        return label;
    }

    public static Button Button(string text, Action onPressed, int size = 8)
    {
        var button = new Button { Text = text };
        if (size != 8) button.AddThemeFontSizeOverride("font_size", size);
        button.Pressed += onPressed;
        return button;
    }

    public static void Clear(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }
}
