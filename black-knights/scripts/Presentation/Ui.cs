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

/// <summary>Small node helpers; nodes themselves are made in scenes.</summary>
public static class Ui
{
    public static void Clear(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }
}
