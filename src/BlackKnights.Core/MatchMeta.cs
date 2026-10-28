namespace BlackKnights.Core;

/// <summary>How a match was started. Only ranked matches change ratings.</summary>
public enum MatchMode { Ranked, Casual, Private }

/// <summary>A player's result of a finished match.</summary>
public enum MatchOutcome { Win, Loss, Draw }

/// <summary>Rank shown next to a player's rating.</summary>
public enum RankTier { Copper, Bronze, Silver, Iron, Steel, Black }
