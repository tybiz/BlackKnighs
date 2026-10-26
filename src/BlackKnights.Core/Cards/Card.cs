namespace BlackKnights.Core.Cards;

public enum Suit { Clubs, Diamonds, Hearts, Spades }

public enum Rank { Ace = 1, Two, Three, Four, Five, Six, Seven, Eight, Nine, Ten, Jack, Queen, King }

public readonly record struct CardId(int Value)
{
    public override string ToString() => $"#{Value}";
}

/// <summary>
/// Immutable card instance. <see cref="Rank"/> is null for synthesized cards (e.g. merged ones),
/// whose value comes only from <see cref="BaseValues"/>.
/// </summary>
public sealed class Card
{
    public Card(CardId id, Suit suit, Rank? rank, IReadOnlyList<int> baseValues)
    {
        if (baseValues.Count == 0)
            throw new ArgumentException("A card needs at least one value.", nameof(baseValues));
        Id = id;
        Suit = suit;
        Rank = rank;
        BaseValues = baseValues;
    }

    public CardId Id { get; }
    public Suit Suit { get; }
    public Rank? Rank { get; }
    public IReadOnlyList<int> BaseValues { get; }

    public static IReadOnlyList<int> StandardValues(Rank rank) => rank switch
    {
        Cards.Rank.Ace => [1, 11],
        >= Cards.Rank.Jack => [10],
        _ => [(int)rank],
    };

    public override string ToString() => Rank is { } r ? $"{r} of {Suit} {Id}" : $"[{string.Join('/', BaseValues)}] {Suit} {Id}";
}
