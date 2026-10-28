using BlackKnights.Core.Content;
using Godot;

namespace BlackKnights.Client.Platform;

/// <summary>
/// Reads game content from <c>res://content</c> (copied from the repository's <c>content/</c> on every build).
/// Only file access lives here; loading and validation are in Core (<see cref="ContentCatalog"/>).
/// Godot's file API also works inside exported <c>.pck</c> files, unlike <c>System.IO</c>.
/// </summary>
/// <example><code>var catalog = ContentCatalog.Load(new GodotContentSource());</code></example>
public sealed class GodotContentSource(string root = "res://content") : IContentSource
{
    public string ReadText(string relativePath)
    {
        var path = $"{root}/{relativePath}";
        if (!Godot.FileAccess.FileExists(path))
            throw new FileNotFoundException($"Missing '{path}'. Build the project once so content/ gets copied.", path);
        return Godot.FileAccess.GetFileAsString(path);
    }

    public IReadOnlyList<string> ListFiles(string relativeDirectory, string extension)
    {
        var directory = $"{root}/{relativeDirectory}";
        return DirAccess.DirExistsAbsolute(directory)
            ? DirAccess.GetFilesAt(directory).Where(file => file.EndsWith(extension, StringComparison.Ordinal)).ToArray()
            : [];
    }
}
