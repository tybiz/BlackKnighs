using BlackKnights.Game.Autoload;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Online;

/// <summary>Create an account (layout in register.tscn); the server emails a code to confirm it.</summary>
public partial class Register : ColorRect
{
	LineEdit _username = null!, _email = null!, _password = null!, _repeat = null!;
	Label _error = null!;
	Button _create = null!;

	public override void _Ready()
	{
		_username = GetNode<LineEdit>("%Username");
		_email = GetNode<LineEdit>("%Email");
		_password = GetNode<LineEdit>("%Password");
		_repeat = GetNode<LineEdit>("%Repeat");
		_error = GetNode<Label>("%Error");
		_create = GetNode<Button>("%Create");

		_create.Pressed += Create;
		_repeat.TextSubmitted += _ => Create();
		_username.TextSubmitted += _ => _email.GrabFocus();
		_email.TextSubmitted += _ => _password.GrabFocus();
		_password.TextSubmitted += _ => _repeat.GrabFocus();
		GetNode<Button>("%Back").Pressed += Back;
		_username.GrabFocus();
	}

	public override void _UnhandledInput(InputEvent input)
	{
		if (!input.IsActionPressed("ui_cancel")) return;
		Back();
		GetViewport().SetInputAsHandled();
	}

	async void Create()
	{
		if (_create.Disabled) return;
		if (_password.Text != _repeat.Text)
		{
			_error.Text = "Passwords don't match";
			return;
		}

		_create.Disabled = true;
		_error.Text = "";
		var email = _email.Text.Trim();
		try
		{
			await App.Instance.Api.RegisterAsync(_username.Text.Trim(), email, _password.Text);
			App.Instance.PendingEmail = email;
			App.Instance.GoTo(ScenePaths.ConfirmEmail);
		}
		catch (Exception ex)
		{
			_error.Text = UiText.ServerError(ex);
			_create.Disabled = false;
		}
	}

	static void Back() => App.Instance.GoTo(ScenePaths.Login);
}
