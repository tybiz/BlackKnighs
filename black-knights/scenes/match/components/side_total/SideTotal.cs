using BlackKnights.Core.Cards;
using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>One player's table total and how many of each suit is on it (layout in side_total.tscn). All four suit slots always keep their place; suits with none are just not drawn..</summary>
public partial class SideTotal : VBoxContainer
{
    public void Display(string caption, string sum, Color color, IReadOnlyDictionary<Suit, int> suits)
    {
        GetNode<Label>("Caption").Text = caption;
        var label = GetNode<Label>("Sum");
        label.Text = sum;
        label.AddThemeColorOverride("font_color", color);
        foreach (var suit in Enum.GetValues<Suit>())
        {
            var row = GetNode<Control>($"Suits/{suit}");
            var count = suits.GetValueOrDefault(suit);
            row.Modulate = count > 0 ? Colors.White : Colors.Transparent;
            row.GetNode<Label>("Count").Text = $"x{count}";
        }
    }
}
