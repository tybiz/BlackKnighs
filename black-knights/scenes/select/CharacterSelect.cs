using BlackKnights.Core.Content;
using BlackKnights.Game.Autoload;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Select;

/// <summary>Simple knight list for the demo; becomes the torch-lit hall later.</summary>
public partial class CharacterSelect : ColorRect
{
    public override void _Ready()
    {
        var column = Ui.CenteredColumn(this);
        column.AddChild(Ui.Label("Choose your knight", 16, Palette.Parchment, HorizontalAlignment.Center));
        foreach (var knight in App.Instance.Content.Knights)
        {
            column.AddChild(Ui.Button($"{knight.Name}  ·  {knight.MaxHp} HP", () =>
            {
                App.Instance.KnightId = knight.Id;
                App.Instance.GoTo(ScenePaths.OpponentSelect);
            }, 12));
            column.AddChild(Ui.Label(Describe(knight), 9, Palette.Ash));
        }
        column.AddChild(Ui.Button("Back", () => App.Instance.GoTo(ScenePaths.MainMenu)));
    }

    static string Describe(KnightDefinition knight)
    {
        var parts = knight.Skills.Select(s => $"skill: {s.Name ?? s.Id}")
            .Concat(knight.Passives.Select(p => $"passive: {p.Effect}"))
            .Append($"hand {knight.HandLimit}");
        return "    " + string.Join(", ", parts);
    }
}
