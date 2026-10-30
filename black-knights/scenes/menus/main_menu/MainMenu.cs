using BlackKnights.Game.Autoload;
using Godot;

namespace BlackKnights.Game.Scenes.Menus;

/// <summary>Layout in main_menu.tscn. Online opens the profile when logged in, else the login.</summary>
public partial class MainMenu : ColorRect
{
	public override void _Ready()
	{
		var api = App.Instance.Api;
		GetNode<Button>("%QuickMatch").Pressed += () => App.Instance.GoTo(ScenePaths.CharacterSelect);
		GetNode<Button>("%Online").Pressed += () => App.Instance.GoTo(api.IsLoggedIn ? ScenePaths.Profile : ScenePaths.Login);
		GetNode<Button>("%Options").Pressed += () => App.Instance.GoTo(ScenePaths.Settings);
		GetNode<Button>("%Quit").Pressed += () => GetTree().Quit();
		GetNode<Button>("%QuickMatch").GrabFocus();
		ShowAccount();
	}

	async void ShowAccount()
	{
		var account = GetNode<Label>("%Account");
		if (!App.Instance.Api.IsLoggedIn) return;
		account.Text = "Online";
		try
		{
			var profile = await App.Instance.Api.GetMyProfileAsync();
			if (IsInstanceValid(account)) account.Text = $"Logged in as {profile.Username}";
		}
		catch (Exception)
		{
			// Keep "Online"; the profile screen shows the error.
		}
	}
}
