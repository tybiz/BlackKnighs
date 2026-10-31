using BlackKnights.Game.Autoload;
using Godot;

namespace BlackKnights.Game.Scenes.Menus;

/// <summary>
/// Fades in, loads content and logs in again with the saved token, stays at least <see cref="MinimumSeconds"/>,
/// then fades out into the main menu. Shows the error if content is broken.
/// </summary>
public partial class Boot : ColorRect
{
	const double MinimumSeconds = 1.5, FadeSeconds = 0.4;

	public override async void _Ready()
	{
		var fade = GetNode<ColorRect>("%Fade");
		fade.Visible = true; // hidden in the scene, so the editor shows the layout
		CreateTween().TweenProperty(fade, "color:a", 0f, FadeSeconds);
		var shown = ToSignal(GetTree().CreateTimer(MinimumSeconds), SceneTreeTimer.SignalName.Timeout);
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
		await App.Instance.RestoreLoginAsync();
		await shown; // connected above, so it completes even if the timer fired during the login
		var fadeOut = CreateTween();
		fadeOut.TweenProperty(fade, "color:a", 1f, FadeSeconds);
		fadeOut.TweenCallback(Callable.From(() => App.Instance.GoTo(ScenePaths.MainMenu)));
	}
}
