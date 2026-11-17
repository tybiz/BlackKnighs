using BlackKnights.Client.Online;
using BlackKnights.Core;
using BlackKnights.Core.Cards;
using BlackKnights.Core.Content;

namespace BlackKnights.Terminal;

/// <summary>Texts shown for library values.</summary>
internal static class Texts
{
    public static string Rejection(RejectionReason reason) => reason switch
    {
        RejectionReason.NotInRound => "Wait for the next round.",
        RejectionReason.AlreadyPassed => "You already passed.",
        RejectionReason.OnGlobalCooldown or RejectionReason.OnCooldown => "On cooldown.",
        RejectionReason.HandFull => "Hand is full.",
        RejectionReason.DeckEmpty => "Deck is empty.",
        RejectionReason.CardNotInHand => "That card is not in your hand.",
        RejectionReason.OpponentPassed => "Opponent has passed.",
        RejectionReason.InvalidTarget => "Pick other cards.",
        RejectionReason.MatchFinished => "The match is over.",
        _ => "You can't do that now."
    };

    public static string Outcome(MatchOutcome? outcome) => outcome switch
    {
        MatchOutcome.Win => "VICTORY",
        MatchOutcome.Loss => "DEFEAT",
        _ => "DRAW"
    };

    public static string EndReason(MatchEndReason reason) => reason switch
    {
        MatchEndReason.Forfeit => "Forfeit",
        MatchEndReason.HpDepleted => "Out of health",
        MatchEndReason.MaxRounds => "Round limit",
        MatchEndReason.OutOfCards => "Out of cards",
        _ => reason.ToString()
    };

    public static string Tier(RankTier? rank) => rank switch
    {
        RankTier.Copper => "Copper",
        RankTier.Bronze => "Bronze",
        RankTier.Silver => "Silver",
        RankTier.Iron => "Iron",
        RankTier.Steel => "Steel",
        RankTier.Black => "Black Knight",
        _ => ""
    };

    public static string Mode(MatchMode mode) => mode switch
    {
        MatchMode.Ranked => "ranked",
        MatchMode.Casual => "casual",
        _ => "private"
    };

    public static string ServerError(Exception error) => error switch
    {
        ApiException api when api.Errors.Count > 0 => string.Join(" ", api.Errors),
        ApiException api => api.Message,
        GameServerException game => game.Message,
        HttpRequestException or TaskCanceledException => "Can't reach the server.",
        _ => error.Message
    };

    public static string Phase(MatchPhase phase) => phase switch
    {
        MatchPhase.Round => "Duel",
        MatchPhase.Intermission => "Intermission",
        _ => "Match over"
    };

    public static char Symbol(Suit suit) => suit switch
    {
        Suit.Clubs => '♣',
        Suit.Diamonds => '♦',
        Suit.Hearts => '♥',
        _ => '♠'
    };

    public static bool IsRed(Suit suit) => suit is Suit.Diamonds or Suit.Hearts;

    public static string RankLabel(Rank? rank) => rank switch
    {
        Core.Cards.Rank.Ace => "A",
        Core.Cards.Rank.Jack => "J",
        Core.Cards.Rank.Queen => "Q",
        Core.Cards.Rank.King => "K",
        { } number => ((int)number).ToString(),
        _ => "+"
    };

    /// <summary>One line about a knight for the selection screens.</summary>
    public static string Describe(KnightDefinition knight)
    {
        var parts = knight.Skills.Select(skill => $"{skill.Name ?? skill.Id}: {SkillEffect(skill.Effect)}")
            .Concat(knight.Passives.Select(passive => PassiveEffect(passive.Effect)))
            .Append($"hand {knight.HandLimit}");
        return string.Join("  ·  ", parts);
    }

    private static string SkillEffect(string effect) => effect switch
    {
        "PeekOpponentTable" => "peeks at the enemy table",
        "MergeCards" => "merges two hand cards",
        _ => effect
    };

    private static string PassiveEffect(string effect) => effect switch
    {
        "AceValues" => "aces count 1/2/10/11",
        "ExtraValue" => "tens and faces also count 9",
        _ => effect
    };
}
