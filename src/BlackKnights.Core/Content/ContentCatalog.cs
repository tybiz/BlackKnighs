using System.Text.Json;
using BlackKnights.Core.Bots;
using BlackKnights.Core.Effects;

namespace BlackKnights.Core.Content;

/// <summary>
/// Where content files come from. Core only knows paths relative to the content root
/// (<c>rules/default.json</c>, <c>knights/</c>…): embedded in this assembly for game clients,
/// a directory on disk for the server and tests.
/// </summary>
internal interface IContentSource
{
    /// <exception cref="FileNotFoundException">The file doesn't exist.</exception>
    string ReadText(string relativePath);

    /// <summary>File names (not paths) in the directory with the given extension; empty if the directory doesn't exist.</summary>
    IReadOnlyList<string> ListFiles(string relativeDirectory, string extension);
}

/// <summary>Reads content from a directory on disk.</summary>
internal sealed class DirectoryContentSource(string root) : IContentSource
{
    public string Root { get; } = root;

    public string ReadText(string relativePath) => File.ReadAllText(Path.Combine(Root, relativePath));

    public IReadOnlyList<string> ListFiles(string relativeDirectory, string extension)
    {
        var directory = Path.Combine(Root, relativeDirectory);
        return Directory.Exists(directory)
            ? Directory.GetFiles(directory, "*" + extension).Select(file => Path.GetFileName(file)).ToArray()
            : [];
    }
}

/// <summary>
/// All game content, loaded and validated: the ruleset, playable knights, campaign enemies, bot profiles and
/// campaign levels.
/// </summary>
public sealed class ContentCatalog
{
    public const string RulesPath = "rules/default.json";
    public const string KnightsDirectory = "knights";
    public const string EnemiesDirectory = "enemies";
    public const string BotsDirectory = "bots";
    public const string CampaignDirectory = "campaign";

    ContentCatalog(Ruleset rules, IReadOnlyList<KnightDefinition> knights, IReadOnlyList<KnightDefinition> enemies,
        IReadOnlyList<BotDefinition> bots, IReadOnlyList<CampaignLevelDefinition> campaign)
    {
        Campaign = campaign;
        Rules = rules;
        Knights = knights;
        Enemies = enemies;
        Bots = bots;
    }

    public Ruleset Rules { get; }

    /// <summary>Playable knights (also available online).</summary>
    public IReadOnlyList<KnightDefinition> Knights { get; }

    /// <summary>Campaign-only opponents (offline only).</summary>
    public IReadOnlyList<KnightDefinition> Enemies { get; }

    public IReadOnlyList<BotDefinition> Bots { get; }

    /// <summary>Campaign levels in play order.</summary>
    public IReadOnlyList<CampaignLevelDefinition> Campaign { get; }

    public KnightDefinition? FindKnight(string id) => Knights.FirstOrDefault(k => k.Id == id);

    /// <summary>A knight or an enemy by id.</summary>
    public KnightDefinition Character(string id) =>
        Knights.Concat(Enemies).FirstOrDefault(k => k.Id == id)
        ?? throw new KeyNotFoundException($"No knight or enemy '{id}'.");

    public BotDefinition Bot(string id) =>
        Bots.FirstOrDefault(b => b.Id == id) ?? throw new KeyNotFoundException($"No bot '{id}'.");

    /// <summary>The knight or enemy a bot plays.</summary>
    public KnightDefinition CharacterOf(BotDefinition bot) => Character(bot.Knight);

    /// <summary>
    /// Loads and validates everything: unknown effects, duplicate ids, bots playing missing characters and
    /// broken JSON all fail here, with the file name in the message.
    /// </summary>
    /// <summary>The content shipped inside this library (the repository's <c>content/</c> at build time).</summary>
    public static ContentCatalog LoadBuiltIn() => Load(new EmbeddedContentSource());

    internal static ContentCatalog Load(IContentSource source, EffectRegistry? registry = null)
    {
        var rules = Parse(source, RulesPath, ContentLoader.ParseRuleset);
        var knights = LoadDirectory(source, KnightsDirectory, ContentLoader.ParseKnight, k => k.Id);
        var enemies = LoadDirectory(source, EnemiesDirectory, ContentLoader.ParseKnight, k => k.Id);
        var bots = LoadDirectory(source, BotsDirectory, ContentLoader.ParseBot, b => b.Id);
        var campaign = LoadDirectory(source, CampaignDirectory, ContentLoader.ParseCampaignLevel, l => l.Id)
            .OrderBy(l => l.Order).ToArray();

        if (knights.Count == 0)
            throw new InvalidDataException($"No knights in '{KnightsDirectory}/'.");
        var clash = knights.Select(k => k.Id).Intersect(enemies.Select(e => e.Id)).FirstOrDefault();
        if (clash is not null)
            throw new InvalidDataException($"'{clash}' is both a knight and an enemy.");

        registry ??= EffectRegistry.CreateDefault();
        foreach (var character in knights.Concat(enemies))
            registry.Validate(character);

        var catalog = new ContentCatalog(rules, knights, enemies, bots, campaign);
        foreach (var bot in bots)
        {
            if (!catalog.Knights.Concat(catalog.Enemies).Any(k => k.Id == bot.Knight))
                throw new InvalidDataException($"Bot '{bot.Id}' plays '{bot.Knight}', which is neither a knight nor an enemy.");
        }
        foreach (var level in campaign)
        {
            if (bots.All(b => b.Id != level.Opponent))
                throw new InvalidDataException($"Campaign level '{level.Id}' fights '{level.Opponent}', which is not a bot.");
        }
        var order = campaign.GroupBy(l => l.Order).FirstOrDefault(g => g.Count() > 1);
        if (order is not null)
            throw new InvalidDataException($"Campaign levels {string.Join(", ", order.Select(l => $"'{l.Id}'"))} share order {order.Key}.");
        return catalog;
    }

    static IReadOnlyList<T> LoadDirectory<T>(IContentSource source, string directory, Func<string, T> parse, Func<T, string> id)
    {
        var items = source.ListFiles(directory, ".json")
            .Order(StringComparer.Ordinal)
            .Select(file => Parse(source, $"{directory}/{file}", parse))
            .ToArray();

        var duplicate = items.GroupBy(id).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new InvalidDataException($"Duplicate id '{duplicate.Key}' in '{directory}/'.");
        return items;
    }

    static T Parse<T>(IContentSource source, string path, Func<string, T> parse)
    {
        try
        {
            return parse(source.ReadText(path));
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Invalid content file '{path}': {ex.Message}", ex);
        }
    }
}
