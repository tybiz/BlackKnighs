using Godot;

namespace BlackKnights.Game.Storage;

/// <summary>
/// The player's options and saved login, kept in <c>user://settings.cfg</c>. Plain data; applying
/// them to the window and audio happens in <see cref="Apply"/>.
/// </summary>
public sealed class UserSettings
{
    const string Path = "user://settings.cfg";
    public const string DefaultServerUrl = "http://localhost:8081";

    public bool Fullscreen { get; set; }
    /// <summary>0–100.</summary>
    public int MasterVolume { get; set; } = 80;
    public string ServerUrl { get; set; } = DefaultServerUrl;
    /// <summary>Lets the game log in again on start; null when logged out.</summary>
    public string? RefreshToken { get; set; }

    public static UserSettings Load()
    {
        var file = new ConfigFile();
        if (file.Load(Path) != Error.Ok) return new UserSettings();
        return new UserSettings
        {
            Fullscreen = file.GetValue("video", "fullscreen", false).AsBool(),
            MasterVolume = Math.Clamp(file.GetValue("audio", "master_volume", 80).AsInt32(), 0, 100),
            ServerUrl = file.GetValue("online", "server_url", DefaultServerUrl).AsString(),
            RefreshToken = file.GetValue("online", "refresh_token", "").AsString() is { Length: > 0 } token ? token : null,
        };
    }

    public void Save()
    {
        var file = new ConfigFile();
        file.SetValue("video", "fullscreen", Fullscreen);
        file.SetValue("audio", "master_volume", MasterVolume);
        file.SetValue("online", "server_url", ServerUrl);
        file.SetValue("online", "refresh_token", RefreshToken ?? "");
        file.Save(Path);
    }

    /// <summary>Puts the window mode and volume into effect.</summary>
    public void Apply()
    {
        DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
        AudioServer.SetBusVolumeDb(0, MasterVolume == 0 ? -80 : Mathf.LinearToDb(MasterVolume / 100f));
    }
}
