using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>
/// Both tables, laid out flat in a SubViewport and shown tilted by table_perspective.gdshader (layout in
/// table_surface.tscn). The viewport is <see cref="ContentScale"/> times larger than the surface, so its
/// cards come out smaller. Dropping a hand card anywhere on it plays it. At the end of a round
/// <see cref="SweepAway"/> slides the cards off towards the discard pile.
/// </summary>
public partial class TableSurface : TextureRect
{
    [Signal] public delegate void CardDroppedEventHandler(int cardId);
    /// <summary>A card on the opponent's table was clicked.</summary>
    [Signal] public delegate void OpponentCardClickedEventHandler();

    /// <summary>Size of the table's cards on screen relative to the card scene.</summary>
    [Export] public float ContentScale { get; set; } = 1;

    /// <summary>How long the resolved cards stay put before they go, so the totals can be read.</summary>
    const double SweepDelay = 0.7, SweepDuration = 0.45, SweepStagger = 0.06;

    SubViewport Viewport => GetNode<SubViewport>("Viewport");
    Control Sweep => GetNode<Control>("Viewport/Sweep");
    public HBoxContainer OpponentTable => GetNode<HBoxContainer>("Viewport/Rows/OpponentTable");
    public HBoxContainer MyTable => GetNode<HBoxContainer>("Viewport/Rows/MyTable");

    public override void _Ready()
    {
        Resized += FitViewport;
        FitViewport();
    }

    void FitViewport() => Viewport.Size = (Vector2I)(Size / ContentScale).Round();

    /// <summary>
    /// Moves the cards on both tables to the sweep layer, where they wait a moment, then slide right and fade
    /// one after another, and are freed. The rows are empty afterwards.
    /// </summary>
    public void SweepAway()
    {
        // Rightmost first, so no card slides over one still waiting.
        var cards = MyTable.GetChildren().OfType<Control>().Reverse().Concat(OpponentTable.GetChildren().OfType<Control>().Reverse()).ToArray();
        for (var i = 0; i < cards.Length; i++)
        {
            var card = cards[i];
            var position = card.GlobalPosition;
            card.GetParent().RemoveChild(card);
            Sweep.AddChild(card);
            card.Position = position;
            card.PivotOffset = card.Size / 2;

            var tween = card.CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
            var delay = SweepDelay + i * SweepStagger;
            tween.TweenProperty(card, "position:x", Viewport.Size.X + card.Size.X, SweepDuration).SetDelay(delay);
            tween.TweenProperty(card, "position:y", position.Y - 12, SweepDuration).SetDelay(delay);
            tween.TweenProperty(card, "rotation", 0.35f, SweepDuration).SetDelay(delay);
            tween.TweenProperty(card, "modulate:a", 0f, SweepDuration).SetDelay(delay);
            tween.Chain().TweenCallback(Callable.From(card.QueueFree));
        }
    }

    public override void _GuiInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click) return;
        var point = ToTable(click.Position);
        if (OpponentTable.GetChildren().OfType<Control>().Any(card => card.GetGlobalRect().HasPoint(point)))
        {
            EmitSignal(SignalName.OpponentCardClicked);
            AcceptEvent();
        }
    }

    /// <summary>A point on this rect to the flat table in the viewport: the inverse of table_perspective.gdshader's tilt.</summary>
    Vector2 ToTable(Vector2 point)
    {
        var farWidth = (Material as ShaderMaterial)?.GetShaderParameter("far_width").AsSingle() ?? 1f;
        var uv = point / Size;
        var w = Mathf.Lerp(farWidth, 1f, uv.Y);
        return new Vector2((uv.X - 0.5f) / w + 0.5f, uv.Y / w) * (Vector2)Viewport.Size;
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data) => Card.DraggedCardId(data) is not null;

    public override void _DropData(Vector2 atPosition, Variant data) => EmitSignal(SignalName.CardDropped, Card.DraggedCardId(data)!.Value);
}
