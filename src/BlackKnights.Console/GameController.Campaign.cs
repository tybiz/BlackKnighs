using BlackKnights.Client.Sessions;
using BlackKnights.Core.Content;

namespace BlackKnights.Terminal;

internal sealed partial class GameController
{
    /// <summary>Stand-in for the level art until the illustrations exist.</summary>
    private static readonly string[] Illustration =
    [
        "        /\\                          |>>>         ",
        "       /  \\        /\\               |            ",
        "  /\\  /    \\      /  \\          _  _|_  _        ",
        " /  \\/      \\    /    \\        |;|_|;|_|;|       ",
        "/    \\   ~~~~\\~~/~~~~~~\\~~~~~~~\\.  .   . /~~~~~~~"
    ];

    /// <summary>The first level not won yet; null when the campaign is done.</summary>
    private CampaignLevelDefinition? NextLevel() =>
        catalog.Campaign.FirstOrDefault(level => !data.CompletedLevels.Contains(level.Id));

    /// <summary>Campaign: the knight is picked first, then the level's lore, then the duel.</summary>
    private void StartCampaign()
    {
        if (NextLevel() is { } level) ShowKnights(level);
        else ShowHome("Campaign complete! Reset the progress in Options.");
    }

    private void ShowLore(CampaignLevelDefinition level, KnightDefinition knight, int index)
    {
        var lore = level.Lore;
        if (lore.Count == 0)
        {
            StartCampaignMatch(level, knight);
            return;
        }

        var current = lore[index];
        var last = index == lore.Count - 1;
        var body = new List<Span[]>();
        body.AddRange(Illustration.Select(line => new[] { new Span(line, Palette.Dim) }));
        body.Add([new Span(current.Image is { } image ? $"[ illustration: {image} ]" : "", Palette.Dim)]);
        body.Add([]);
        body.AddRange(GameScreen.Wrap(current.Text, 60).Select(line => new[] { new Span(line, Palette.Bright) }));

        Show(new Page
        {
            Title = current.Title ?? level.Title,
            Subtitle = string.Join("  ·  ", new[] { level.Chapter, $"Level {level.Order}", lore.Count > 1 ? $"page {index + 1}/{lore.Count}" : null }
                .Where(part => !string.IsNullOrEmpty(part))),
            CenterBody = true,
            Body = body,
            Items =
            [
                Button(last ? "Fight!" : "Continue", () =>
                {
                    if (last) StartCampaignMatch(level, knight);
                    else ShowLore(level, knight, index + 1);
                }, last ? $"Opponent: {catalog.Bot(level.Opponent).Name}" : null),
                Button("Back", Previous)
            ],
            Back = Previous
        });

        void Previous()
        {
            if (index > 0) ShowLore(level, knight, index - 1);
            else ShowKnights(level);
        }
    }

    private void StartCampaignMatch(CampaignLevelDefinition level, KnightDefinition knight) =>
        StartMatch(new LocalSession(catalog, knight.Id, level.Opponent, PlayerName), new CampaignMatch(level, knight));
}
