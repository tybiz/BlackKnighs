using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>Deck or discard stack with a caption (layout in pile.tscn).</summary>
public partial class Pile : VBoxContainer
{
    /// <param name="count">Shown after the caption; null shows the caption only.</param>
    public void Display(string texturePath, int? count, string caption)
    {
        GetNode<TextureRect>("Image").Texture = Textures.Load(texturePath);
        GetNode<Label>("Count").Text = count is { } n ? $"{caption} {n}" : caption;
    }
}
