using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>
/// A character's square portrait in a thin frame (layout in portrait.tscn): as wide as its column (like
/// the player panel below it) and as tall as it is wide. A tool script so the editor shows the same.
/// </summary>
[Tool]
public partial class Portrait : PanelContainer
{
    public override void _Ready() => Resized += () => CustomMinimumSize = new Vector2(0, Size.X);

    /// <summary>The character's <c>portrait.png</c>; the frame stays empty when there is none yet.</summary>
    public void Display(string characterId) =>
        GetNode<TextureRect>("Image").Texture = Textures.Load(AssetPaths.Portrait(characterId));
}
