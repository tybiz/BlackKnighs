using Godot;

namespace BlackKnights.Game.Presentation;

/// <summary>Palette from docs/art-direction.md.</summary>
public static class Palette
{
    public static readonly Color Ink = Color.FromHtml("#0E0E12");
    public static readonly Color Parchment = Color.FromHtml("#F2EEE3");
    public static readonly Color Stone = Color.FromHtml("#6B6B73");
    public static readonly Color Ash = Color.FromHtml("#A9A9B0");
    public static readonly Color Blood = Color.FromHtml("#B3202A");
    public static readonly Color Diamond = Color.FromHtml("#3FA0D9");
    public static readonly Color Ember = Color.FromHtml("#E8892B");
    public static readonly Color Gold = Color.FromHtml("#D9B44A");
}

/// <summary>
/// Small factory for UI built in code until the scenes get their layout in the editor and a theme
/// (themes/theme.tres) replaces these overrides.
/// </summary>
public static class Ui
{
    public static Label Label(string text = "", int size = 10, Color? color = null, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var label = new Label { Text = text, HorizontalAlignment = align, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Palette.Parchment);
        return label;
    }

    /// <summary>Flat button with the hard 2 px shadow from the art direction.</summary>
    public static Button Button(string text, Action onPressed, int size = 10)
    {
        var button = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", size);
        button.AddThemeColorOverride("font_color", Palette.Ink);
        button.AddThemeColorOverride("font_hover_color", Palette.Ink);
        button.AddThemeColorOverride("font_pressed_color", Palette.Ink);
        button.AddThemeColorOverride("font_disabled_color", Palette.Stone);
        button.AddThemeStyleboxOverride("normal", Box(Palette.Parchment, shadow: 2));
        button.AddThemeStyleboxOverride("hover", Box(Palette.Gold, shadow: 2));
        button.AddThemeStyleboxOverride("pressed", Box(Palette.Gold, shadow: 0, pressed: true));
        button.AddThemeStyleboxOverride("disabled", Box(Palette.Ash, shadow: 2));
        button.Pressed += onPressed;
        return button;
    }

    public static StyleBoxFlat Box(Color color, int shadow = 0, bool pressed = false, Color? border = null) => new()
    {
        BgColor = color,
        BorderColor = border ?? Palette.Ink,
        BorderWidthBottom = 1, BorderWidthTop = 1, BorderWidthLeft = 1, BorderWidthRight = 1,
        ShadowColor = Palette.Ink,
        ShadowSize = 0,
        ShadowOffset = new Vector2(shadow, shadow),
        ExpandMarginTop = pressed ? -1 : 0,
        ContentMarginLeft = 6, ContentMarginRight = 6, ContentMarginTop = 2, ContentMarginBottom = 2,
    };

    /// <summary>A full-screen vertical menu: title and buttons, centered.</summary>
    public static VBoxContainer CenteredColumn(Control parent, int separation = 6)
    {
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        parent.AddChild(center);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", separation);
        center.AddChild(column);
        return column;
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
