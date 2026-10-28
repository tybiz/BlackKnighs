using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>Round number and time left.</summary>
public partial class RoundTimer : Control
{
    Label _label = null!;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(150, 14);
        _label = Ui.Label("", 11, Palette.Parchment, HorizontalAlignment.Center);
        _label.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_label);
    }

    public void Display(string text, bool urgent) =>
        (_label.Text, _label.Modulate) = (text, urgent ? Palette.Ember : Colors.White);
}
