using Godot;

namespace BlackKnights.Game.Scenes.Ui;

/// <summary>Textured button with a title-font caption (layout and textures in fancy_button.tscn).</summary>
[Tool]
public partial class FancyButton : TextureButton
{
    string _text = "Button";

    [Export]
    public string Text
    {
        get => _text;
        set
        {
            _text = value;
            if (GetNodeOrNull<Label>("Label") is { } label) label.Text = value;
        }
    }

    public override void _Ready() => GetNode<Label>("Label").Text = _text;
}
