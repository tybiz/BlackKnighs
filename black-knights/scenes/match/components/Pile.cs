using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>Deck or discard stack with an optional count.</summary>
public partial class Pile : Control
{
    TextureRect _image = null!;
    Label _count = null!;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(52, 82);
        MouseFilter = MouseFilterEnum.Ignore;
        _image = new TextureRect { MouseFilter = MouseFilterEnum.Ignore };
        _count = Ui.Label("", 10, Palette.Parchment, HorizontalAlignment.Center);
        _count.Position = new Vector2(0, 70);
        _count.Size = new Vector2(52, 12);
        AddChild(_image);
        AddChild(_count);
    }

    /// <param name="count">Shown under the stack; null hides it (e.g. the opponent's deck).</param>
    public void Display(string texturePath, int? count, string caption)
    {
        _image.Texture = Textures.Load(texturePath);
        _count.Text = count is { } n ? $"{caption} {n}" : caption;
    }
}
