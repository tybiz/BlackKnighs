using BlackKnights.Client.Sessions;
using BlackKnights.Core.Content;
using BlackKnights.Game.Platform;
using Godot;

namespace BlackKnights.Game.Autoload;

/// <summary>Scene paths, in one place.</summary>
public static class ScenePaths
{
	public const string Boot = "res://scenes/menus/boot.tscn";
	public const string MainMenu = "res://scenes/menus/main_menu.tscn";
	public const string CharacterSelect = "res://scenes/select/character_select.tscn";
	public const string OpponentSelect = "res://scenes/select/opponent_select.tscn";
	public const string Match = "res://scenes/match/match.tscn";
}

/// <summary>
/// Global glue: loaded content, the player's choices, the current session and scene switching.
/// Holds library objects only; no game rules.
/// </summary>
public partial class App : Node
{
	public static App Instance { get; private set; } = null!;

	public ContentCatalog Content { get; private set; } = null!;

	/// <summary>Knight chosen in character select.</summary>
	public string? KnightId { get; set; }

	/// <summary>Bot chosen in opponent select.</summary>
	public string? BotId { get; set; }

	/// <summary>The match the match scene shows.</summary>
	public IGameSession? Session { get; private set; }

	public override void _EnterTree()
	{
		Instance = this;
		ThemeDB.FallbackFontSize = 10;
		// Numbers like "1.4s" look the same on every system locale.
		System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
	}

	/// <summary>Loads and validates content; throws with the file name if something is broken.</summary>
	public void LoadContent() => Content = ContentCatalog.Load(new GodotContentSource());

	public void GoTo(string scenePath) => GetTree().ChangeSceneToFile(scenePath);

	/// <summary>Starts an offline match with the chosen knight and bot and opens the match scene.</summary>
	public void StartLocalMatch()
	{
		if (KnightId is null || BotId is null) throw new InvalidOperationException("Choose a knight and an opponent first.");
		EndSession();
		Session = new LocalSession(Content, KnightId, BotId);
		GoTo(ScenePaths.Match);
	}

	public void EndSession()
	{
		Session?.Dispose();
		Session = null;
	}
}
