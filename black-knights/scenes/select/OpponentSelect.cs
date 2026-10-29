using BlackKnights.Game.Autoload;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Select;

/// <summary>Layout in opponent_select.tscn; one entry per bot from content.</summary>
public partial class OpponentSelect : ColorRect
{
	public override void _Ready()
	{
		var content = App.Instance.Content;
		var list = GetNode<VBoxContainer>("%List");
		foreach (var bot in content.Bots.OrderBy(b => content.CharacterOf(b).MaxHp))
		{
			list.AddChild(Ui.Button($"{bot.Name}  -  {content.CharacterOf(bot).MaxHp} HP", () =>
			{
				App.Instance.BotId = bot.Id;
				App.Instance.StartLocalMatch();
			}, 16));
		}
		GetNode<Button>("%Back").Pressed += () => App.Instance.GoTo(ScenePaths.CharacterSelect);
		list.GetChildren().OfType<Button>().FirstOrDefault()?.GrabFocus();
	}
}
