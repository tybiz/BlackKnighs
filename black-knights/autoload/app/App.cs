using BlackKnights.Client.Online;
using BlackKnights.Client.Sessions;
using BlackKnights.Core.Content;
using BlackKnights.Game.Storage;
using Godot;

namespace BlackKnights.Game.Autoload;

/// <summary>Scene paths, in one place.</summary>
public static class ScenePaths
{
	public const string Boot = "res://scenes/menus/boot/boot.tscn";
	public const string MainMenu = "res://scenes/menus/main_menu/main_menu.tscn";
	public const string CharacterSelect = "res://scenes/select/character_select/character_select.tscn";
	public const string OpponentSelect = "res://scenes/select/opponent_select/opponent_select.tscn";
	public const string Match = "res://scenes/match/match.tscn";
	public const string Settings = "res://scenes/menus/settings/settings.tscn";
	public const string Login = "res://scenes/online/login/login.tscn";
	public const string Register = "res://scenes/online/register/register.tscn";
	public const string ConfirmEmail = "res://scenes/online/confirm_email/confirm_email.tscn";
	public const string Profile = "res://scenes/online/profile/profile.tscn";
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

	public UserSettings Settings { get; private set; } = null!;

	/// <summary>REST client for the server in <see cref="UserSettings.ServerUrl"/>; holds the login.</summary>
	public ApiClient Api { get; private set; } = null!;

	/// <summary>Email carried from register or login to the confirm-email screen.</summary>
	public string? PendingEmail { get; set; }

	public override void _EnterTree()
	{
		Instance = this;
		// Numbers like "1.4s" look the same on every system locale.
		System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
		Settings = UserSettings.Load();
		Settings.Apply();
		Api = CreateApi();
	}

	/// <summary>Points the client at another server; the login there starts fresh.</summary>
	public void SetServerUrl(string url)
	{
		if (url == Settings.ServerUrl) return;
		Settings.ServerUrl = url;
		Settings.RefreshToken = null;
		Settings.Save();
		Api.Dispose();
		Api = CreateApi();
	}

	/// <summary>Logs in with the token saved last time; stays logged out if it's gone or the server is down.</summary>
	public async Task RestoreLoginAsync()
	{
		if (Settings.RefreshToken is not { } token || Api.IsLoggedIn) return;
		try
		{
			using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(4));
			await Api.RestoreAsync(token, timeout.Token);
		}
		catch (Exception)
		{
			// Offline or the token expired: play offline, log in again from the menu.
		}
	}

	ApiClient CreateApi()
	{
		var api = new ApiClient(Uri.TryCreate(Settings.ServerUrl, UriKind.Absolute, out var uri) ? uri : new Uri(UserSettings.DefaultServerUrl));
		api.TokensChanged += tokens =>
		{
			Settings.RefreshToken = tokens?.RefreshToken;
			Settings.Save();
		};
		return api;
	}

	/// <summary>Loads and validates content; throws with the file name if something is broken.</summary>
	public void LoadContent() => Content = ContentCatalog.LoadBuiltIn();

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
