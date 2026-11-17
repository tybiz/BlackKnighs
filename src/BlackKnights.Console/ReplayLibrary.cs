using BlackKnights.Client.Sessions;
using BlackKnights.Core;

namespace BlackKnights.Terminal;

internal sealed class ReplayLibrary(string directoryPath)
{
    public string Folder => directoryPath;

    public string[] List() => Directory.Exists(directoryPath)
        ? Directory.EnumerateFiles(directoryPath, "*.json").OrderDescending(StringComparer.Ordinal).ToArray()
        : [];

    public ReplaySession Open(string file) => ReplaySession.FromJson(File.ReadAllBytes(file));

    public string Save(MatchLog log)
    {
        Directory.CreateDirectory(directoryPath);
        var name = $"{DateTime.Now:yyyy-MM-dd_HH-mm-ss}_{Guid.NewGuid():N}";
        var temporary = Path.Combine(directoryPath, name + ".tmp");
        var file = Path.ChangeExtension(temporary, ".json");
        try
        {
            File.WriteAllBytes(temporary, MatchLogSerializer.SerializeToUtf8Bytes(log));
            File.Move(temporary, file);
            return file;
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
