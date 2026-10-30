using BlackKnights.Game.Autoload;
using Godot;

namespace BlackKnights.Game.Scenes.Menus;

/// <summary>Options (layout in settings.tscn). Changes apply and save right away.</summary>
public partial class Settings : ColorRect
{
	LineEdit _server = null!;

	public override void _Ready()
	{
		var settings = App.Instance.Settings;

		var fullscreen = GetNode<CheckButton>("%Fullscreen");
		fullscreen.ButtonPressed = settings.Fullscreen;
		fullscreen.Toggled += on =>
		{
			settings.Fullscreen = on;
			ApplyAndSave();
		};

		var volume = GetNode<HSlider>("%Volume");
		var volumeValue = GetNode<Label>("%VolumeValue");
		volume.Value = settings.MasterVolume;
		volumeValue.Text = $"{settings.MasterVolume}";
		volume.ValueChanged += value =>
		{
			settings.MasterVolume = (int)value;
			volumeValue.Text = $"{settings.MasterVolume}";
			ApplyAndSave();
		};

		_server = GetNode<LineEdit>("%Server");
		_server.Text = settings.ServerUrl;
		_server.TextSubmitted += _ => SaveServer();
		_server.FocusExited += () => SaveServer();

		GetNode<Button>("%Back").Pressed += Back;
		fullscreen.GrabFocus();
	}

	public override void _UnhandledInput(InputEvent input)
	{
		if (!input.IsActionPressed("ui_cancel")) return;
		Back();
		GetViewport().SetInputAsHandled();
	}

	static void ApplyAndSave()
	{
		App.Instance.Settings.Apply();
		App.Instance.Settings.Save();
	}

	/// <returns>False when the address isn't a valid http(s) URL.</returns>
	bool SaveServer()
	{
		var url = _server.Text.Trim();
		var error = GetNode<Label>("%Error");
		if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
		{
			error.Text = "Server must be an http(s) address";
			return false;
		}
		error.Text = "";
		App.Instance.SetServerUrl(url.TrimEnd('/'));
		return true;
	}

	void Back()
	{
		if (SaveServer()) App.Instance.GoTo(ScenePaths.MainMenu);
	}
}
