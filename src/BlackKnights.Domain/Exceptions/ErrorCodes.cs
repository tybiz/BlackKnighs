namespace BlackKnights.Domain.Exceptions;

public static class ErrorCodes
{
    public const string ValidationFailed = "validation_failed";
    public const string EmailNotConfirmed = "email_not_confirmed";
    public const string NoPendingEmailChange = "no_pending_email_change";
    public const string InvalidVerificationCode = "invalid_verification_code";

    public const string UnknownKnight = "unknown_knight";
    public const string AlreadyQueued = "already_queued";
    public const string AlreadyInMatch = "already_in_match";
    public const string LobbyAlreadyOpen = "lobby_already_open";
    public const string LobbyNotFound = "lobby_not_found";
    public const string CannotJoinOwnLobby = "cannot_join_own_lobby";
    public const string MatchNotFound = "match_not_found";
    public const string NotInMatch = "not_in_match";
    public const string ReplayNotAvailable = "replay_not_available";
}
