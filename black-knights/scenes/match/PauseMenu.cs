using Godot;

namespace BlackKnights.Game.Scenes.Match;

/// <summary>Esc menu (layout in pause_menu.tscn): resume, forfeit, leave.</summary>
public partial class PauseMenu : Panel
{
    [Signal] public delegate void ResumeEventHandler();
    [Signal] public delegate void ForfeitEventHandler();
    [Signal] public delegate void LeaveEventHandler();

    public override void _Ready()
    {
        GetNode<Button>("%Resume").Pressed += () => EmitSignal(SignalName.Resume);
        GetNode<Button>("%Forfeit").Pressed += () => EmitSignal(SignalName.Forfeit);
        GetNode<Button>("%Leave").Pressed += () => EmitSignal(SignalName.Leave);
    }

    /// <summary>Keyboard: arrows move between the buttons, Enter presses.</summary>
    public void FocusFirst() => GetNode<Button>("%Resume").GrabFocus();
}
