using BlackKnights.Core.Cards;
using Godot;

namespace BlackKnights.Game.Presentation;

/// <summary>
/// Where the art for content ids lives (see docs/test-build-art.md). Knights, enemies and skills are
/// found by the ids used in <c>content/</c>, so new content only needs files in the right folder.
/// </summary>
public static class AssetPaths
{
	public const string Root = "res://assets";

	public const string CardFront = $"{Root}/cards/card_front.png";
	public const string CardFrontMerged = $"{Root}/cards/card_front_merged.png";
	public const string CardBack = $"{Root}/cards/card_back.png";
	public const string CardSelected = $"{Root}/cards/overlay_selected.png";
	public const string CardRevealed = $"{Root}/cards/overlay_revealed.png";
	public const string CardDisabled = $"{Root}/cards/overlay_disabled.png";

	public const string Table = $"{Root}/table/table.png";
	public const string Deck = $"{Root}/table/deck.png";
	public const string Discard = $"{Root}/table/discard.png";

	public const string UiFont = $"{Root}/fonts/Tiny5/Tiny5-Regular.ttf";
	public const string TitleFont = $"{Root}/fonts/Jacquard_12/Jacquard12-Regular.ttf";

	/// <summary>The knight's own card back, or the default one.</summary>
	public static string CardBackFor(string knightId) => Existing($"{Root}/cards/backs/{knightId}.png") ?? CardBack;

	public static string Suit(Suit suit) => $"{Root}/cards/suits/{suit.ToString().ToLowerInvariant()}.png";

	public static string Portrait(string characterId) => $"{CharacterFolder(characterId)}/portrait.png";

	public static string Crest(string knightId) => $"{Root}/knights/{knightId}/crest.png";

	public static string Skill(string skillId) => $"{Root}/skills/{skillId}.png";

	/// <summary>Passives have no id; their icon is named after the effect, e.g. <c>AceValues</c> → <c>passive_ace_values.png</c>.</summary>
	public static string Passive(string effect) => $"{Root}/skills/passive_{ToSnakeCase(effect)}.png";

	/// <summary>Lore page art named in <c>content/campaign/</c>.</summary>
	public static string CampaignImage(string name) => $"{Root}/campaign/{name}.png";

	public static string ActionIcon(string action) => $"{Root}/ui/icons/{action}.png";

	/// <summary>Enemies live in <c>assets/enemies/</c>, knights in <c>assets/knights/</c>.</summary>
	static string CharacterFolder(string characterId) =>
		DirAccess.DirExistsAbsolute($"{Root}/enemies/{characterId}") ? $"{Root}/enemies/{characterId}" : $"{Root}/knights/{characterId}";

	static string? Existing(string path) => ResourceLoader.Exists(path) ? path : null;

	static string ToSnakeCase(string name) =>
		string.Concat(name.Select((c, i) => char.IsUpper(c) && i > 0 ? $"_{char.ToLowerInvariant(c)}" : char.ToLowerInvariant(c).ToString()));
}
