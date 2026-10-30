using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>Round number and time left (layout in round_timer.tscn).</summary>
public partial class RoundTimer : VBoxContainer
{
    public void Display(string round, string time, bool urgent)
    {
        GetNode<Label>("Round").Text = round;
        var timeLabel = GetNode<Label>("Time");
        timeLabel.Text = time;
        timeLabel.Modulate = urgent ? Palette.Ember : Colors.White;
    }
}
