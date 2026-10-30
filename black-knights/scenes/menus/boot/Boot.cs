using BlackKnights.Game.Autoload;
using Godot;

namespace BlackKnights.Game.Scenes.Menus;

/// <summary>Loads content and logs in again with the saved token, then opens the main menu. Shows the error if content is broken.</summary>
public partial class Boot : ColorRect
{
	public override async void _Ready()
	{
		try
		{
			App.Instance.LoadContent();
		}
		catch (Exception ex)
		{
			var error = GetNode<Label>("%Error");
			error.Text = $"Content failed to load:\n{ex.Message}";
			error.Visible = true;
			return;
		}
		await Task.WhenAll(App.Instance.RestoreLoginAsync(), Task.Delay(600));
		App.Instance.GoTo(ScenePaths.MainMenu);
	}
}
