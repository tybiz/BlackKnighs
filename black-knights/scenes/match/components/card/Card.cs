using BlackKnights.Core;
using BlackKnights.Core.Cards;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>
/// One card (layout in card.tscn): a face from a <see cref="CardView"/> or a back. Hand cards can be
/// dragged (<see cref="Draggable"/>) and take another dragged card to merge (<see cref="AcceptsMerge"/>).
/// </summary>
public partial class Card : TextureRect
{
    public const string ScenePath = "res://scenes/match/components/card/card.tscn";
    static readonly PackedScene DragPreviewScene = GD.Load<PackedScene>("res://scenes/match/components/card_drag_preview/card_drag_preview.tscn");
    static readonly PackedScene SuitIconScene = GD.Load<PackedScene>("res://scenes/match/components/suit_icon/suit_icon.tscn");
    const string DragKey = "card";

    /// <summary>Left click released without dragging.</summary>
    [Signal] public delegate void ClickedEventHandler(int cardId);
    /// <summary>Another card (<paramref name="draggedId"/>) was dropped on this one.</summary>
    [Signal] public delegate void CardDroppedEventHandler(int draggedId, int targetId);

    CardView? _view;

    public bool Draggable { get; set; }
    public bool AcceptsMerge { get; set; }

    /// <summary>Id of the card being dragged, or null when the drag is something else.</summary>
    public static int? DraggedCardId(Variant data) =>
        data.VariantType == Variant.Type.Dictionary && data.AsGodotDictionary().TryGetValue(DragKey, out var id) ? id.AsInt32() : null;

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
        _view = view;
        Texture = Textures.Load(view.Rank is null ? AssetPaths.CardFrontMerged : AssetPaths.CardFront);
        RankLabel.Text = view.Rank is { } rank ? UiText.Rank(rank) : "";
        RankLabel.AddThemeColorOverride("font_color", view.Suit is Suit.Hearts or Suit.Diamonds ? Palette.Blood : Palette.White);
        SuitIcon.Texture = Textures.Load(AssetPaths.Suit(view.Suit));
        ValuesLabel.Text = UiText.Values(view.Values);
        // Large like the rank; long merged lists (e.g. "2/12/22") drop to the small size to fit the card.
        ValuesLabel.AddThemeFontSizeOverride("font_size", ValuesLabel.Text.Length > 5 ? 8 : 16);
        ValuesLabel.AddThemeColorOverride("font_color", view.Rank is null ? Palette.Diamond : Palette.White);
        SetFaceVisible(true);
        ShowMergedSuits(view);
    }

    public void DisplayBack()
    {
        CardId = -1;
        _view = null;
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
        {
            var icon = SuitIconScene.Instantiate<TextureRect>();
            icon.Texture = Textures.Load(AssetPaths.Suit(suit));
            MergedSuits.AddChild(icon);
        }
    }

    void SetFaceVisible(bool visible)
    {
        RankLabel.Visible = SuitIcon.Visible = ValuesLabel.Visible = visible;
        MouseDefaultCursorShape = visible ? CursorShape.PointingHand : CursorShape.Arrow;
    }

    void OnGuiInput(InputEvent input)
    {
        // On release: a press may still turn into a drag.
        if (CardId < 0 || input is not InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left }) return;
        EmitSignal(SignalName.Clicked, CardId);
        AcceptEvent();
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        if (!Draggable || _view is null) return default;
        var preview = DragPreviewScene.Instantiate<Control>();
        preview.GetNode<Card>("Card").Display(_view);
        SetDragPreview(preview);
        return new Godot.Collections.Dictionary { [DragKey] = CardId };
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data) =>
        AcceptsMerge && DraggedCardId(data) is { } id && id != CardId;

    public override void _DropData(Vector2 atPosition, Variant data) =>
        EmitSignal(SignalName.CardDropped, DraggedCardId(data)!.Value, CardId);

}
