using BlackKnights.Game.Autoload;
using Godot;

namespace BlackKnights.Game.Scenes.Select;

/// <summary>Layout in opponent_select.tscn; one entry per bot from content.</summary>
public partial class OpponentSelect : ColorRect
{
	static readonly PackedScene EntryScene = GD.Load<PackedScene>(ListEntry.ScenePath);

	public override void _Ready()
	{
		var content = App.Instance.Content;
		var list = GetNode<VBoxContainer>("%List");
		foreach (var bot in content.Bots.OrderBy(b => content.CharacterOf(b).MaxHp))
		{
			var entry = EntryScene.Instantiate<ListEntry>();
			list.AddChild(entry);
			entry.Display($"{bot.Name}  -  {content.CharacterOf(bot).MaxHp} HP", null);
			entry.Button.Pressed += () =>
			{
				App.Instance.BotId = bot.Id;
				App.Instance.StartLocalMatch();
			};
		}
		GetNode<Button>("%Back").Pressed += () => App.Instance.GoTo(ScenePaths.CharacterSelect);
		list.GetChildren().OfType<ListEntry>().FirstOrDefault()?.Button.GrabFocus();
	}
}
