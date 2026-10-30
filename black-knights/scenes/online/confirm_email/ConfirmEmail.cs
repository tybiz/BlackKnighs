using BlackKnights.Game.Autoload;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Online;

/// <summary>Enter the emailed code (layout in confirm_email.tscn); confirming also logs in.</summary>
public partial class ConfirmEmail : ColorRect
{
	LineEdit _email = null!, _code = null!;
	Label _error = null!;
	Button _confirm = null!;

	public override void _Ready()
	{
		_email = GetNode<LineEdit>("%Email");
		_code = GetNode<LineEdit>("%Code");
		_error = GetNode<Label>("%Error");
		_confirm = GetNode<Button>("%Confirm");
		_email.Text = App.Instance.PendingEmail ?? "";

		_confirm.Pressed += Confirm;
		_code.TextSubmitted += _ => Confirm();
		_email.TextSubmitted += _ => _code.GrabFocus();
		GetNode<Button>("%Back").Pressed += Back;
		(_email.Text.Length > 0 ? _code : _email).GrabFocus();
	}

	public override void _UnhandledInput(InputEvent input)
	{
		if (!input.IsActionPressed("ui_cancel")) return;
		Back();
		GetViewport().SetInputAsHandled();
	}

	async void Confirm()
	{
		if (_confirm.Disabled) return;
		_confirm.Disabled = true;
		_error.Text = "";
		try
		{
			await App.Instance.Api.ConfirmEmailAsync(_email.Text.Trim(), _code.Text.Trim());
			App.Instance.PendingEmail = null;
			App.Instance.GoTo(ScenePaths.Profile);
		}
		catch (Exception ex)
		{
			_error.Text = UiText.ServerError(ex);
			_confirm.Disabled = false;
		}
	}

	static void Back() => App.Instance.GoTo(ScenePaths.Login);
}
