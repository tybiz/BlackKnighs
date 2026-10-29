using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>Name, knight, HP bar, armor and status of one player (layout in player_panel.tscn).</summary>
public partial class PlayerPanel : PanelContainer
{
    public void Display(string name, string knightName, int hp, int maxHp, int armor, string status)
    {
        GetNode<Label>("Rows/Name").Text = name;
        var knight = GetNode<Label>("Rows/Knight");
        knight.Text = knightName;
        knight.Visible = knightName != name;
        var bar = GetNode<ProgressBar>("Rows/Health/Bar");
        bar.MaxValue = maxHp;
        bar.Value = Math.Max(0, hp);
        GetNode<Label>("Rows/Health/Hp").Text = $"{Math.Max(0, hp)}/{maxHp}";
        var armorLabel = GetNode<Label>("Rows/Health/Armor");
        armorLabel.Text = $"+{armor}";
        armorLabel.Visible = armor > 0;
        GetNode<Label>("Rows/Status").Text = status;
    }
}
