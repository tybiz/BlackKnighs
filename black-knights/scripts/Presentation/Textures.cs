using Godot;

namespace BlackKnights.Game.Presentation;

/// <summary>Cached texture loading; a missing file gives null instead of an error, so missing art shows as empty.</summary>
public static class Textures
{
    static readonly Dictionary<string, Texture2D?> Cache = [];

    public static Texture2D? Load(string path)
    {
        if (!Cache.TryGetValue(path, out var texture))
        {
            texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            Cache[path] = texture;
        }
        return texture;
    }

    public static Font? LoadFont(string path) => ResourceLoader.Exists(path) ? GD.Load<Font>(path) : null;
}
