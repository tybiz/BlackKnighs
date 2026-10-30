using System.Text.Json;
using BlackKnights.Core.Content;

namespace BlackKnights.Core.Effects;

/// <summary>Maps effect names used in knight JSON to their implementations.</summary>
internal sealed class EffectRegistry
{
    readonly Dictionary<string, Func<JsonElement, PassiveEffect>> _passives = new(StringComparer.Ordinal);
    readonly Dictionary<string, Func<JsonElement, SkillEffect>> _skills = new(StringComparer.Ordinal);

    public static EffectRegistry CreateDefault()
    {
        var registry = new EffectRegistry();
        registry.RegisterPassive("AceValues", p => new AceValuesPassive(p));
        registry.RegisterPassive("ExtraValue", p => new ExtraValuePassive(p));
        registry.RegisterSkill("PeekOpponentTable", _ => new PeekOpponentTableSkill());
        registry.RegisterSkill("MergeCards", _ => new MergeCardsSkill());
        return registry;
    }

    public void RegisterPassive(string name, Func<JsonElement, PassiveEffect> factory) => _passives.Add(name, factory);

    public void RegisterSkill(string name, Func<JsonElement, SkillEffect> factory) => _skills.Add(name, factory);

    public PassiveEffect CreatePassive(EffectDefinition definition) =>
        _passives.TryGetValue(definition.Effect, out var factory)
            ? factory(definition.Params)
            : throw new InvalidDataException($"Unknown passive effect '{definition.Effect}'.");

    public SkillEffect CreateSkill(SkillDefinition definition) =>
        _skills.TryGetValue(definition.Effect, out var factory)
            ? factory(definition.Params)
            : throw new InvalidDataException($"Unknown skill effect '{definition.Effect}' (skill '{definition.Id}').");

    /// <summary>Throws if any effect of the knight is unknown or has invalid params.</summary>
    public void Validate(KnightDefinition knight)
    {
        foreach (var passive in knight.Passives) CreatePassive(passive);
        foreach (var skill in knight.Skills) CreateSkill(skill);
        var duplicate = knight.Skills.GroupBy(s => s.Id).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new InvalidDataException($"Knight '{knight.Id}' has duplicate skill id '{duplicate.Key}'.");
    }
}

internal static class EffectParams
{
    public static int RequiredInt(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetInt32()
            : throw new InvalidDataException($"Missing int param '{name}'.");

    public static TEnum[] RequiredEnumArray<TEnum>(JsonElement p, string name) where TEnum : struct, Enum
    {
        if (p.ValueKind != JsonValueKind.Object || !p.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException($"Missing {typeof(TEnum).Name} array param '{name}'.");
        var result = value.EnumerateArray()
            .Select(e => Enum.TryParse<TEnum>(e.GetString(), ignoreCase: true, out var parsed)
                ? parsed
                : throw new InvalidDataException($"Invalid {typeof(TEnum).Name} '{e}' in param '{name}'."))
            .ToArray();
        if (result.Length == 0) throw new InvalidDataException($"Param '{name}' must not be empty.");
        return result;
    }

    public static int[] RequiredIntArray(JsonElement p, string name)
    {
        if (p.ValueKind != JsonValueKind.Object || !p.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException($"Missing int array param '{name}'.");
        var result = value.EnumerateArray().Select(e => e.GetInt32()).ToArray();
        if (result.Length == 0) throw new InvalidDataException($"Param '{name}' must not be empty.");
        return result;
    }

    public static TEnum? OptionalEnum<TEnum>(JsonElement p, string name) where TEnum : struct, Enum
    {
        if (p.ValueKind != JsonValueKind.Object || !p.TryGetProperty(name, out var value))
            return null;
        return Enum.TryParse<TEnum>(value.GetString(), ignoreCase: true, out var parsed)
            ? parsed
            : throw new InvalidDataException($"Invalid {typeof(TEnum).Name} '{value}' in param '{name}'.");
    }
}
