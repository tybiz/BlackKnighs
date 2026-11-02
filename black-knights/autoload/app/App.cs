using BlackKnights.Client.Online;
using BlackKnights.Client.Sessions;
using BlackKnights.Core;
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
	public const string Guide = "res://scenes/menus/guide/guide.tscn";
	public const string Lobby = "res://scenes/online/lobby/lobby.tscn";
	public const string LoreStop = "res://scenes/campaign/lore_stop/lore_stop.tscn";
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

	/// <summary>The campaign level being played; null in a quick match.</summary>
	public CampaignLevelDefinition? CampaignLevel { get; private set; }

	public CampaignProgress Campaign { get; private set; } = null!;

	/// <summary>The match the match scene shows.</summary>
	public IGameSession? Session { get; private set; }

	public UserSettings Settings { get; private set; } = null!;

	/// <summary>REST client for the server in <see cref="UserSettings.ServerUrl"/>; holds the login.</summary>
	public ApiClient Api { get; private set; } = null!;

	/// <summary>Real-time connection to the game server while online; null until the lobby connects.</summary>
	public GameConnection? Connection { get; private set; }

	/// <summary>Email carried from register or login to the confirm-email screen.</summary>
	public string? PendingEmail { get; set; }

	public override void _EnterTree()
	{
		Instance = this;
		// Numbers like "1.4s" look the same on every system locale.
		System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
		Settings = UserSettings.Load();
		Settings.Apply();
		Campaign = CampaignProgress.Load();
		Api = CreateApi();
	}

	public override void _Process(double delta) => Connection?.Update();

	Task? _connecting;

	/// <summary>
	/// Connects to the game server (once per login; callers during a running attempt share it); a found match
	/// opens the match scene.
	/// </summary>
	public Task ConnectAsync()
	{
		if (Connection is null)
		{
			Connection = new GameConnection(Api);
			Connection.MatchStarted += StartOnlineMatch;
		}
		if (Connection.Status != ConnectionStatus.Disconnected) return _connecting ?? Task.CompletedTask;
		return _connecting = Connection.ConnectAsync();
	}

	/// <summary>Drops the game server connection (logout, other server).</summary>
	public async Task DisconnectAsync()
	{
		if (Connection is not { } connection) return;
		Connection = null;
		_connecting = null;
		try
		{
			await connection.DisposeAsync();
		}
		catch (Exception)
		{
			// Already gone.
		}
	}

	/// <summary>Logs out on the server (best effort) and drops the connection.</summary>
	public async Task LogOutAsync()
	{
		await DisconnectAsync();
		try
		{
			await Api.LogoutAsync();
		}
		catch (Exception)
		{
			// The server forgets the token on its own; locally we're logged out either way.
		}
	}

	void StartOnlineMatch(OnlineSession session)
	{
		EndSession();
		CampaignLevel = null;
		Session = session;
		GoTo(ScenePaths.Match);
	}

	/// <summary>Points the client at another server; the login there starts fresh.</summary>
	public void SetServerUrl(string url)
	{
		if (url == Settings.ServerUrl) return;
		_ = DisconnectAsync();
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

	/// <summary>Quick match: the player picks knight and opponent.</summary>
	public void StartQuickMatch()
	{
		CampaignLevel = null;
		GoTo(ScenePaths.CharacterSelect);
	}

	/// <summary>Campaign: the next level not won yet; the knight is picked first, then its lore, then the duel.</summary>
	public void StartCampaign()
	{
		CampaignLevel = Campaign.NextLevel(Content.Campaign);
		if (CampaignLevel is null) return;
		BotId = CampaignLevel.Opponent;
		GoTo(ScenePaths.CharacterSelect);
	}

	/// <summary>Called when a match ends; a won campaign duel is saved as completed.</summary>
	public void RecordResult(SessionResult result)
	{
		if (CampaignLevel is { } level && result.Outcome == MatchOutcome.Win) Campaign.MarkCompleted(level.Id);
	}

	public void EndSession()
	{
		Session?.Dispose();
		Session = null;
	}
}
