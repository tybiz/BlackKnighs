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
/// Only renders the session's view and events and turns clicks into commands — no game rules here.
/// </summary>
public partial class MatchScene : Control
{
    static readonly PackedScene CardScene = GD.Load<PackedScene>(Card.ScenePath);
    static readonly PackedScene PanelScene = GD.Load<PackedScene>("res://scenes/match/components/player_panel.tscn");
    static readonly PackedScene PileScene = GD.Load<PackedScene>("res://scenes/match/components/pile.tscn");
    static readonly PackedScene TimerScene = GD.Load<PackedScene>("res://scenes/match/components/round_timer.tscn");
    static readonly PackedScene HandScene = GD.Load<PackedScene>("res://scenes/match/components/hand.tscn");
    static readonly PackedScene TableRowScene = GD.Load<PackedScene>("res://scenes/match/components/table_row.tscn");
    static readonly PackedScene PauseScene = GD.Load<PackedScene>("res://scenes/match/pause_menu.tscn");
    static readonly PackedScene ResultScene = GD.Load<PackedScene>("res://scenes/match/match_result.tscn");

    IGameSession _session = null!;
    readonly List<int> _selected = [];
    readonly Dictionary<string, Button> _skillButtons = [];

    PlayerPanel _me = null!, _opponent = null!;
    HBoxContainer _myHand = null!, _myTable = null!, _opponentHand = null!, _opponentTable = null!, _skillBar = null!;
    Label _myTotal = null!, _opponentTotal = null!, _info = null!, _banner = null!, _toast = null!;
    RoundTimer _timer = null!;
    Pile _deck = null!, _discard = null!;
    Button _draw = null!, _play = null!, _discardButton = null!, _pass = null!;
    PauseMenu _pause = null!;
    MatchResult _result = null!;
    Tween? _toastTween;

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
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        BuildLayout();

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

    public override void _UnhandledInput(InputEvent input)
    {
        if (_session is null || input is not InputEventKey { Pressed: true, Echo: false } key) return;
        switch (key.Keycode)
        {
            case Key.Escape: SetPaused(!_pause.Visible); break;
            case Key.D: Send(new DrawCommand()); break;
            case Key.Space: Send(new PassCommand()); break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
    }

    // ---- Rendering ----

    void Render(MatchView view)
    {
        var content = App.Instance.Content;
        string KnightName(int index) => content.Character(_session.Players[index].KnightId).Name;

        _opponent.Display(_session.Players[Opponent].Name, KnightName(Opponent), view.Opponent.Hp, view.Opponent.MaxHp,
            view.Opponent.ShowsPassed ? "PASSED" : "");
        _me.Display(_session.Players[Me].Name, KnightName(Me), view.You.Hp, view.You.MaxHp, view.You.HasPassed ? "PASSED" : "");

        Ui.Clear(_opponentHand);
        for (var i = 0; i < view.Opponent.HandCount; i++)
            AddCard(_opponentHand, null, compact: true);

        Ui.Clear(_opponentTable);
        foreach (var revealed in view.Opponent.RevealedTable)
            AddCard(_opponentTable, revealed).Revealed = true;
        for (var i = view.Opponent.RevealedTable.Count; i < view.Opponent.TableCount; i++)
            AddCard(_opponentTable, null);
        _opponentTotal.Text = view.Opponent.TableCount > 0 ? "?" : "";

        Ui.Clear(_myTable);
        foreach (var card in view.You.Table)
            AddCard(_myTable, card);
        var bust = view.You.TableSum > view.Target;
        _myTotal.Text = view.You.Table.Count > 0 ? $"{view.You.TableSum}{(bust ? " BUST" : "")}" : "";
        _myTotal.AddThemeColorOverride("font_color", bust ? Palette.Blood : Palette.Parchment);

        _selected.RemoveAll(id => view.You.Hand.All(c => c.Id.Value != id));
        Ui.Clear(_myHand);
        foreach (var card in view.You.Hand)
        {
            var node = AddCard(_myHand, card);
            node.Selected = _selected.Contains(card.Id.Value);
            node.Clicked += OnHandCardClicked;
        }

        _deck.Display(AssetPaths.Deck, view.You.DeckCount, "Deck");
        _discard.Display(AssetPaths.Discard, view.You.DiscardCount, "Discard");
        RenderSkills(view);
    }

    void RenderSkills(MatchView view)
    {
        foreach (var skill in view.You.Skills)
        {
            if (_skillButtons.ContainsKey(skill.Id)) continue;
            var id = skill.Id;
            var button = Ui.Button(skill.Name ?? skill.Id, () => UseSkill(id));
            _skillButtons[id] = button;
            _skillBar.AddChild(button);
        }
    }

    /// <summary>Countdowns and button states, every frame (views only arrive on changes).</summary>
    void UpdateClocks()
    {
        if (_session.View is not { } view) return;
        var you = view.You;
        var phaseLeft = _session.SecondsUntil(view.PhaseEndTick);
        _timer.Display(view.Phase switch
        {
            MatchPhase.Round => $"Round {view.Round}   {Math.Ceiling(phaseLeft):0}s",
            MatchPhase.Intermission => $"Next round in {phaseLeft:0.0}s",
            _ => "Match over",
        }, view.Phase == MatchPhase.Round && phaseLeft < 5);

        var bonus = App.Instance.Content.Rules.Decay.BonusFor(view.Round);
        _info.Text = $"Target {view.Target}" + (bonus > 0 ? $"  ·  cards +{bonus}" : "");

        var canAct = view.Phase == MatchPhase.Round && !you.HasPassed && !_session.IsFinished;
        var lockLeft = _session.SecondsUntil(you.GlobalReadyTick);
        SetAction(_draw, "Draw", canAct && you.Hand.Count < you.HandLimit && you.DeckCount > 0, Math.Max(lockLeft, _session.SecondsUntil(you.DrawReadyTick)));
        SetAction(_play, "Play", canAct && _selected.Count > 0, Math.Max(lockLeft, _session.SecondsUntil(you.PlayReadyTick)));
        SetAction(_discardButton, "Discard", canAct && _selected.Count > 0, Math.Max(lockLeft, _session.SecondsUntil(you.DiscardReadyTick)));
        SetAction(_pass, "Pass", canAct, 0);

        foreach (var skill in you.Skills)
        {
            if (!_skillButtons.TryGetValue(skill.Id, out var button)) continue;
            var name = skill.Name ?? skill.Id;
            if (skill.UsedThisRound || skill.UsedThisMatch)
                SetAction(button, name + " (used)", false, 0);
            else
                SetAction(button, name, canAct, Math.Max(lockLeft, _session.SecondsUntil(skill.ReadyTick)));
        }
    }

    static void SetAction(Button button, string name, bool available, double wait)
    {
        button.Disabled = !available || wait > 0;
        button.Text = available && wait > 0 ? $"{name} {wait:0.0}" : name;
    }

    // ---- Input → commands ----

    void Send(Command command)
    {
        if (!_session.CanSendCommands || _pause.Visible) return;
        _session.Send(command);
    }

    void OnHandCardClicked(int cardId, bool doubleClick)
    {
        if (doubleClick)
        {
            _selected.Clear();
            Send(new PlayCommand(new CardId(cardId)));
            return;
        }
        if (!_selected.Remove(cardId)) _selected.Add(cardId);
        foreach (var node in _myHand.GetChildren().OfType<Card>())
            node.Selected = _selected.Contains(node.CardId);
    }

    void PlaySelected()
    {
        if (_selected.Count == 0) return;
        Send(new PlayCommand(new CardId(_selected[0])));
        _selected.RemoveAt(0);
    }

    void DiscardSelected()
    {
        if (_selected.Count == 0) return;
        Send(new DiscardCommand(new CardId(_selected[0])));
        _selected.RemoveAt(0);
    }

    /// <summary>Selected cards go along; skills that don't need cards ignore them.</summary>
    void UseSkill(string skillId)
    {
        Send(new UseSkillCommand(skillId, _selected.Select(id => new CardId(id)).ToArray()));
        _selected.Clear();
    }

    // ---- Events ----

    void OnEvents(IReadOnlyList<MatchEvent> events)
    {
        foreach (var matchEvent in events)
        {
            switch (matchEvent)
            {
                case RoundStarted started:
                    Banner($"Round {started.Round}", Palette.Parchment);
                    break;
                case RoundResolved resolved:
                    var (mine, theirs) = (resolved.Sums[Me], resolved.Sums[Opponent]);
                    Banner($"You {mine}  vs  {theirs}   ·   you take {resolved.Damage[Me]}, they take {resolved.Damage[Opponent]}",
                        resolved.Damage[Me] > resolved.Damage[Opponent] ? Palette.Blood : Palette.Gold);
                    break;
                case PlayerPassed passed when passed.Player == Opponent:
                    Toast("Opponent passed");
                    break;
            }
        }
    }

    void OnEnded(SessionResult result) =>
        GetTree().CreateTimer(1.2).Timeout += () => _result.Display(result);

    void SetPaused(bool paused)
    {
        if (_session.IsFinished) return;
        _pause.Visible = paused;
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

    // ---- Layout (code for the demo; can move into match.tscn later) ----

    void BuildLayout()
    {
        var background = new TextureRect
        {
            Texture = Textures.Load(AssetPaths.Table), StretchMode = TextureRect.StretchModeEnum.Scale,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore,
        };
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(background);

        var margin = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            margin.AddThemeConstantOverride($"margin_{side}", 6);
        AddChild(margin);

        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 4);
        margin.AddChild(rows);

        // Opponent: panel and hand of backs.
        var opponentRow = Row(rows);
        _opponent = PanelScene.Instantiate<PlayerPanel>();
        opponentRow.AddChild(_opponent);
        _opponentHand = HandScene.Instantiate<HBoxContainer>();
        _opponentHand.AddThemeConstantOverride("separation", 2);
        opponentRow.AddChild(_opponentHand);

        // Opponent's table.
        var opponentTableRow = Row(rows, center: true, minHeight: 64);
        _opponentTable = TableRowScene.Instantiate<HBoxContainer>();
        opponentTableRow.AddChild(_opponentTable);
        _opponentTotal = Ui.Label("", 14, Palette.Parchment);
        opponentTableRow.AddChild(_opponentTotal);

        // Middle: timer, target/decay, round banner.
        var middle = Row(rows, center: true);
        _timer = TimerScene.Instantiate<RoundTimer>();
        middle.AddChild(_timer);
        _info = Ui.Label("", 10, Palette.Ash);
        middle.AddChild(_info);
        _banner = Ui.Label("", 11, Palette.Parchment, HorizontalAlignment.Center);
        rows.AddChild(_banner);

        // Your table.
        var myTableRow = Row(rows, center: true, minHeight: 64);
        _myTable = TableRowScene.Instantiate<HBoxContainer>();
        myTableRow.AddChild(_myTable);
        _myTotal = Ui.Label("", 14, Palette.Parchment);
        myTableRow.AddChild(_myTotal);

        // Your hand and piles.
        var handRow = Row(rows, minHeight: 82);
        _myHand = HandScene.Instantiate<HBoxContainer>();
        _myHand.AddThemeConstantOverride("separation", 4);
        _myHand.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _myHand.Alignment = BoxContainer.AlignmentMode.Center;
        handRow.AddChild(_myHand);
        _deck = PileScene.Instantiate<Pile>();
        handRow.AddChild(_deck);
        _discard = PileScene.Instantiate<Pile>();
        handRow.AddChild(_discard);

        // Your panel and actions.
        var actions = Row(rows);
        actions.AddThemeConstantOverride("separation", 4);
        _me = PanelScene.Instantiate<PlayerPanel>();
        actions.AddChild(_me);
        _draw = Ui.Button("Draw", () => Send(new DrawCommand()));
        _play = Ui.Button("Play", PlaySelected);
        _discardButton = Ui.Button("Discard", DiscardSelected);
        _pass = Ui.Button("Pass", () => Send(new PassCommand()));
        foreach (var button in new[] { _draw, _play, _discardButton, _pass })
            actions.AddChild(button);
        _skillBar = new HBoxContainer();
        _skillBar.AddThemeConstantOverride("separation", 4);
        actions.AddChild(_skillBar);
        actions.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        actions.AddChild(Ui.Button("Menu", () => SetPaused(true)));

        _toast = Ui.Label("", 11, Palette.Ember, HorizontalAlignment.Center);
        _toast.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        _toast.Position = new Vector2(220, 170);
        _toast.Size = new Vector2(200, 16);
        AddChild(_toast);

        _pause = PauseScene.Instantiate<PauseMenu>();
        AddChild(_pause);
        _pause.Resume += () => SetPaused(false);
        _pause.Forfeit += () =>
        {
            SetPaused(false);
            Send(new ForfeitCommand());
        };
        _pause.Leave += LeaveToMenu;

        _result = ResultScene.Instantiate<MatchResult>();
        AddChild(_result);
        _result.PlayAgain += () => App.Instance.StartLocalMatch();
        _result.Leave += LeaveToMenu;
    }

    static HBoxContainer Row(Container parent, bool center = false, int minHeight = 0)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, minHeight) };
        if (center) row.Alignment = BoxContainer.AlignmentMode.Center;
        row.AddThemeConstantOverride("separation", 8);
        parent.AddChild(row);
        return row;
    }

    Card AddCard(HBoxContainer row, CardView? view, bool compact = false)
    {
        var card = CardScene.Instantiate<Card>();
        row.AddChild(card);
        if (view is null) card.DisplayBack();
        else card.Display(view);
        if (compact) card.Compact = true;
        return card;
    }

    void LeaveToMenu()
    {
        App.Instance.EndSession();
        App.Instance.GoTo(ScenePaths.MainMenu);
    }
}
