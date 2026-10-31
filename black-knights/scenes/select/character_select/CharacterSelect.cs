using BlackKnights.Core.Content;
using BlackKnights.Game.Autoload;
using Godot;

namespace BlackKnights.Game.Scenes.Select;

/// <summary>Layout in character_select.tscn; one entry per knight from content. Becomes the torch-lit hall later.</summary>
public partial class CharacterSelect : ColorRect
{
	static readonly PackedScene EntryScene = GD.Load<PackedScene>(ListEntry.ScenePath);

	public override void _Ready()
	{
		var list = GetNode<VBoxContainer>("%List");
		foreach (var knight in App.Instance.Content.Knights)
		{
			var entry = EntryScene.Instantiate<ListEntry>();
			list.AddChild(entry);
			entry.Display($"{knight.Name}  -  {knight.MaxHp} HP", Describe(knight));
			entry.Button.Pressed += () =>
			{
				App.Instance.KnightId = knight.Id;
				App.Instance.GoTo(App.Instance.CampaignLevel is null ? ScenePaths.OpponentSelect : ScenePaths.LoreStop);
			};
		}
		GetNode<Button>("%Back").Pressed += () => App.Instance.GoTo(ScenePaths.MainMenu);
		list.GetChildren().OfType<ListEntry>().FirstOrDefault()?.Button.GrabFocus();
	}

	static string Describe(KnightDefinition knight)
	{
		var parts = knight.Skills.Select(s => $"skill: {s.Name ?? s.Id}")
			.Concat(knight.Passives.Select(p => $"passive: {p.Effect}"))
			.Append($"hand {knight.HandLimit}");
		return "    " + string.Join(", ", parts);
	}
}
