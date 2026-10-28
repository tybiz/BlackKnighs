using BlackKnights.Game.Autoload;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Select;

public partial class OpponentSelect : ColorRect
{
    public override void _Ready()
    {
        var content = App.Instance.Content;
        var column = Ui.CenteredColumn(this);
        column.AddChild(Ui.Label("Choose your opponent", 16, Palette.Parchment, HorizontalAlignment.Center));
        foreach (var bot in content.Bots.OrderBy(b => content.CharacterOf(b).MaxHp))
        {
            var character = content.CharacterOf(bot);
            column.AddChild(Ui.Button($"{bot.Name}  ·  {character.MaxHp} HP", () =>
            {
                App.Instance.BotId = bot.Id;
                App.Instance.StartLocalMatch();
            }, 12));
        }
        column.AddChild(Ui.Button("Back", () => App.Instance.GoTo(ScenePaths.CharacterSelect)));
    }
}
