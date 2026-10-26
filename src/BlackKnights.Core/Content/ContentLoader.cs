using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlackKnights.Core.Content;

public static class ContentLoader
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

    public static Ruleset LoadRuleset(string path) => ParseRuleset(File.ReadAllText(path));

    /// <summary>Loads every <c>*.json</c> in the directory, ordered by file name.</summary>
    public static IReadOnlyList<KnightDefinition> LoadKnights(string directory)
    {
        var knights = new List<KnightDefinition>();
        foreach (var file in Directory.GetFiles(directory, "*.json").OrderBy(f => f, StringComparer.Ordinal))
        {
            try
            {
                knights.Add(ParseKnight(File.ReadAllText(file)));
            }
            catch (JsonException e)
            {
                throw new InvalidDataException($"Invalid knight file '{file}': {e.Message}", e);
            }
        }

        var duplicate = knights.GroupBy(k => k.Id).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new InvalidDataException($"Duplicate knight id '{duplicate.Key}'.");
        return knights;
    }
}
