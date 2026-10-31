using BlackKnights.Core;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>
/// Round number and time left with two decimals (layout in round_timer.tscn). In the last
/// <see cref="UrgentSeconds"/> of a round the time turns red and pulses every second, harder the less is left.
/// </summary>
public partial class RoundTimer : VBoxContainer
{
    const double UrgentSeconds = 5;
    /// <summary>Peak scale of a pulse: from the first urgent second to the last.</summary>
    const float SmallestPulse = 1.15f, BiggestPulse = 1.6f;

    int _lastWholeSecond = -1;
    Tween? _pulse;

    Label TimeLabel => GetNode<Label>("Time");

    public void Display(string round, MatchPhase phase, double secondsLeft)
    {
        GetNode<Label>("Round").Text = round;
        var left = Math.Max(0, secondsLeft);
        TimeLabel.Text = phase switch
        {
            MatchPhase.Round => $"{left:0.00}s",
            MatchPhase.Intermission => $"next {left:0.00}s",
            _ => "",
        };

        var urgent = phase == MatchPhase.Round && left < UrgentSeconds;
        TimeLabel.Modulate = urgent ? Palette.Blood : Colors.White;
        var wholeSecond = (int)Math.Ceiling(left);
        if (urgent && wholeSecond != _lastWholeSecond && left > 0) Pulse(left);
        _lastWholeSecond = urgent ? wholeSecond : -1;
    }

    void Pulse(double left)
    {
        var label = TimeLabel;
        label.PivotOffset = label.Size / 2;
        var peak = Mathf.Lerp(BiggestPulse, SmallestPulse, (float)(left / UrgentSeconds));
        _pulse?.Kill();
        label.Scale = Vector2.One * peak;
        _pulse = CreateTween();
        _pulse.TweenProperty(label, "scale", Vector2.One, 0.45).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }
}
