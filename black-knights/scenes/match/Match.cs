using BlackKnights.Client.Online;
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
/// The match for any <see cref="IGameSession"/> (local now; online and replay use the same scene).
/// Layout lives in match.tscn; this script fills it from the session's view and events and turns
/// input into commands — no game rules here.
/// </summary>
/// <remarks>
/// Layout: opponent's hand hanging in a small fan on top, both tables tilted in perspective
/// (<see cref="TableSurface"/>), your hand fanned below; portraits above the player panels and running cooldowns dropping in as tiles on the
/// left; discard pile, totals and deck on the right.
/// Input: drag a hand card onto the table (play), the discard pile (discard) or another hand card
/// (merge skill); click the deck to draw, the Pass button to pass. Keys: Q draw, R pass, A/S… skills;
/// W play / E discard / card skills first choose the action, then its cards (click or 1–4). Esc or right
/// click cancels a chosen action; Esc without one opens the menu.
/// </remarks>
public partial class Match : Control
{
	static readonly PackedScene CardScene = GD.Load<PackedScene>(Card.ScenePath);
	static readonly PackedScene TileScene = GD.Load<PackedScene>(CooldownTile.ScenePath);
	static readonly Key[] SkillKeys = [Key.A, Key.S, Key.F, Key.G];
	static readonly Key[] CardKeys = [Key.Key1, Key.Key2, Key.Key3, Key.Key4, Key.Key5, Key.Key6, Key.Key7, Key.Key8, Key.Key9];

	/// <summary>An action waiting for its cards.</summary>
	sealed record PendingAction(string Name, int Cards, Func<IReadOnlyList<CardId>, Command> Build);

	IGameSession _session = null!;
	PendingAction? _pending;
	readonly List<int> _picked = [];
	int? _dragged;
	/// <summary>Cooldown tiles on screen, by action ("draw", "play", "discard" or a skill id).</summary>
	readonly Dictionary<string, CooldownTile> _cooldownTiles = [];
	Tween? _toastTween;
	bool _showsStartCountdown;

	PlayerPanel _me = null!, _opponent = null!;
	HBoxContainer _myTable = null!, _opponentTable = null!;
	FanHand _myHand = null!, _opponentHand = null!;
	TableSurface _tableSurface = null!;
	VBoxContainer _cooldowns = null!;
	Label _banner = null!, _prompt = null!, _toast = null!;
	RoundTotals _totals = null!;
	/// <summary>The last resolved round; its totals stay up until the next round starts.</summary>
	RoundResolved? _resolved;
	Button[] _skillButtons = [];
	RoundTimer _timer = null!;
	Pile _deck = null!, _discard = null!;
	Button _pass = null!;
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
		GetNode<Portrait>("%OpponentPortrait").Display(_session.Players[Opponent].KnightId);
		GetNode<Portrait>("%MyPortrait").Display(_session.Players[Me].KnightId);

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
		else if (key.Keycode == Key.Q) Send(new DrawCommand());
		else if (key.Keycode == Key.W) ToggleAction(new PendingAction("Play", 1, cards => new PlayCommand(cards[0])));
		else if (key.Keycode == Key.E) ToggleAction(new PendingAction("Discard", 1, cards => new DiscardCommand(cards[0])));
		else if (key.Keycode == Key.R) Send(new PassCommand());
		else if (Array.IndexOf(SkillKeys, key.Keycode) is var skill and >= 0) UseSkill(skill);
		else if (Array.IndexOf(CardKeys, key.Keycode) is var card and >= 0)
			PickHandCard(card);
		else return;

		GetViewport().SetInputAsHandled();
	}

	void FindNodes()
	{
		_opponent = GetNode<PlayerPanel>("%OpponentPanel");
		_me = GetNode<PlayerPanel>("%MyPanel");
		_cooldowns = GetNode<VBoxContainer>("%Cooldowns");
		_tableSurface = GetNode<TableSurface>("%TableSurface");
		_opponentHand = GetNode<FanHand>("%OpponentHand");
		_opponentTable = _tableSurface.OpponentTable;
		_myTable = _tableSurface.MyTable;
		_banner = GetNode<Label>("%Banner");
		_prompt = GetNode<Label>("%Prompt");
		_myHand = GetNode<FanHand>("%MyHand");
		_timer = GetNode<RoundTimer>("%RoundTimer");
		_totals = GetNode<RoundTotals>("%RoundTotals");
		_skillButtons = [GetNode<Button>("%Skill1"), GetNode<Button>("%Skill2")];
		_deck = GetNode<Pile>("%Deck");
		_pass = GetNode<Button>("%Pass");
		_discard = GetNode<Pile>("%DiscardPile");
		_toast = GetNode<Label>("%Toast");
		_pause = GetNode<PauseMenu>("%PauseMenu");
		_result = GetNode<MatchResult>("%MatchResult");
	}

	void ConnectInput()
	{
		GetNode<Button>("%Menu").Pressed += () => SetPaused(true);
		_pass.Pressed += () => Send(new PassCommand());
		for (var i = 0; i < _skillButtons.Length; i++)
		{
			var slot = i;
			_skillButtons[i].Pressed += () => UseSkill(slot);
		}
		_tableSurface.OpponentCardClicked += UseOpponentTableSkill;

		_deck.Pressed += () => Send(new DrawCommand());
		_tableSurface.CardDropped += cardId => Send(new PlayCommand(new CardId(cardId)));
		_discard.CardDropped += cardId => Send(new DiscardCommand(new CardId(cardId)));

		_pause.Resume += () => SetPaused(false);
		_pause.Forfeit += () =>
		{
			SetPaused(false);
			Send(new ForfeitCommand());
		};
		_pause.Leave += LeaveToMenu;
		_result.PlayAgain += () =>
		{
			if (_session is OnlineSession) LeaveTo(ScenePaths.Lobby);
			else App.Instance.StartLocalMatch();
		};
		if (_session is OnlineSession) _result.PlayAgainText = "Back to lobby";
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

		SyncOpponentHand(view.Opponent.HandCount);

		// Tables only empty when a round resolves: the cards leave with an animation instead of vanishing.
		if (view.You.Table.Count == 0 && view.Opponent.TableCount == 0) _tableSurface.SweepAway();
		Presentation.Ui.Clear(_opponentTable);
		foreach (var revealed in view.Opponent.RevealedTable)
			AddCard(_opponentTable, revealed).Revealed = true;
		for (var i = view.Opponent.RevealedTable.Count; i < view.Opponent.TableCount; i++)
			AddCard(_opponentTable, null);

		Presentation.Ui.Clear(_myTable);
		foreach (var card in view.You.Table)
			AddCard(_myTable, card);
		if (_resolved is null) _totals.ShowRound(view);
		ShowSkills(view.You.Skills);

		_picked.RemoveAll(id => view.You.Hand.All(c => c.Id.Value != id));
		SyncMyHand(view);
		RefreshPicking();

		_deck.Display(AssetPaths.Deck, view.You.DeckCount, "Deck");
		_discard.Display(AssetPaths.Discard, view.You.DiscardCount, "Discard");
	}

	/// <summary>
	/// Hand cards keep their nodes while they stay in the hand, so the fan can animate them; only
	/// new cards are created and gone ones removed.
	/// </summary>
	void SyncMyHand(MatchView view)
	{
		var hand = view.You.Hand;
		var existing = _myHand.GetChildren().OfType<Card>().ToDictionary(c => c.CardId);
		foreach (var (_, gone) in existing.Where(e => hand.All(c => c.Id.Value != e.Key)))
		{
			_myHand.RemoveChild(gone);
			gone.QueueFree();
		}

		var acceptsMerge = MergeSkill(view) is not null;
		for (var i = 0; i < hand.Count; i++)
		{
			if (!existing.TryGetValue(hand[i].Id.Value, out var node) || node.IsQueuedForDeletion())
			{
				node = CardScene.Instantiate<Card>();
				node.Draggable = true;
				node.Clicked += PickCard;
				node.CardDropped += (dragged, target) =>
				{
					if (_session.View is { } current && MergeSkill(current) is { } merge)
						Send(new UseSkillCommand(merge.Id, [new CardId(dragged), new CardId(target)]));
				};
				_myHand.AddChild(node);
			}
			_myHand.MoveChild(node, i);
			node.Display(hand[i]);
			node.KeyHint = i < CardKeys.Length ? $"{i + 1}" : null;
			node.AcceptsMerge = acceptsMerge;
		}
	}

	/// <summary>The opponent's hand is only a count: backs are added or taken off the end.</summary>
	void SyncOpponentHand(int count)
	{
		var backs = _opponentHand.GetChildren().OfType<Card>().ToList();
		for (var i = backs.Count; i < count; i++)
			AddCard(_opponentHand, null);
		for (var i = backs.Count - 1; i >= count; i--)
		{
			_opponentHand.RemoveChild(backs[i]);
			backs[i].QueueFree();
		}
	}

	/// <summary>The skill that combines two hand cards, if the knight has one: dropping a card on another uses it.</summary>
	static SkillView? MergeSkill(MatchView view) => view.You.Skills.FirstOrDefault(s => s.CardTargets == 2);

	/// <summary>Countdowns, every frame (views only arrive on changes).</summary>
	void UpdateClocks()
	{
		if (_session.View is not { } view)
		{
			// Online, the first view arrives when the server starts the match a few seconds after it was found.
			if (_session is OnlineSession online)
			{
				_prompt.Text = $"{_session.Players[Opponent].Name} - starting in {Math.Max(0, (online.StartsAtUtc - DateTime.UtcNow).TotalSeconds):0}s";
				_showsStartCountdown = true;
			}
			return;
		}
		if (_showsStartCountdown)
		{
			_showsStartCountdown = false;
			RefreshPicking(); // puts the normal prompt back
		}
		var you = view.You;
		var phaseLeft = _session.SecondsUntil(view.PhaseEndTick);
		var bonus = App.Instance.Content.Rules.Decay.BonusFor(view.Round);
		_timer.Display($"Round {view.Round}" + (bonus > 0 ? $"  +{bonus}" : ""), view.Phase, phaseLeft);

		UpdateCooldownTiles(you);
		var canAct = view.Phase == MatchPhase.Round && !you.HasPassed && !_session.IsFinished;
		_pass.Disabled = !canAct;
		for (var i = 0; i < _skillButtons.Length && i < you.Skills.Count; i++)
			_skillButtons[i].Disabled = !canAct || !you.Skills[i].IsReady;

		// A chosen action waits for cards only while the player can still act.
		if (_pending is not null && (view.Phase != MatchPhase.Round || you.HasPassed || _session.IsFinished)) CancelAction();
	}

	/// <summary>A tile drops in when an action goes on cooldown and leaves when it is ready again.</summary>
	void UpdateCooldownTiles(SelfView you)
	{
		var running = new Dictionary<string, (string Name, double? Seconds, string Note)>();
		void Add(string key, string name, int readyTick)
		{
			var left = _session.SecondsUntil(readyTick);
			if (left > 0) running[key] = (name, left, "");
		}
		Add("draw", "Draw", you.DrawReadyTick);
		Add("play", "Play", you.PlayReadyTick);
		Add("discard", "Discard", you.DiscardReadyTick);
		foreach (var skill in you.Skills)
		{
			var name = skill.Name ?? skill.Id;
			if (skill.UsedThisRound || skill.UsedThisMatch) running[skill.Id] = (name, null, "used");
			else Add(skill.Id, name, skill.ReadyTick);
		}

		foreach (var key in _cooldownTiles.Keys.Where(key => !running.ContainsKey(key)).ToArray())
		{
			_cooldownTiles[key].QueueFree();
			_cooldownTiles.Remove(key);
		}
		foreach (var (key, (name, seconds, note)) in running)
		{
			if (!_cooldownTiles.TryGetValue(key, out var tile))
			{
				tile = TileScene.Instantiate<CooldownTile>();
				_cooldowns.AddChild(tile);
				_cooldowns.MoveChild(tile, 0); // new tiles land on top of the stack
				tile.Setup(name);
				tile.CallDeferred(CooldownTile.MethodName.Drop); // after the column placed it
				_cooldownTiles[key] = tile;
			}
			tile.Display(seconds, note);
		}
	}

	// ---- Input → commands ----

	/// <summary>Skill by its key slot: right away, or after picking its cards.</summary>
	void UseSkill(int slot)
	{
		if (_session.View is not { } view || slot >= view.You.Skills.Count) return;
		var skill = view.You.Skills[slot];
		if (skill.CardTargets == 0) Send(new UseSkillCommand(skill.Id));
		else ToggleAction(new PendingAction(skill.Name ?? skill.Id, skill.CardTargets, picked => new UseSkillCommand(skill.Id, picked)));
	}

	/// <summary>One button per skill, named after it; buttons without a skill hide.</summary>
	void ShowSkills(IReadOnlyList<SkillView> skills)
	{
		for (var i = 0; i < _skillButtons.Length; i++)
		{
			_skillButtons[i].Visible = i < skills.Count;
			if (i < skills.Count) _skillButtons[i].Text = skills[i].Name ?? skills[i].Id;
		}
	}

	/// <summary>Clicking a card on the opponent's table uses the knight's skill that looks at it (Spyglass: Peek).</summary>
	void UseOpponentTableSkill()
	{
		var knight = App.Instance.Content.Character(_session.Players[Me].KnightId);
		var skill = knight.Skills.FirstOrDefault(s => s.Effect == "PeekOpponentTable");
		if (skill is not null) Send(new UseSkillCommand(skill.Id));
	}

	void Send(Command command)
	{
		if (!_session.CanSendCommands || _pause.Visible) return;
		_session.Send(command);
	}

	void ToggleAction(PendingAction action)
	{
		var same = _pending?.Name == action.Name;
		CancelAction();
		if (same) return;
		_pending = action;
		RefreshPicking();
	}

	public override void _Notification(int what)
	{
		if (what == NotificationDragBegin && _session is not null && Card.DraggedCardId(GetViewport().GuiGetDragData()) is { } id)
		{
			CancelAction();
			_dragged = id;
			RefreshPicking();
		}
		else if (what == NotificationDragEnd && _dragged is not null)
		{
			_dragged = null;
			RefreshPicking();
		}
	}

	void CancelAction()
	{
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
			Toast("Drag the card, or choose an action first (W play, E discard)");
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
		{
			node.Selected = _picked.Contains(node.CardId);
			node.Modulate = node.CardId == _dragged ? Palette.Stone : Colors.White;
		}

		_prompt.Text = (_pending, _dragged) switch
		{
			({ } action, _) => $"{action.Name}: pick {(action.Cards == 1 ? "a card" : $"{action.Cards - _picked.Count} more cards")} (1-4)  -  Esc cancels",
			(null, not null) when _session.View is { } view && MergeSkill(view) is { } merge =>
				$"Drop on the table to play, on the discard pile to discard, on a card to {merge.Name ?? merge.Id}",
			(null, not null) => "Drop on the table to play, on the discard pile to discard",
			_ => "",
		};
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
					_resolved = null;
					if (_session.View is { } view) _totals.ShowRound(view);
					break;
				case RoundResolved resolved:
					_resolved = resolved;
					_totals.ShowResolved(resolved, Me, _session.View?.Target ?? App.Instance.Content.Rules.Target);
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
		App.Instance.RecordResult(result);
		// A forfeit ends it on the spot; otherwise the last round's banner gets a moment first.
		if (result.Result.Reason == MatchEndReason.Forfeit) _result.Display(result);
		else GetTree().CreateTimer(1.2).Timeout += () => _result.Display(result);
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

	Card AddCard(Container row, CardView? view)
	{
		var card = CardScene.Instantiate<Card>();
		row.AddChild(card);
		if (view is null) card.DisplayBack();
		else card.Display(view);
		return card;
	}

	/// <summary>Online, leaving a running match forfeits it (it would go on without you); then back to the lobby.</summary>
	void LeaveToMenu()
	{
		if (_session is OnlineSession online)
		{
			if (!online.IsFinished) online.Forfeit();
			LeaveTo(ScenePaths.Lobby);
		}
		else LeaveTo(ScenePaths.MainMenu);
	}

	static void LeaveTo(string scene)
	{
		App.Instance.EndSession();
		App.Instance.GoTo(scene);
	}
}
