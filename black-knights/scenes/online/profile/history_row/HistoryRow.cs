using BlackKnights.Contracts;
using BlackKnights.Core;
using BlackKnights.Game.Autoload;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Online;

/// <summary>One finished match in the profile's history (layout in history_row.tscn).</summary>
public partial class HistoryRow : HBoxContainer
{
	public const string ScenePath = "res://scenes/online/profile/history_row/history_row.tscn";

	public void Display(MatchHistoryEntry entry)
	{
		var outcome = GetNode<Label>("Outcome");
		outcome.Text = entry.Outcome.ToString();
		outcome.AddThemeColorOverride("font_color", entry.Outcome switch
		{
			MatchOutcome.Win => Palette.Gold,
			MatchOutcome.Loss => Palette.Blood,
			_ => Palette.Ash,
		});

		GetNode<Label>("Opponent").Text = $"vs {entry.OpponentUsername ?? "?"}";
		GetNode<Label>("Knights").Text = $"{KnightName(entry.YourKnightId)} vs {KnightName(entry.OpponentKnightId)}";

		var rating = GetNode<Label>("Rating");
		var change = entry.RatingAfter - entry.RatingBefore;
		rating.Text = change is { } c ? (c >= 0 ? $"+{c}" : $"{c}") : entry.Mode.ToString();
		rating.AddThemeColorOverride("font_color", change switch { > 0 => Palette.Gold, < 0 => Palette.Blood, _ => Palette.Stone });
	}

	static string KnightName(string id) => App.Instance.Content.FindKnight(id)?.Name ?? id;
}
