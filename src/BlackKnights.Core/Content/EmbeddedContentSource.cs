using System.Reflection;

namespace BlackKnights.Core.Content;

/// <summary>
/// Reads the content JSON embedded in this assembly at build time (see BlackKnights.Core.csproj).
/// Resource names are the paths under <c>content/</c>, e.g. <c>content/knights/ace.json</c>.
/// </summary>
internal sealed class EmbeddedContentSource : IContentSource
{
    const string Prefix = "content/";
    static readonly Assembly Assembly = typeof(EmbeddedContentSource).Assembly;

    static readonly IReadOnlyList<string> Paths = Assembly.GetManifestResourceNames()
        .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal))
        .Select(name => name.Substring(Prefix.Length))
        .ToArray();

    public string ReadText(string relativePath)
    {
        using var stream = Assembly.GetManifestResourceStream(Prefix + relativePath)
                           ?? throw new FileNotFoundException($"No embedded content '{relativePath}'.", relativePath);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    public IReadOnlyList<string> ListFiles(string relativeDirectory, string extension)
    {
        var directory = relativeDirectory.TrimEnd('/') + "/";
        return Paths
            .Where(path => path.StartsWith(directory, StringComparison.Ordinal) && path.EndsWith(extension, StringComparison.Ordinal))
            .Select(path => path.Substring(directory.Length))
            .Where(name => !name.Contains('/'))
            .ToArray();
    }
}
