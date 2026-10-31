using Godot;

namespace BlackKnights.Game.Scenes.Select;

/// <summary>One knight or opponent in a select list: a button and an optional grey description (layout in list_entry.tscn).</summary>
public partial class ListEntry : VBoxContainer
{
	public const string ScenePath = "res://scenes/select/list_entry/list_entry.tscn";

	public Button Button => GetNode<Button>("Button");

	public void Display(string title, string? description)
	{
		Button.Text = title;
		var label = GetNode<Label>("Description");
		label.Text = description ?? "";
		label.Visible = description is not null;
	}
}
