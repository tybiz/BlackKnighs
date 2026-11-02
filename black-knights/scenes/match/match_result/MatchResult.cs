using BlackKnights.Client.Sessions;
using BlackKnights.Core;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Match;

/// <summary>Result overlay (layout in match_result.tscn): outcome, reason, rating change, next actions.</summary>
public partial class MatchResult : Control
{
	[Signal] public delegate void PlayAgainEventHandler();
	[Signal] public delegate void LeaveEventHandler();

	public override void _Ready()
	{
		GetNode<Button>("%PlayAgain").Pressed += () => EmitSignal(SignalName.PlayAgain);
		GetNode<Button>("%Leave").Pressed += () => EmitSignal(SignalName.Leave);
	}

	/// <summary>"Play again" offline; online it goes back to the lobby.</summary>
	public string PlayAgainText
	{
		set => GetNode<Button>("%PlayAgain").Text = value;
	}

	public void Display(SessionResult result)
	{
		var title = GetNode<Label>("%Title");
		title.Text = UiText.Outcome(result.Outcome);
		title.AddThemeColorOverride("font_color", result.Outcome switch
		{
			MatchOutcome.Win => Palette.Gold,
			MatchOutcome.Loss => Palette.Blood,
			_ => Palette.White,
		});
		GetNode<Label>("%Details").Text = UiText.EndReason(result.Result.Reason)
			+ (result.RatingAfter is { } after ? $"\nRating {result.RatingBefore} -> {after}  ({result.Rank})" : "");
		Visible = true;
		GetNode<Button>("%PlayAgain").GrabFocus();
	}
}
