using BlackKnights.Game.Autoload;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Menus;

public partial class MainMenu : ColorRect
{
    public override void _Ready()
    {
        var column = Ui.CenteredColumn(this, separation: 8);
        column.AddChild(Ui.Label("BLACK KNIGHTS", 24, Palette.Parchment, HorizontalAlignment.Center));
        column.AddChild(Ui.Label("demo", 10, Palette.Ash, HorizontalAlignment.Center));
        column.AddChild(Ui.Button("Quick match", () => App.Instance.GoTo(ScenePaths.CharacterSelect), 12));
        column.AddChild(Ui.Button("Quit", () => GetTree().Quit(), 12));
    }
}
