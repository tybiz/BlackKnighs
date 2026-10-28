using BlackKnights.Core;
using BlackKnights.Core.Cards;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>One card: a face from a <see cref="CardView"/> or a back. Emits <see cref="ClickedEventHandler"/> for face cards.</summary>
public partial class Card : TextureRect
{
    public const string ScenePath = "res://scenes/match/components/card.tscn";

    [Signal] public delegate void ClickedEventHandler(int cardId, bool doubleClick);

    Label _rank = null!;
    Label _values = null!;
    TextureRect _suit = null!;
    TextureRect _selection = null!;
    TextureRect _revealedMark = null!;
    bool _built;

    /// <summary>Id of the shown card; -1 for a back.</summary>
    public int CardId { get; private set; } = -1;

    public bool Selected
    {
        get => _selection.Visible;
        set { Build(); _selection.Visible = value; }
    }

    /// <summary>Marks an opponent card revealed by Peek.</summary>
    public bool Revealed
    {
        set { Build(); _revealedMark.Visible = value; }
    }

    /// <summary>Half-size card back for the opponent's hand.</summary>
    public bool Compact
    {
        set
        {
            Build();
            CustomMinimumSize = value ? new Vector2(24, 32) : new Vector2(48, 64);
            StretchMode = value ? StretchModeEnum.Scale : StretchModeEnum.Keep;
        }
    }

    public override void _Ready() => Build();

    public void Display(CardView view)
    {
        Build();
        CardId = view.Id.Value;
        var red = view.Suit is Suit.Hearts or Suit.Diamonds;
        Texture = Textures.Load(view.Rank is null ? AssetPaths.CardFrontMerged : AssetPaths.CardFront);
        _rank.Text = view.Rank is { } rank ? UiText.Rank(rank) : "";
        _rank.AddThemeColorOverride("font_color", red ? Palette.Blood : Palette.Parchment);
        _suit.Texture = Textures.Load(AssetPaths.Suit(view.Suit));
        _values.Text = UiText.Values(view.Values);
        _values.AddThemeColorOverride("font_color", view.Rank is null ? Palette.Diamond : Palette.Ash);
        SetFaceVisible(true);
    }

    public void DisplayBack()
    {
        Build();
        CardId = -1;
        Texture = Textures.Load(AssetPaths.CardBack);
        SetFaceVisible(false);
    }

    void SetFaceVisible(bool visible)
    {
        _rank.Visible = _suit.Visible = _values.Visible = visible;
        MouseDefaultCursorShape = visible ? CursorShape.PointingHand : CursorShape.Arrow;
    }

    void Build()
    {
        if (_built) return;
        _built = true;
        StretchMode = StretchModeEnum.Keep;
        ExpandMode = ExpandModeEnum.IgnoreSize;
        CustomMinimumSize = new Vector2(48, 64);
        MouseFilter = MouseFilterEnum.Stop;

        _selection = new TextureRect
        {
            Texture = Textures.Load(AssetPaths.CardSelected), Position = new Vector2(-2, -2),
            Visible = false, MouseFilter = MouseFilterEnum.Ignore,
        };
        _rank = Ui.Label("", 12, Palette.Ink);
        _rank.Position = new Vector2(4, 0);
        _suit = new TextureRect { Position = new Vector2(35, 4), MouseFilter = MouseFilterEnum.Ignore };
        _values = Ui.Label("", 9, Palette.Stone, HorizontalAlignment.Center);
        _values.Position = new Vector2(0, 46);
        _values.Size = new Vector2(48, 14);
        _revealedMark = new TextureRect
        {
            Texture = Textures.Load(AssetPaths.CardRevealed), Position = new Vector2(36, 51),
            Visible = false, MouseFilter = MouseFilterEnum.Ignore,
        };
        foreach (var child in new Control[] { _selection, _rank, _suit, _values, _revealedMark })
            AddChild(child);

        GuiInput += OnGuiInput;
    }

    void OnGuiInput(InputEvent input)
    {
        if (CardId < 0 || input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click) return;
        EmitSignal(SignalName.Clicked, CardId, click.DoubleClick);
        AcceptEvent();
    }
}
