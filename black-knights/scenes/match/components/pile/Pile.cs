using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>
/// Deck or discard stack with a caption (layout in pile.tscn). Set per instance in the scene:
/// <see cref="Clickable"/> (the deck draws) and <see cref="AcceptsCards"/> (the discard pile takes dropped cards).
/// </summary>
public partial class Pile : VBoxContainer
{
    [Signal] public delegate void PressedEventHandler();
    [Signal] public delegate void CardDroppedEventHandler(int cardId);

    [Export] public bool Clickable { get; set; }
    [Export] public bool AcceptsCards { get; set; }

    public override void _Ready()
    {
        if (Clickable) MouseDefaultCursorShape = CursorShape.PointingHand;
    }

    /// <param name="count">Shown after the caption; null shows the caption only.</param>
    public void Display(string texturePath, int? count, string caption)
    {
        GetNode<TextureRect>("Image").Texture = Textures.Load(texturePath);
        GetNode<Label>("Count").Text = count is { } n ? $"{caption} {n}" : caption;
    }

    public override void _GuiInput(InputEvent input)
    {
        if (!Clickable || input is not InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left }) return;
        EmitSignal(SignalName.Pressed);
        AcceptEvent();
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data) => AcceptsCards && Card.DraggedCardId(data) is not null;

    public override void _DropData(Vector2 atPosition, Variant data) => EmitSignal(SignalName.CardDropped, Card.DraggedCardId(data)!.Value);
}
