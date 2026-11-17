using System.Diagnostics;
using System.Text.Json;
using BlackKnights.Client.Online;
using BlackKnights.Core.Bots;
using BlackKnights.Core.Content;

namespace BlackKnights.Terminal;

/// <summary>
/// Navigation between screens and their keys. Holds library objects only (sessions, content, the API
/// client); the rules live in the libraries and the drawing in <see cref="GameScreen"/>.
/// </summary>
internal sealed partial class GameController : IDisposable
{
    private enum Mode { Splash, Page, Match }

    private const double SplashSeconds = 1.5;

    private readonly ContentCatalog catalog;
    private readonly GameScreen screen;
    private readonly ReplayLibrary replays;
    private readonly UserData data;
    private readonly Stopwatch clock = Stopwatch.StartNew();

    private Mode mode;
    private Page page = null!;
    private Action? pageTick;
    private double splashStarted;
    private Task restoring = Task.CompletedTask;
    private string? knightId;

    public GameController(ContentCatalog catalog, GameScreen screen, ReplayLibrary replays, UserData data)
    {
        this.catalog = catalog;
        this.screen = screen;
        this.replays = replays;
        this.data = data;
        api = CreateApi();
    }

    private double Now => clock.Elapsed.TotalSeconds;

    /// <summary>The logo, while the saved login is restored in the background; then the main menu.</summary>
    public void Start()
    {
        mode = Mode.Splash;
        splashStarted = Now;
        restoring = RestoreLoginAsync();
        Render();
    }

    /// <summary>Called every frame: advances the connection and the match, then redraws what changed.</summary>
    public void Update()
    {
        connection?.Update();
        AdvanceMatch();
        if (mode == Mode.Splash && Now - splashStarted >= SplashSeconds && restoring.IsCompleted) ShowHome();
        pageTick?.Invoke();
        Render();
    }

    private void Render()
    {
        switch (mode)
        {
            case Mode.Splash:
                screen.RenderSplash((Now - splashStarted) / 0.9, data.RefreshToken is null ? "" : "Logging in…");
                break;
            case Mode.Page:
                screen.RenderPage(page);
                break;
            case Mode.Match:
                RenderMatch();
                break;
        }
    }

    public bool Handle(ConsoleKeyInfo key)
    {
        var handled = mode switch
        {
            Mode.Page => HandlePage(key),
            Mode.Match => HandleMatch(key),
            _ => false
        };
        Render();
        return handled;
    }

    private void Show(Page next, Action? tick = null)
    {
        page = next;
        pageTick = tick;
        mode = Mode.Page;
        Render();
    }

    private static ButtonItem Button(string text, Action select, string? description = null) =>
        new(text, select) { Description = description };

    private bool HandlePage(ConsoleKeyInfo key)
    {
        var item = page.Focused;
        switch (key.Key)
        {
            case ConsoleKey.Escape:
                page.Back();
                return true;
            case ConsoleKey.UpArrow:
                MoveFocus(-1);
                return true;
            case ConsoleKey.DownArrow:
                MoveFocus(1);
                return true;
            case ConsoleKey.Tab:
                MoveFocus((key.Modifiers & ConsoleModifiers.Shift) != 0 ? -1 : 1);
                return true;
            case ConsoleKey.LeftArrow or ConsoleKey.RightArrow when item is ChoiceItem choice && choice.Options.Count > 0:
                choice.Index = (choice.Index + (key.Key == ConsoleKey.LeftArrow ? -1 : 1) + choice.Options.Count) % choice.Options.Count;
                choice.Changed?.Invoke(choice.Index);
                return true;
            case ConsoleKey.Enter:
                switch (item)
                {
                    case ButtonItem button: button.Select(); break;
                    case FieldItem { Submit: { } submit }: submit(); break;
                    case FieldItem or ChoiceItem: MoveFocus(1); break;
                }
                return true;
            case ConsoleKey.Backspace when item is FieldItem field:
                if (field.Value.Length > 0) field.Value = field.Value[..^1];
                return true;
        }

        if (item is not FieldItem typed || key.KeyChar < ' ' || typed.Value.Length >= typed.MaxLength) return false;
        typed.Value += key.KeyChar;
        return true;
    }

    private void MoveFocus(int direction)
    {
        if (page.Items.Count == 0) page.Scroll += direction;
        else page.Focus = (page.Focus + direction + page.Items.Count) % page.Items.Count;
    }

    public void ShowHome(string notice = "")
    {
        EndMatch();
        var next = NextLevel();
        Show(new Page
        {
            Title = "Black Knights",
            Banner = true,
            Subtitle = api.IsLoggedIn ? $"Logged in as {username ?? "…"}" : "Playing offline",
            Notice = notice,
            Back = screen.Exit,
            Items =
            [
                Button("Quick match", () => ShowKnights(null), "Pick a knight and an opponent, then duel a bot."),
                Button("Campaign", StartCampaign, next is null
                    ? "Campaign complete. Reset the progress in Options."
                    : $"Level {next.Order}/{catalog.Campaign.Count}: {next.Title}"),
                Button("Online", ShowOnline, "Ranked, casual and private matches against other players."),
                Button("Replays", ShowReplays, "Saved duels to watch."),
                Button("Guide", ShowGuide, "Rules and controls."),
                Button("Options", () => ShowOptions(), "Server address and campaign progress."),
                Button("Quit", screen.Exit)
            ]
        });
    }

    /// <summary>Knight selection for a quick match, or for <paramref name="level"/> of the campaign.</summary>
    private void ShowKnights(CampaignLevelDefinition? level)
    {
        var items = catalog.Knights.Select(knight => Button($"{knight.Name}  ·  {knight.MaxHp} HP", () =>
        {
            knightId = knight.Id;
            if (level is null) ShowBots(knight);
            else ShowLore(level, knight, 0);
        }, Texts.Describe(knight))).ToArray();
        var next = new Page
        {
            Title = "Choose your knight",
            Subtitle = level is null ? "Quick match" : $"Campaign · {level.Title}",
            Items = items,
            Back = () => ShowHome()
        };
        next.Focus = Math.Max(0, catalog.Knights.ToList().FindIndex(knight => knight.Id == knightId));
        Show(next);
    }

    private void ShowBots(KnightDefinition knight) => Show(new Page
    {
        Title = "Choose your opponent",
        Subtitle = $"Your knight: {knight.Name}",
        Items = catalog.Bots.Select(bot => Button(bot.Name, () => StartQuickMatch(knight, bot), DescribeBot(bot))).ToArray(),
        Back = () => ShowKnights(null)
    });

    private string DescribeBot(BotDefinition bot)
    {
        var knight = catalog.CharacterOf(bot);
        return $"{knight.Name}  ·  {knight.MaxHp} HP  ·  {Texts.Describe(knight)}";
    }

    private void ShowReplays()
    {
        try
        {
            var files = replays.List();
            Show(new Page
            {
                Title = "Replays",
                Subtitle = files.Length == 0 ? "" : $"Saved matches: {files.Length}",
                Body = files.Length == 0
                    ? [[new Span("No saved matches yet. Save one with S on the result screen.", Palette.Dim)]]
                    : [],
                Items = files.Select(file => Button(ReplayTitle(file), () => OpenReplay(file))).ToArray(),
                Back = () => ShowHome()
            });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ShowHome($"Can't read the replays: {error.Message}");
        }
    }

    /// <summary>"2026-11-17_18-03-12_…" → "17.11.2026  18:03:12".</summary>
    private static string ReplayTitle(string file)
    {
        var name = Path.GetFileNameWithoutExtension(file);
        return DateTime.TryParseExact(name[..Math.Min(19, name.Length)], "yyyy-MM-dd_HH-mm-ss", null,
            System.Globalization.DateTimeStyles.None, out var date)
            ? $"{date:dd.MM.yyyy  HH:mm:ss}"
            : name;
    }

    private void OpenReplay(string file)
    {
        try
        {
            StartMatch(replays.Open(file), new ReplayView(ShowReplays));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException
            or ArgumentException or InvalidOperationException or NullReferenceException or KeyNotFoundException)
        {
            ShowHome($"Can't open the replay: {error.Message}");
        }
    }

    private void ShowOptions(string notice = "")
    {
        var server = new FieldItem("Server address")
        {
            Value = data.ServerUrl,
            MaxLength = 120,
            Description = "API address, e.g. http://192.168.0.102:8081 (scripts/lan-server.sh prints it)."
        };
        server.Submit = () => SaveServer(page);
        Show(new Page
        {
            Title = "Options",
            Notice = notice,
            Body =
            [
                [new Span("Game data (settings and replays):", Palette.Dim)],
                [new Span(Path.GetDirectoryName(replays.Folder) ?? replays.Folder, Palette.Text)]
            ],
            Items =
            [
                server,
                Button("Save address", () => SaveServer(page)),
                Button("Restore default address", () =>
                {
                    server.Value = UserData.DefaultServerUrl;
                    SaveServer(page);
                }, UserData.DefaultServerUrl),
                Button("Reset campaign progress", ConfirmCampaignReset,
                    $"Levels completed: {data.CompletedLevels.Count}/{catalog.Campaign.Count}"),
                Button("Back", () =>
                {
                    if (SaveServer(page)) ShowHome();
                })
            ],
            Back = () =>
            {
                if (SaveServer(page)) ShowHome();
            }
        });

        bool SaveServer(Page options)
        {
            var url = server.Value.Trim();
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            {
                options.Error = "The address must start with http:// or https://";
                return false;
            }
            options.Error = "";
            if (SetServerUrl(url.TrimEnd('/'))) options.Notice = "Saved. Log in again under Online.";
            return true;
        }
    }

    private void ConfirmCampaignReset() => Show(new Page
    {
        Title = "Reset the campaign?",
        Subtitle = "Completed levels will have to be won again.",
        Items =
        [
            Button("No", () => ShowOptions()),
            Button("Yes, reset", () =>
            {
                data.CompletedLevels.Clear();
                data.Save();
                ShowOptions("Campaign progress reset.");
            })
        ],
        Back = () => ShowOptions()
    });

    private void ShowGuide()
    {
        var body = new List<Span[]>();
        foreach (var (heading, text) in Guide)
        {
            if (body.Count > 0) body.Add([]);
            body.Add([new Span(heading.ToUpperInvariant(), Palette.Gold)]);
            body.AddRange(GameScreen.Wrap(text).Select(line => new[] { new Span(line, Palette.Text) }));
        }
        Show(new Page { Title = "Guide", Subtitle = "Rules and controls", Body = body, Back = () => ShowHome() });
    }

    private static readonly (string Heading, string Text)[] Guide =
    [
        ("Goal", "Get your table total closer to 21 than your opponent without going over. Both players act at the same time; the round ends when its timer runs out or both players pass."),
        ("Card values", "2-10 count their pips, J/Q/K count 10, an ace counts 1 or 11 (whichever helps). Some knights change values. From round 6 every card is worth more each round, so busting gets harder to avoid."),
        ("Actions", "Q draws a card, ←/→ selects a hand card, Enter plays it onto the table, E discards it, R passes, 1-9 use skills. Every action has its own cooldown, shown under your hand. Each round starts with one free card. When the first player passes, the clock speeds up: the time left shrinks to at most 5 seconds."),
        ("Damage", "Both under 21: the lower total takes the difference. Over 21: you take double your overshoot and your opponent takes the difference to you. Both over: each takes their own overshoot."),
        ("Suits", "Every card on your table counts when the round ends, even when you bust.\n♦ +1 armor.  ♣ breaks 2 of the opponent's armor.  ♠ 1 damage to the opponent.  ♥ heals 1 HP.\nArmor absorbs damage first and carries over to the next round."),
        ("Knights", "Spyglass Knight peeks at the opponent's table. Diamond Knight merges two hand cards into one (pick both and confirm each with Enter). Ace Knight has flexible aces and counts tens and faces as 9 or 10."),
        ("Winning", "Bring your opponent to 0 HP. When both decks and hands run out, the higher HP wins. Esc during a match opens the menu, where you can forfeit."),
        ("Game modes", "Quick match: a duel against the bot you pick. Campaign: levels with a story, progress is saved. Online: an account on the server, ranked, casual and private matches with an invite code, a profile with history and replays. Replays: save a match with S on its result screen.")
    ];

    public void Dispose()
    {
        EndMatch();
        if (connection is { } open)
        {
            connection = null;
            try
            {
                open.DisposeAsync().AsTask().Wait(TimeSpan.FromSeconds(1));
            }
            catch (Exception)
            {
                // Closing anyway.
            }
        }
        api.Dispose();
    }
}
