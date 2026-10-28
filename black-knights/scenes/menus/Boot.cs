using BlackKnights.Game.Autoload;
using BlackKnights.Game.Presentation;
using Godot;

namespace BlackKnights.Game.Scenes.Menus;

/// <summary>Loads content, then opens the main menu. Shows the error if content is broken.</summary>
public partial class Boot : ColorRect
{
    public override void _Ready()
    {
        try
        {
            App.Instance.LoadContent();
        }
        catch (Exception ex)
        {
            var error = Ui.Label($"Content failed to load:\n{ex.Message}", 10, Palette.Blood);
            error.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            error.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(error);
            return;
        }
        GetTree().CreateTimer(0.6).Timeout += () => App.Instance.GoTo(ScenePaths.MainMenu);
    }
}
