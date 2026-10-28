using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Match.Components;

/// <summary>Name, knight, HP bar and status of one player.</summary>
public partial class PlayerPanel : PanelContainer
{
    Label _name = null!;
    Label _status = null!;
    Label _hp = null!;
    ProgressBar _bar = null!;

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Ui.Box(new Color(Palette.Ink, 0.85f), border: Palette.Stone));
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 1);
        AddChild(rows);

        var top = new HBoxContainer();
        _name = Ui.Label("", 10);
        _status = Ui.Label("", 9, Palette.Gold);
        top.AddChild(_name);
        top.AddChild(_status);
        rows.AddChild(top);

        var bottom = new HBoxContainer();
        _bar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(96, 6), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        _bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = Palette.Stone });
        _bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = Palette.Blood });
        _hp = Ui.Label("", 9, Palette.Ash);
        bottom.AddChild(_bar);
        bottom.AddChild(_hp);
        rows.AddChild(bottom);
    }

    public void Display(string name, string knightName, int hp, int maxHp, string status)
    {
        _name.Text = name == knightName ? name : $"{name} · {knightName}";
        _status.Text = status.Length > 0 ? $"  {status}" : "";
        _bar.MaxValue = maxHp;
        _bar.Value = Math.Max(0, hp);
        _hp.Text = $" {Math.Max(0, hp)}/{maxHp}";
    }
}
