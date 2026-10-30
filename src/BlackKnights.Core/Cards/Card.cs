using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlackKnights.Core.Cards;

public enum Suit { Clubs, Diamonds, Hearts, Spades }

public enum Rank { Ace = 1, Two, Three, Four, Five, Six, Seven, Eight, Nine, Ten, Jack, Queen, King }

/// <summary>Serialized as a plain number in JSON.</summary>
[JsonConverter(typeof(CardIdJsonConverter))]
public readonly record struct CardId(int Value)
{
    public override string ToString() => $"#{Value}";
}

public sealed class CardIdJsonConverter : JsonConverter<CardId>
{
    public override CardId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new(reader.GetInt32());

    public override void Write(Utf8JsonWriter writer, CardId value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value.Value);
}

/// <summary>
/// Immutable card instance. <see cref="Rank"/> is null for synthesized cards (e.g. merged ones),
/// whose value comes only from <see cref="BaseValues"/>. A merged card carries the suits of all
/// cards it was made from, and each of them applies its suit effect.
/// </summary>
internal sealed class Card
{
    public Card(CardId id, IReadOnlyList<Suit> suits, Rank? rank, IReadOnlyList<int> baseValues)
    {
        if (baseValues.Count == 0)
            throw new ArgumentException("A card needs at least one value.", nameof(baseValues));
        if (suits.Count == 0)
            throw new ArgumentException("A card needs at least one suit.", nameof(suits));
        Id = id;
        Suits = suits;
        Rank = rank;
        BaseValues = baseValues;
    }

    public CardId Id { get; }
    /// <summary>Main suit: the only one for regular cards, the first one for merged cards.</summary>
    public Suit Suit => Suits[0];
    public IReadOnlyList<Suit> Suits { get; }
    public Rank? Rank { get; }
    public IReadOnlyList<int> BaseValues { get; }

    public static IReadOnlyList<int> StandardValues(Rank rank) => rank switch
    {
        Cards.Rank.Ace => [1, 11],
        >= Cards.Rank.Jack => [10],
        _ => [(int)rank],
    };

    public override string ToString() => Rank is { } r ? $"{r} of {Suit} {Id}" : $"[{string.Join('/', BaseValues)}] {string.Join('+', Suits)} {Id}";
}
