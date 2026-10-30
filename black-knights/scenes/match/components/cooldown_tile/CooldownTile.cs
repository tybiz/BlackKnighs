using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>
/// One running cooldown (layout in cooldown_tile.tscn): the action's name and the time left. Not a
/// button. It drops in from the top of its column when the action is used and is removed when ready.
/// </summary>
public partial class CooldownTile : Control
{
    public const string ScenePath = "res://scenes/match/components/cooldown_tile/cooldown_tile.tscn";

    [Export] public double DropSeconds { get; set; } = 0.25;

    Control Body => GetNode<Control>("Body");

    public void Setup(string name) => GetNode<Label>("Body/Row/Name").Text = name;

    /// <param name="seconds">Time left; null shows <paramref name="note"/> instead (e.g. "used" for once-per-round skills).</param>
    public void Display(double? seconds, string note = "") =>
        GetNode<Label>("Body/Row/Time").Text = seconds is { } s ? $"{s:0.00}" : note;

    /// <summary>Falls from the top of the parent column into its place. Call after the column laid it out.</summary>
    public void Drop()
    {
        Body.Position = new Vector2(0, -(Position.Y + Size.Y));
        var tween = CreateTween().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenProperty(Body, "position:y", 0f, DropSeconds);
    }
}
