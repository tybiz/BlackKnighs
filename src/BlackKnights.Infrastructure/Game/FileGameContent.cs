using BlackKnights.Application.Game;
using BlackKnights.Application.Interfaces;
using BlackKnights.Core.Content;
using Microsoft.Extensions.Options;

namespace BlackKnights.Infrastructure.Game;

/// <summary>
/// Loads the content directory once through Core's <see cref="ContentCatalog"/> (same loading and validation
/// as the game client). Only playable knights are offered online; campaign enemies and bots stay offline.
/// </summary>
public sealed class FileGameContent : IGameContent
{
    readonly ContentCatalog _catalog;

    public FileGameContent(IOptions<GameSettings> settings)
    {
        var path = settings.Value.ContentPath;
        var root = Path.IsPathRooted(path) ? path : Path.Combine(AppContext.BaseDirectory, path);
        _catalog = ContentCatalog.Load(new DirectoryContentSource(root));
    }

    public Ruleset Rules => _catalog.Rules;
    public IReadOnlyList<KnightDefinition> Knights => _catalog.Knights;

    public KnightDefinition? FindKnight(string id) => _catalog.FindKnight(id);
}
