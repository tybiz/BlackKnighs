using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>
/// Both tables, laid out flat in a SubViewport and shown tilted by table_perspective.gdshader (layout in
/// table_surface.tscn). The viewport is <see cref="ContentScale"/> times larger than the surface, so its
/// cards come out smaller. Dropping a hand card anywhere on it plays it.
/// </summary>
public partial class TableSurface : TextureRect
{
    [Signal] public delegate void CardDroppedEventHandler(int cardId);

    /// <summary>Size of the table's cards on screen relative to the card scene.</summary>
    [Export] public float ContentScale { get; set; } = 1;

    SubViewport Viewport => GetNode<SubViewport>("Viewport");
    public HBoxContainer OpponentTable => GetNode<HBoxContainer>("Viewport/Rows/OpponentTable");
    public HBoxContainer MyTable => GetNode<HBoxContainer>("Viewport/Rows/MyTable");

    public override void _Ready()
    {
        Resized += FitViewport;
        FitViewport();
    }

    void FitViewport() => Viewport.Size = (Vector2I)(Size / ContentScale).Round();

    public override bool _CanDropData(Vector2 atPosition, Variant data) => Card.DraggedCardId(data) is not null;

    public override void _DropData(Vector2 atPosition, Variant data) => EmitSignal(SignalName.CardDropped, Card.DraggedCardId(data)!.Value);
}
