using BlackKnights.Game.Autoload;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Online;

/// <summary>The logged-in player: rank, record and recent matches (layout in profile.tscn).</summary>
public partial class Profile : ColorRect
{
	static readonly PackedScene RowScene = GD.Load<PackedScene>(HistoryRow.ScenePath);

	Label _error = null!;

	public override void _Ready()
	{
		if (!App.Instance.Api.IsLoggedIn)
		{
			App.Instance.GoTo(ScenePaths.Login);
			return;
		}
		_error = GetNode<Label>("%Error");
		GetNode<Button>("%Logout").Pressed += LogOut;
		GetNode<Button>("%Back").Pressed += Back;
		GetNode<Button>("%Back").GrabFocus();
		Load();
	}

	public override void _UnhandledInput(InputEvent input)
	{
		if (!input.IsActionPressed("ui_cancel")) return;
		Back();
		GetViewport().SetInputAsHandled();
	}

	async void Load()
	{
		var api = App.Instance.Api;
		try
		{
			var profile = await api.GetMyProfileAsync();
			GetNode<Label>("%Title").Text = profile.Username;
			GetNode<Label>("%Rank").Text = $"{profile.Rank}  {profile.Rating}";
			GetNode<Label>("%Record").Text =
				$"W {profile.RankedWins}  L {profile.RankedLosses}  D {profile.RankedDraws}  -  {profile.MatchesPlayed} matches";

			var history = await api.GetMatchHistoryAsync(pageSize: 20);
			var list = GetNode<VBoxContainer>("%History");
			GetNode<Label>("%Empty").Visible = history.Count == 0;
			foreach (var entry in history)
			{
				var row = RowScene.Instantiate<HistoryRow>();
				list.AddChild(row);
				row.Display(entry);
			}
		}
		catch (Exception ex)
		{
			_error.Text = UiText.ServerError(ex);
		}
	}

	async void LogOut()
	{
		try
		{
			await App.Instance.Api.LogoutAsync();
		}
		catch (Exception)
		{
			// The server forgets the token on its own; locally we're logged out either way.
		}
		App.Instance.GoTo(ScenePaths.MainMenu);
	}

	static void Back() => App.Instance.GoTo(ScenePaths.MainMenu);
}
