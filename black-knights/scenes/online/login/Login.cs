using BlackKnights.Client.Online;
using BlackKnights.Game.Autoload;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Online;

/// <summary>Log in with email and password (layout in login.tscn).</summary>
public partial class Login : ColorRect
{
	LineEdit _email = null!, _password = null!;
	Label _error = null!;
	Button _logIn = null!;

	public override void _Ready()
	{
		_email = GetNode<LineEdit>("%Email");
		_password = GetNode<LineEdit>("%Password");
		_error = GetNode<Label>("%Error");
		_logIn = GetNode<Button>("%LogIn");
		GetNode<Label>("%Server").Text = App.Instance.Settings.ServerUrl;
		_email.Text = App.Instance.PendingEmail ?? "";

		_logIn.Pressed += LogIn;
		_password.TextSubmitted += _ => LogIn();
		_email.TextSubmitted += _ => _password.GrabFocus();
		GetNode<Button>("%CreateAccount").Pressed += () => App.Instance.GoTo(ScenePaths.Register);
		GetNode<Button>("%Back").Pressed += Back;
		(_email.Text.Length > 0 ? _password : _email).GrabFocus();
	}

	public override void _UnhandledInput(InputEvent input)
	{
		if (!input.IsActionPressed("ui_cancel")) return;
		Back();
		GetViewport().SetInputAsHandled();
	}

	async void LogIn()
	{
		if (_logIn.Disabled) return;
		_logIn.Disabled = true;
		_error.Text = "";
		var email = _email.Text.Trim();
		try
		{
			await App.Instance.Api.LoginAsync(email, _password.Text);
			App.Instance.GoTo(ScenePaths.Profile);
		}
		catch (ApiException ex) when (ex.Code == "email_not_confirmed")
		{
			App.Instance.PendingEmail = email;
			App.Instance.GoTo(ScenePaths.ConfirmEmail);
		}
		catch (Exception ex)
		{
			_error.Text = UiText.ServerError(ex);
			_logIn.Disabled = false;
		}
	}

	static void Back() => App.Instance.GoTo(ScenePaths.MainMenu);
}
