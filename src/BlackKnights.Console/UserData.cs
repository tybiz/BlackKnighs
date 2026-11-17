using System.Text.Json;

namespace BlackKnights.Terminal;

/// <summary>Options, the saved login and campaign progress, kept in one JSON file next to the replays.</summary>
internal sealed class UserData
{
    public const string DefaultServerUrl = "http://localhost:8081";
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private string path = "";

    public string ServerUrl { get; set; } = DefaultServerUrl;

    /// <summary>Lets the game log in again on start; null when logged out.</summary>
    public string? RefreshToken { get; set; }

    /// <summary>Ids of the campaign levels won.</summary>
    public HashSet<string> CompletedLevels { get; set; } = [];

    public static UserData Load(string path)
    {
        UserData data;
        try
        {
            data = File.Exists(path) ? JsonSerializer.Deserialize<UserData>(File.ReadAllText(path), Json) ?? new() : new();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            data = new();
        }
        data.path = path;
        return data;
    }

    /// <returns>False when the file can't be written (the game goes on with the values in memory).</returns>
    public bool Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(this, Json));
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
