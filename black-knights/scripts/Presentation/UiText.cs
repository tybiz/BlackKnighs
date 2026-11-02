using BlackKnights.Core;
using BlackKnights.Core.Cards;

namespace BlackKnights.Game.Presentation;

/// <summary>Texts shown for library values (later the place for translations).</summary>
public static class UiText
{
    /// <summary>What went wrong talking to the server, for an error label.</summary>
    public static string ServerError(Exception error) => error switch
    {
        Client.Online.ApiException api when api.Errors.Count > 0 => string.Join("\n", api.Errors),
        Client.Online.ApiException api => api.Message,
        Client.Online.GameServerException game => game.Message,
        HttpRequestException or TaskCanceledException => "Can't reach the server",
        _ => error.Message,
    };

    public static string Rank(Rank rank) => rank switch
    {
        Core.Cards.Rank.Ace => "A",
        Core.Cards.Rank.Jack => "J",
        Core.Cards.Rank.Queen => "Q",
        Core.Cards.Rank.King => "K",
        _ => ((int)rank).ToString(),
    };

    /// <summary>Possible values of a card, e.g. "1/11".</summary>
    public static string Values(IReadOnlyList<int> values) => string.Join("/", values);

    public static string Rejection(RejectionReason reason) => reason switch
    {
        RejectionReason.OnCooldown => "On cooldown",
        RejectionReason.OnGlobalCooldown => "Too fast",
        RejectionReason.HandFull => "Hand is full",
        RejectionReason.DeckEmpty => "Deck is empty",
        RejectionReason.CardNotInHand => "Card is not in your hand",
        RejectionReason.AlreadyPassed => "You already passed",
        RejectionReason.NotInRound => "Wait for the next round",
        RejectionReason.MatchFinished => "The match is over",
        RejectionReason.OpponentPassed => "Opponent has passed",
        RejectionReason.InvalidTarget => "Can't use that now",
        RejectionReason.UnknownSkill => "Unknown skill",
        _ => reason.ToString(),
    };

    public static string EndReason(MatchEndReason reason) => reason switch
    {
        MatchEndReason.HpDepleted => "Out of health",
        MatchEndReason.OutOfCards => "Out of cards",
        MatchEndReason.MaxRounds => "Round limit",
        MatchEndReason.Forfeit => "Forfeit",
        _ => reason.ToString(),
    };

    public static string Outcome(MatchOutcome? outcome) => outcome switch
    {
        MatchOutcome.Win => "Victory",
        MatchOutcome.Loss => "Defeat",
        _ => "Draw",
    };
}
