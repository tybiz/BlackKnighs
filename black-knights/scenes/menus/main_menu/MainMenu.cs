using BlackKnights.Game.Autoload;
using Godot;

namespace BlackKnights.Game.Scenes.Menus;

/// <summary>Layout in main_menu.tscn.</summary>
public partial class MainMenu : ColorRect
{
	public override void _Ready()
	{
		GetNode<Button>("%QuickMatch").Pressed += () => App.Instance.GoTo(ScenePaths.CharacterSelect);
		GetNode<Button>("%Quit").Pressed += () => GetTree().Quit();
		GetNode<Button>("%QuickMatch").GrabFocus();
	}
}
