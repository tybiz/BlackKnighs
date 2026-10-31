using System.Text.Json;
using System.Text.Json.Serialization;
using BlackKnights.Core.Bots;

namespace BlackKnights.Core.Content;

internal static class ContentLoader
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        // Typos in content files should fail loudly instead of silently using defaults.
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public static Ruleset ParseRuleset(string json) =>
        JsonSerializer.Deserialize<Ruleset>(json, JsonOptions) ?? throw new InvalidDataException("Empty ruleset.");

    public static KnightDefinition ParseKnight(string json) =>
        JsonSerializer.Deserialize<KnightDefinition>(json, JsonOptions) ?? throw new InvalidDataException("Empty knight definition.");

    public static CampaignLevelDefinition ParseCampaignLevel(string json) =>
        JsonSerializer.Deserialize<CampaignLevelDefinition>(json, JsonOptions) ?? throw new InvalidDataException("Empty campaign level.");

    public static Ruleset LoadRuleset(string path) => ParseRuleset(File.ReadAllText(path));

    public static BotDefinition ParseBot(string json) =>
        JsonSerializer.Deserialize<BotDefinition>(json, JsonOptions) ?? throw new InvalidDataException("Empty bot definition.");

    /// <summary>Loads every <c>*.json</c> in the directory, ordered by file name.</summary>
    /// <remarks>Works for <c>content/knights</c> and <c>content/enemies</c> (same format).</remarks>
    public static IReadOnlyList<KnightDefinition> LoadKnights(string directory) =>
        LoadAll(directory, ParseKnight, k => k.Id, "knight");

    public static IReadOnlyList<BotDefinition> LoadBots(string directory) =>
        LoadAll(directory, ParseBot, b => b.Id, "bot");

    static IReadOnlyList<T> LoadAll<T>(string directory, Func<string, T> parse, Func<T, string> id, string kind)
    {
        var items = new List<T>();
        foreach (var file in Directory.GetFiles(directory, "*.json").OrderBy(f => f, StringComparer.Ordinal))
        {
            try
            {
                items.Add(parse(File.ReadAllText(file)));
            }
            catch (JsonException e)
            {
                throw new InvalidDataException($"Invalid {kind} file '{file}': {e.Message}", e);
            }
        }

        var duplicate = items.GroupBy(id).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new InvalidDataException($"Duplicate {kind} id '{duplicate.Key}'.");
        return items;
    }
}
