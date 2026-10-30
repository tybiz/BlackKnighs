using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>
/// A hand of cards held in a fan (layout in fan_hand.tscn). Cards glide to their place when the hand
/// changes, new ones come in from off the edge, and the hovered card lifts. <see cref="Flip"/> hangs the
/// fan from the top edge, as the opponent's hand seen across the table.
/// </summary>
public partial class FanHand : Container
{
    /// <summary>Size of the cards relative to the card scene (48×64).</summary>
    [Export] public float CardScale { get; set; } = 1;
    /// <summary>Tilt of the outermost cards, in degrees.</summary>
    [Export] public float MaxAngle { get; set; } = 8;
    /// <summary>How far the outermost cards fall behind the centre one, in pixels.</summary>
    [Export] public float Sink { get; set; } = 6;
    /// <summary>Gap between cards; negative overlaps them.</summary>
    [Export] public int Separation { get; set; } = -4;
    /// <summary>Held at the top edge instead of the bottom (the opponent's hand).</summary>
    [Export] public bool Flip { get; set; }
    /// <summary>How far the hovered card rises; 0 turns hovering off.</summary>
    [Export] public float Lift { get; set; } = 12;
    [Export] public float HoverScale { get; set; } = 1.1f;
    /// <summary>Free space between the cards and the held edge.</summary>
    [Export] public float Margin { get; set; } = 4;
    [Export] public double MoveSeconds { get; set; } = 0.18;
    /// <summary>Given to every card, e.g. pixel_minify.gdshader so shrunk cards keep their outlines.</summary>
    [Export] public Material? CardMaterial { get; set; }

    readonly Dictionary<Control, Tween> _tweens = [];
    readonly HashSet<Control> _placed = [];
    Control? _hovered;

    public override void _Ready()
    {
        ChildEnteredTree += node =>
        {
            if (node is not Control card || Lift <= 0) return;
            card.MouseEntered += () => SetHovered(card);
            card.MouseExited += () => { if (_hovered == card) SetHovered(null); };
        };
        ChildExitingTree += node =>
        {
            if (node is not Control card) return;
            _placed.Remove(card);
            _tweens.Remove(card);
            if (_hovered == card) _hovered = null;
        };
    }

    void SetHovered(Control? card)
    {
        _hovered = card;
        QueueSort();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren) Layout();
    }

    void Layout()
    {
        var cards = GetChildren().OfType<Control>().Where(c => c.Visible).ToArray();
        if (cards.Length == 0) return;

        var size = cards[0].GetCombinedMinimumSize();
        var step = size.X * CardScale + Separation;
        var firstCenter = Size.X / 2 - (cards.Length - 1) * step / 2;
        for (var i = 0; i < cards.Length; i++)
        {
            var card = cards[i];
            var t = cards.Length > 1 ? i / (cards.Length - 1f) * 2 - 1 : 0; // -1 … 1
            var hovered = card == _hovered;
            var fall = t * t * Sink;

            // Cards scale and turn around the point they are held at: bottom centre, or top centre when flipped.
            var pivot = new Vector2(size.X / 2, Flip ? 0 : size.Y);
            var held = Flip
                ? new Vector2(firstCenter + i * step, Margin + Sink - fall)
                : new Vector2(firstCenter + i * step, Size.Y - Margin - Sink + fall - (hovered ? Lift : 0));
            var position = held - pivot;
            var rotation = Mathf.DegToRad((Flip ? -t : t) * MaxAngle);
            var scale = Vector2.One * CardScale * (hovered ? HoverScale : 1);

            card.Size = size;
            if (CardMaterial is not null) card.Material = CardMaterial;
            card.PivotOffset = pivot;
            card.ZIndex = hovered ? 1 : 0;
            if (_placed.Add(card))
            {
                // New card: start just past the held edge and slide in.
                card.Position = position + new Vector2(0, Flip ? -size.Y : size.Y);
                card.Rotation = rotation;
                card.Scale = scale;
            }

            if (_tweens.TryGetValue(card, out var running)) running.Kill();
            var tween = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(card, "position", position, MoveSeconds);
            tween.TweenProperty(card, "rotation", rotation, MoveSeconds);
            tween.TweenProperty(card, "scale", scale, MoveSeconds);
            _tweens[card] = tween;
        }
    }

    public override Vector2 _GetMinimumSize() => new(0, 64 * CardScale + Sink + Margin + Lift);
}
