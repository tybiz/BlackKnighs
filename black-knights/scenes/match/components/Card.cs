using BlackKnights.Core;
using BlackKnights.Core.Cards;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>One card (layout in card.tscn): a face from a <see cref="CardView"/> or a back.</summary>
public partial class Card : TextureRect
{
    public const string ScenePath = "res://scenes/match/components/card.tscn";

    [Signal] public delegate void ClickedEventHandler(int cardId, bool doubleClick);

    Label RankLabel => GetNode<Label>("Rank");
    Label ValuesLabel => GetNode<Label>("Values");
    TextureRect SuitIcon => GetNode<TextureRect>("Suit");
    HFlowContainer MergedSuits => GetNode<HFlowContainer>("MergedSuits");
    TextureRect Selection => GetNode<TextureRect>("Selection");
    TextureRect RevealedMark => GetNode<TextureRect>("Revealed");

    /// <summary>Id of the shown card; -1 for a back.</summary>
    public int CardId { get; private set; } = -1;

    public bool Selected
    {
        get => Selection.Visible;
        set => Selection.Visible = value;
    }

    /// <summary>Marks an opponent card revealed by Peek.</summary>
    public bool Revealed
    {
        set => RevealedMark.Visible = value;
    }

    /// <summary>Keyboard key shown on the card (hand cards: "1"–"4"); null hides it.</summary>
    public string? KeyHint
    {
        set
        {
            var key = GetNode<Label>("Key");
            key.Text = value ?? "";
            key.Visible = value is not null;
        }
    }

    public override void _Ready() => GuiInput += OnGuiInput;

    public void Display(CardView view)
    {
        CardId = view.Id.Value;
        Texture = Textures.Load(view.Rank is null ? AssetPaths.CardFrontMerged : AssetPaths.CardFront);
        RankLabel.Text = view.Rank is { } rank ? UiText.Rank(rank) : "";
        RankLabel.AddThemeColorOverride("font_color", view.Suit is Suit.Hearts or Suit.Diamonds ? Palette.Blood : Palette.White);
        SuitIcon.Texture = Textures.Load(AssetPaths.Suit(view.Suit));
        ValuesLabel.Text = UiText.Values(view.Values);
        ValuesLabel.AddThemeColorOverride("font_color", view.Rank is null ? Palette.Diamond : Palette.Ash);
        SetFaceVisible(true);
        ShowMergedSuits(view);
    }

    public void DisplayBack()
    {
        CardId = -1;
        Texture = Textures.Load(AssetPaths.CardBack);
        SetFaceVisible(false);
        MergedSuits.Visible = false;
    }

    /// <summary>A merged card shows every suit it carries (each one applies its effect) instead of the corner icon.</summary>
    void ShowMergedSuits(CardView view)
    {
        var merged = view.Rank is null;
        SuitIcon.Visible = !merged;
        MergedSuits.Visible = merged;
        foreach (var icon in MergedSuits.GetChildren()) icon.QueueFree();
        if (!merged) return;
        foreach (var suit in view.Suits)
            MergedSuits.AddChild(new TextureRect { Texture = Textures.Load(AssetPaths.Suit(suit)), MouseFilter = MouseFilterEnum.Ignore });
    }

    void SetFaceVisible(bool visible)
    {
        RankLabel.Visible = SuitIcon.Visible = ValuesLabel.Visible = visible;
        MouseDefaultCursorShape = visible ? CursorShape.PointingHand : CursorShape.Arrow;
    }

    void OnGuiInput(InputEvent input)
    {
        if (CardId < 0 || input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click) return;
        EmitSignal(SignalName.Clicked, CardId, click.DoubleClick);
        AcceptEvent();
    }
}
