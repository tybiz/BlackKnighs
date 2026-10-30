using BlackKnights.Core.Content;
using BlackKnights.Game.Autoload;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Select;

/// <summary>Layout in character_select.tscn; one entry per knight from content. Becomes the torch-lit hall later.</summary>
public partial class CharacterSelect : ColorRect
{
	public override void _Ready()
	{
		var list = GetNode<VBoxContainer>("%List");
		foreach (var knight in App.Instance.Content.Knights)
		{
			list.AddChild(Ui.Button($"{knight.Name}  -  {knight.MaxHp} HP", () =>
			{
				App.Instance.KnightId = knight.Id;
				App.Instance.GoTo(ScenePaths.OpponentSelect);
			}, 16));
			list.AddChild(Ui.Label(Describe(knight), 8, Palette.Ash));
		}
		GetNode<Button>("%Back").Pressed += () => App.Instance.GoTo(ScenePaths.MainMenu);
		list.GetChildren().OfType<Button>().FirstOrDefault()?.GrabFocus();
	}

	static string Describe(KnightDefinition knight)
	{
		var parts = knight.Skills.Select(s => $"skill: {s.Name ?? s.Id}")
			.Concat(knight.Passives.Select(p => $"passive: {p.Effect}"))
			.Append($"hand {knight.HandLimit}");
		return "    " + string.Join(", ", parts);
	}
}
