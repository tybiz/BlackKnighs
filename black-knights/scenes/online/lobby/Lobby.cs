using BlackKnights.Client.Online;
using BlackKnights.Core;
using BlackKnights.Game.Autoload;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Online;

/// <summary>
/// Online play (layout in lobby.tscn): pick a knight, then queue for a ranked or casual match, or create or
/// join a private match by invite code. When the server finds a match, <see cref="App"/> opens the match scene.
/// </summary>
public partial class Lobby : ColorRect
{
	enum Waiting { None, Queue, Private }

	Waiting _waiting;
	double _waited;
	string _queueName = "";
	bool _busy;
	OptionButton _knight = null!;
	Label _status = null!, _error = null!;

	public override void _Ready()
	{
		if (!App.Instance.Api.IsLoggedIn)
		{
			App.Instance.GoTo(ScenePaths.Login);
			return;
		}
		_knight = GetNode<OptionButton>("%Knight");
		_status = GetNode<Label>("%Status");
		_error = GetNode<Label>("%Error");

		var knights = App.Instance.Content.Knights;
		foreach (var knight in knights)
			_knight.AddItem($"{knight.Name}  -  {knight.MaxHp} HP");
		var chosen = knights.ToList().FindIndex(k => k.Id == App.Instance.KnightId);
		_knight.Select(Math.Max(0, chosen));
		_knight.ItemSelected += index => App.Instance.KnightId = knights[(int)index].Id;
		App.Instance.KnightId = knights[_knight.Selected].Id;

		GetNode<Button>("%Ranked").Pressed += () => Queue(MatchMode.Ranked, "ranked");
		GetNode<Button>("%Casual").Pressed += () => Queue(MatchMode.Casual, "casual");
		GetNode<Button>("%Create").Pressed += CreatePrivate;
		GetNode<Button>("%Join").Pressed += JoinPrivate;
		GetNode<LineEdit>("%Code").TextSubmitted += _ => JoinPrivate();
		GetNode<Button>("%Cancel").Pressed += () => _ = CancelWaiting();
		GetNode<Button>("%Back").Pressed += Back;
		GetNode<Button>("%Profile").Pressed += () => Leave(ScenePaths.Profile);
		GetNode<Button>("%Ranked").GrabFocus();
		Connect();
	}

	public override void _ExitTree()
	{
		if (App.Instance.Connection is { } connection) connection.StatusChanged -= ShowStatus;
	}

	public override void _Process(double delta)
	{
		if (_waiting != Waiting.Queue) return;
		_waited += delta;
		GetNode<Label>("%WaitingText").Text = $"Searching {_queueName}  {(int)_waited / 60}:{(int)_waited % 60:00}";
	}

	public override void _UnhandledInput(InputEvent input)
	{
		if (!input.IsActionPressed("ui_cancel")) return;
		if (_waiting != Waiting.None) _ = CancelWaiting();
		else Back();
		GetViewport().SetInputAsHandled();
	}

	async void Connect()
	{
		ShowStatus(ConnectionStatus.Connecting);
		try
		{
			await App.Instance.ConnectAsync();
			if (App.Instance.Connection is { } connection) connection.StatusChanged += ShowStatus;
			ShowStatus(App.Instance.Connection?.Status ?? ConnectionStatus.Disconnected);
		}
		catch (Exception ex)
		{
			ShowStatus(ConnectionStatus.Disconnected);
			_error.Text = UiText.ServerError(ex);
		}
	}

	void ShowStatus(ConnectionStatus status)
	{
		var server = App.Instance.Settings.ServerUrl;
		_status.Text = status switch
		{
			ConnectionStatus.Connected => $"Connected to {server}",
			ConnectionStatus.Connecting => $"Connecting to {server}...",
			ConnectionStatus.Reconnecting => "Connection lost, reconnecting...",
			_ => $"Not connected to {server}",
		};
	}

	string KnightId => App.Instance.Content.Knights[_knight.Selected].Id;

	void Queue(MatchMode mode, string name) => Run(async connection =>
	{
		await connection.JoinQueueAsync(mode, KnightId);
		_queueName = name;
		_waited = 0;
		SetWaiting(Waiting.Queue, "", "A match starts as soon as an opponent is found.");
	});

	void CreatePrivate() => Run(async connection =>
	{
		var code = await connection.CreatePrivateMatchAsync(KnightId);
		DisplayServer.ClipboardSet(code);
		SetWaiting(Waiting.Private, $"Invite code: {code}", "Copied to the clipboard. Your opponent joins with this code.");
	});

	void JoinPrivate()
	{
		var code = GetNode<LineEdit>("%Code").Text.Trim();
		if (code.Length == 0)
		{
			_error.Text = "Enter the invite code";
			return;
		}
		Run(connection => connection.JoinPrivateMatchAsync(code, KnightId));
	}

	/// <summary>Runs a hub call after (re)connecting; errors show under the buttons.</summary>
	async void Run(Func<GameConnection, Task> call)
	{
		if (_busy) return;
		_busy = true;
		_error.Text = "";
		try
		{
			await App.Instance.ConnectAsync();
			ShowStatus(App.Instance.Connection!.Status);
			await call(App.Instance.Connection!);
		}
		catch (Exception ex)
		{
			if (IsInstanceValid(this)) _error.Text = UiText.ServerError(ex);
		}
		finally
		{
			_busy = false;
		}
	}

	void SetWaiting(Waiting waiting, string text, string hint)
	{
		_waiting = waiting;
		GetNode<Control>("%Waiting").Visible = waiting != Waiting.None;
		GetNode<Label>("%WaitingText").Text = text;
		GetNode<Label>("%WaitingHint").Text = hint;
		foreach (var path in new[] { "%Knight", "%Modes", "%Private", "%Create" })
			GetNode<Control>(path).Visible = waiting == Waiting.None;
		if (waiting != Waiting.None) GetNode<Button>("%Cancel").GrabFocus();
		else GetNode<Button>("%Ranked").GrabFocus();
	}

	async Task CancelWaiting()
	{
		var waiting = _waiting;
		SetWaiting(Waiting.None, "", "");
		if (App.Instance.Connection is not { } connection) return;
		try
		{
			if (waiting == Waiting.Queue) await connection.LeaveQueueAsync();
			else if (waiting == Waiting.Private) await connection.CancelPrivateMatchAsync();
		}
		catch (Exception)
		{
			// Nothing to cancel any more (e.g. the match just started).
		}
	}

	void Back() => Leave(ScenePaths.MainMenu);

	async void Leave(string scene)
	{
		if (_waiting != Waiting.None) await CancelWaiting();
		App.Instance.GoTo(scene);
	}
}
