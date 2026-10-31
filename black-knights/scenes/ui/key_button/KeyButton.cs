using Godot;

namespace BlackKnights.Game.Scenes.Ui;

/// <summary>Button with its keyboard shortcut shown at the right edge, e.g. "Pass  R" (layout in key_button.tscn).</summary>
[Tool]
public partial class KeyButton : Button
{
    string _key = "";

    [Export]
    public string Key
    {
        get => _key;
        set
        {
            _key = value;
            if (GetNodeOrNull<Label>("Key") is { } label) label.Text = value;
        }
    }

    public override void _Ready() => GetNode<Label>("Key").Text = _key;
}
