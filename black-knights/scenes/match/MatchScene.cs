using BlackKnights.Client.Sessions;
using BlackKnights.Core;
using BlackKnights.Core.Cards;
using BlackKnights.Game.Autoload;
using BlackKnights.Game.Presentation;
using BlackKnights.Game.Scenes.Match.Components;
using Godot;
using Card = BlackKnights.Game.Scenes.Match.Components.Card;

namespace BlackKnights.Game.Scenes.Match;

/// <summary>
/// The table for any <see cref="IGameSession"/> (local now; online and replay use the same scene).
/// Layout lives in match.tscn; this script fills it from the session's view and events and turns
/// input into commands — no game rules here.
/// </summary>
/// <remarks>
/// Input: choose an action first (button or key), then its cards (click or 1–4). Actions without cards
/// run right away. Esc or right click cancels a chosen action; Esc without one opens the menu.
/// </remarks>
public partial class MatchScene : Control
{
	static readonly PackedScene CardScene = GD.Load<PackedScene>(Card.ScenePath);
	static readonly Key[] SkillKeys = [Key.A, Key.S, Key.F, Key.G];
	static readonly Key[] CardKeys = [Key.Key1, Key.Key2, Key.Key3, Key.Key4, Key.Key5, Key.Key6, Key.Key7, Key.Key8, Key.Key9];

	/// <summary>An action waiting for its cards.</summary>
	sealed record PendingAction(string Name, int Cards, Func<IReadOnlyList<CardId>, Command> Build, Button Button);

	IGameSession _session = null!;
	PendingAction? _pending;
	readonly List<int> _picked = [];
	readonly List<(SkillView Skill, Button Button)> _skillButtons = [];
	Tween? _toastTween;

	PlayerPanel _me = null!, _opponent = null!;
	HBoxContainer _myHand = null!, _myTable = null!, _opponentHand = null!, _opponentTable = null!;
	VBoxContainer _skills = null!;
	Label _myTotal = null!, _opponentTotal = null!, _info = null!, _banner = null!, _prompt = null!, _toast = null!;
	RoundTimer _timer = null!;
	Pile _deck = null!, _discard = null!;
	Button _draw = null!, _play = null!, _discardButton = null!, _pass = null!;
	PauseMenu _pause = null!;
	MatchResult _result = null!;

	int Me => _session.YourIndex;
	int Opponent => 1 - _session.YourIndex;

	public override void _Ready()
	{
		if (App.Instance.Session is not { } session)
		{
			App.Instance.GoTo(ScenePaths.MainMenu);
			return;
		}
		_session = session;
		FindNodes();
		ConnectInput();

		_session.ViewChanged += Render;
		_session.EventsReceived += OnEvents;
		_session.CommandRejected += (_, reason) => Toast(UiText.Rejection(reason));
		_session.Ended += OnEnded;
	}

	public override void _Process(double delta)
	{
		if (_session is null) return;
		_session.Update(TimeSpan.FromSeconds(delta));
		UpdateClocks();
	}

	public override void _Input(InputEvent input)
	{
		// Before the GUI: the table's controls would swallow the click otherwise.
		if (_pending is not null && input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
		{
			CancelAction();
			GetViewport().SetInputAsHandled();
		}
	}

	public override void _UnhandledInput(InputEvent input)
	{
		if (_session is null || _result.Visible) return;
		if (input is not InputEventKey { Pressed: true, Echo: false } key) return;

		if (key.Keycode == Key.Escape)
		{
			if (_pending is not null) CancelAction();
			else SetPaused(!_pause.Visible);
		}
		else if (_pause.Visible)
		{
			return;
		}
		else if (key.Keycode == Key.Q) Activate(_draw);
		else if (key.Keycode == Key.W) Activate(_play);
		else if (key.Keycode == Key.E) Activate(_discardButton);
		else if (key.Keycode == Key.R) Activate(_pass);
		else if (Array.IndexOf(SkillKeys, key.Keycode) is var skill and >= 0 && skill < _skillButtons.Count)
			Activate(_skillButtons[skill].Button);
		else if (Array.IndexOf(CardKeys, key.Keycode) is var card and >= 0)
			PickHandCard(card);
		else return;

		GetViewport().SetInputAsHandled();
	}

	void FindNodes()
	{
		_opponent = GetNode<PlayerPanel>("%OpponentPanel");
		_me = GetNode<PlayerPanel>("%MyPanel");
		_draw = GetNode<Button>("%Draw");
		_play = GetNode<Button>("%Play");
		_discardButton = GetNode<Button>("%Discard");
		_pass = GetNode<Button>("%Pass");
		_skills = GetNode<VBoxContainer>("%Skills");
		_opponentHand = GetNode<HBoxContainer>("%OpponentHand");
		_opponentTable = GetNode<HBoxContainer>("%OpponentTable");
		_banner = GetNode<Label>("%Banner");
		_myTable = GetNode<HBoxContainer>("%MyTable");
		_prompt = GetNode<Label>("%Prompt");
		_myHand = GetNode<HBoxContainer>("%MyHand");
		_timer = GetNode<RoundTimer>("%RoundTimer");
		_info = GetNode<Label>("%Info");
		_opponentTotal = GetNode<Label>("%OpponentTotal");
		_myTotal = GetNode<Label>("%MyTotal");
		_deck = GetNode<Pile>("%Deck");
		_discard = GetNode<Pile>("%DiscardPile");
		_toast = GetNode<Label>("%Toast");
		_pause = GetNode<PauseMenu>("%PauseMenu");
		_result = GetNode<MatchResult>("%MatchResult");
	}

	void ConnectInput()
	{
		_draw.Pressed += () => Send(new DrawCommand());
		_pass.Pressed += () => Send(new PassCommand());
		// Toggle buttons: pressing starts card picking, pressing again cancels it.
		_play.Pressed += () => ToggleAction(new PendingAction("Play", 1, cards => new PlayCommand(cards[0]), _play));
		_discardButton.Pressed += () => ToggleAction(new PendingAction("Discard", 1, cards => new DiscardCommand(cards[0]), _discardButton));
		GetNode<Button>("%Menu").Pressed += () => SetPaused(true);

		_pause.Resume += () => SetPaused(false);
		_pause.Forfeit += () =>
		{
			SetPaused(false);
			Send(new ForfeitCommand());
		};
		_pause.Leave += LeaveToMenu;
		_result.PlayAgain += () => App.Instance.StartLocalMatch();
		_result.Leave += LeaveToMenu;
	}

	// ---- Rendering ----

	void Render(MatchView view)
	{
		var content = App.Instance.Content;
		string KnightName(int index) => content.Character(_session.Players[index].KnightId).Name;

		_opponent.Display(_session.Players[Opponent].Name, KnightName(Opponent), view.Opponent.Hp, view.Opponent.MaxHp, view.Opponent.Armor,
			view.Opponent.ShowsPassed ? "Passed" : "");
		_me.Display(_session.Players[Me].Name, KnightName(Me), view.You.Hp, view.You.MaxHp, view.You.Armor, view.You.HasPassed ? "Passed" : "");

		Ui.Clear(_opponentHand);
		for (var i = 0; i < view.Opponent.HandCount; i++)
			AddCard(_opponentHand, null);

		Ui.Clear(_opponentTable);
		foreach (var revealed in view.Opponent.RevealedTable)
			AddCard(_opponentTable, revealed).Revealed = true;
		for (var i = view.Opponent.RevealedTable.Count; i < view.Opponent.TableCount; i++)
			AddCard(_opponentTable, null);
		_opponentTotal.Text = view.Opponent.TableCount > 0 ? "Opponent ?" : "";

		Ui.Clear(_myTable);
		foreach (var card in view.You.Table)
			AddCard(_myTable, card);
		var bust = view.You.TableSum > view.Target;
		_myTotal.Text = bust ? $"{view.You.TableSum}!" : $"{view.You.TableSum}";
		_myTotal.AddThemeColorOverride("font_color", bust ? Palette.Blood : Palette.White);

		_picked.RemoveAll(id => view.You.Hand.All(c => c.Id.Value != id));
		Ui.Clear(_myHand);
		for (var i = 0; i < view.You.Hand.Count; i++)
		{
			var node = AddCard(_myHand, view.You.Hand[i]);
			node.KeyHint = i < CardKeys.Length ? $"{i + 1}" : null;
			node.Clicked += (cardId, _) => PickCard(cardId);
		}
		RefreshPicking();

		_deck.Display(AssetPaths.Deck, view.You.DeckCount, "Deck");
		_discard.Display(AssetPaths.Discard, view.You.DiscardCount, "Discard");
		AddSkillButtons(view);
	}

	/// <summary>Skills differ per knight, so their buttons are the one thing created at runtime.</summary>
	void AddSkillButtons(MatchView view)
	{
		foreach (var skill in view.You.Skills)
		{
			if (_skillButtons.Any(s => s.Skill.Id == skill.Id)) continue;
			var key = _skillButtons.Count < SkillKeys.Length ? SkillKeys[_skillButtons.Count].ToString() : "";
			var button = new Button
			{
				Text = skill.Name ?? skill.Id,
				FocusMode = FocusModeEnum.None,
				Alignment = HorizontalAlignment.Left,
				ToggleMode = skill.CardTargets > 0,
			};
			var keyLabel = new Label { Text = key, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
			keyLabel.AddThemeColorOverride("font_color", Palette.Stone);
			keyLabel.SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
			keyLabel.OffsetLeft = -22;
			keyLabel.OffsetRight = -4;
			button.AddChild(keyLabel);

			var id = skill.Id;
			var name = skill.Name ?? skill.Id;
			var cards = skill.CardTargets;
			button.Pressed += () =>
			{
				if (cards == 0) Send(new UseSkillCommand(id));
				else ToggleAction(new PendingAction(name, cards, picked => new UseSkillCommand(id, picked), button));
			};
			_skillButtons.Add((skill, button));
			_skills.AddChild(button);
		}
	}

	/// <summary>Countdowns and button states, every frame (views only arrive on changes).</summary>
	void UpdateClocks()
	{
		if (_session.View is not { } view) return;
		var you = view.You;
		var phaseLeft = _session.SecondsUntil(view.PhaseEndTick);
		_timer.Display($"Round {view.Round}", view.Phase switch
		{
			MatchPhase.Round => $"{Math.Ceiling(phaseLeft):0}s",
			MatchPhase.Intermission => $"next {phaseLeft:0.0}s",
			_ => "",
		}, view.Phase == MatchPhase.Round && phaseLeft < 5);

		var bonus = App.Instance.Content.Rules.Decay.BonusFor(view.Round);
		_info.Text = $"Target {view.Target}" + (bonus > 0 ? $"\ncards +{bonus}" : "");

		var canAct = view.Phase == MatchPhase.Round && !you.HasPassed && !_session.IsFinished;
		var lockLeft = _session.SecondsUntil(you.GlobalReadyTick);
		SetAction(_draw, "Draw", canAct && you.Hand.Count < you.HandLimit && you.DeckCount > 0, Math.Max(lockLeft, _session.SecondsUntil(you.DrawReadyTick)));
		SetAction(_play, "Play", canAct && you.Hand.Count > 0, Math.Max(lockLeft, _session.SecondsUntil(you.PlayReadyTick)));
		SetAction(_discardButton, "Discard", canAct && you.Hand.Count > 0, Math.Max(lockLeft, _session.SecondsUntil(you.DiscardReadyTick)));
		SetAction(_pass, "Pass", canAct, 0);

		foreach (var (skill, button) in _skillButtons)
		{
			var current = you.Skills.FirstOrDefault(s => s.Id == skill.Id) ?? skill;
			var name = current.Name ?? current.Id;
			if (current.UsedThisRound || current.UsedThisMatch)
				SetAction(button, name + " (used)", false, 0);
			else
				SetAction(button, name, canAct && you.Hand.Count >= current.CardTargets, Math.Max(lockLeft, _session.SecondsUntil(current.ReadyTick)));
		}

		// A chosen action that became impossible (cooldown started elsewhere, round ended) is dropped.
		if (_pending is not null && _pending.Button.Disabled) CancelAction();
	}

	static void SetAction(Button button, string name, bool available, double wait)
	{
		button.Disabled = !available || wait > 0;
		button.Text = available && wait > 0 ? $"{name} {wait:0.0}" : name;
	}

	// ---- Input → commands ----

	/// <summary>Same effect as clicking the button: keys go through the button's own state.</summary>
	void Activate(Button button)
	{
		if (!button.Disabled) button.EmitSignal(BaseButton.SignalName.Pressed);
	}

	void Send(Command command)
	{
		if (!_session.CanSendCommands || _pause.Visible) return;
		_session.Send(command);
	}

	void ToggleAction(PendingAction action)
	{
		var same = _pending?.Button == action.Button;
		CancelAction();
		if (same) return;
		_pending = action;
		action.Button.SetPressedNoSignal(true);
		RefreshPicking();
	}

	void CancelAction()
	{
		_pending?.Button.SetPressedNoSignal(false);
		_pending = null;
		_picked.Clear();
		RefreshPicking();
	}

	void PickHandCard(int index)
	{
		var hand = _myHand.GetChildren().OfType<Card>().ToArray();
		if (index < hand.Length) PickCard(hand[index].CardId);
	}

	void PickCard(int cardId)
	{
		if (_pending is not { } action)
		{
			Toast("Choose an action first (W play, E discard)");
			return;
		}
		if (!_picked.Remove(cardId)) _picked.Add(cardId);
		if (_picked.Count < action.Cards)
		{
			RefreshPicking();
			return;
		}

		var command = action.Build(_picked.Select(id => new CardId(id)).ToArray());
		CancelAction();
		Send(command);
	}

	/// <summary>Shows what is being picked: the prompt and the selection on hand cards.</summary>
	void RefreshPicking()
	{
		foreach (var node in _myHand.GetChildren().OfType<Card>())
			node.Selected = _picked.Contains(node.CardId);

		_prompt.Text = _pending is { } action
			? $"{action.Name}: pick {(action.Cards == 1 ? "a card" : $"{action.Cards - _picked.Count} more cards")} (1-4)  -  Esc cancels"
			: "";
	}

	// ---- Events ----

	void OnEvents(IReadOnlyList<MatchEvent> events)
	{
		foreach (var matchEvent in events)
		{
			switch (matchEvent)
			{
				case RoundStarted started:
					Banner($"Round {started.Round}", Palette.White);
					break;
				case RoundResolved resolved:
					var (mine, theirs) = (resolved.Sums[Me], resolved.Sums[Opponent]);
					Banner($"You {mine} vs {theirs}  -  you take {resolved.Damage[Me]}, they take {resolved.Damage[Opponent]}",
						resolved.Damage[Me] > resolved.Damage[Opponent] ? Palette.Blood : Palette.Gold);
					break;
				case PlayerPassed passed when passed.Player == Opponent:
					Toast("Opponent passed");
					break;
			}
		}
	}

	void OnEnded(SessionResult result)
	{
		CancelAction();
		GetTree().CreateTimer(1.2).Timeout += () => _result.Display(result);
	}

	void SetPaused(bool paused)
	{
		if (_session.IsFinished) return;
		_pause.Visible = paused;
		if (paused) _pause.FocusFirst();
		if (_session is LocalSession local) local.IsPaused = paused;
	}

	void Banner(string text, Color color)
	{
		_banner.Text = text;
		_banner.AddThemeColorOverride("font_color", color);
	}

	void Toast(string text)
	{
		_toast.Text = text;
		_toast.Modulate = Colors.White;
		_toastTween?.Kill();
		_toastTween = CreateTween();
		_toastTween.TweenInterval(1.0);
		_toastTween.TweenProperty(_toast, "modulate:a", 0f, 0.6);
	}

	Card AddCard(HBoxContainer row, CardView? view)
	{
		var card = CardScene.Instantiate<Card>();
		row.AddChild(card);
		if (view is null) card.DisplayBack();
		else card.Display(view);
		return card;
	}

	void LeaveToMenu()
	{
		App.Instance.EndSession();
		App.Instance.GoTo(ScenePaths.MainMenu);
	}
}
