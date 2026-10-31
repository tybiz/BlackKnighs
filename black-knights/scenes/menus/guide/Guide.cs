using BlackKnights.Game.Autoload;
using Godot;

namespace BlackKnights.Game.Scenes.Menus;

/// <summary>How to play (text and layout in guide.tscn). Back or Esc returns to the main menu.</summary>
public partial class Guide : ColorRect
{
	public override void _Ready()
	{
		GetNode<Button>("%Back").Pressed += () => App.Instance.GoTo(ScenePaths.MainMenu);
		GetNode<RichTextLabel>("%Text").GrabFocus();
	}

	public override void _UnhandledInput(InputEvent input)
	{
		if (!input.IsActionPressed("ui_cancel")) return;
		App.Instance.GoTo(ScenePaths.MainMenu);
		GetViewport().SetInputAsHandled();
	}
}
