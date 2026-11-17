using BlackKnights.Client.Online;
using BlackKnights.Client.Sessions;
using BlackKnights.Contracts;
using BlackKnights.Core;
using Terminal.Gui;

namespace BlackKnights.Terminal;

internal sealed partial class GameController
{
    private enum Waiting { Queue, Private }

    private ApiClient api;
    private GameConnection? connection;
    private Task? connecting;
    private string? username;
    private string? pendingEmail;
    private bool busy;

    private ApiClient CreateApi()
    {
        var client = new ApiClient(Uri.TryCreate(data.ServerUrl, UriKind.Absolute, out var uri) ? uri : new Uri(UserData.DefaultServerUrl));
        client.TokensChanged += tokens =>
        {
            data.RefreshToken = tokens?.RefreshToken;
            data.Save();
        };
        return client;
    }

    /// <summary>Logs in with the token saved last time; stays offline if it's gone or the server is down.</summary>
    private async Task RestoreLoginAsync()
    {
        if (data.RefreshToken is not { } token || api.IsLoggedIn) return;
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(4));
            await api.RestoreAsync(token, timeout.Token);
            await LoadUsernameAsync();
        }
        catch (Exception)
        {
            // Offline or the token expired: play offline, log in again from the menu.
        }
    }

    private async Task LoadUsernameAsync()
    {
        try
        {
            username = (await api.GetMyProfileAsync()).Username;
        }
        catch (Exception)
        {
            // The name only decorates the menu; the profile screen shows errors.
        }
    }

    /// <returns>True when the address changed; the login there starts fresh.</returns>
    private bool SetServerUrl(string url)
    {
        if (url == data.ServerUrl) return false;
        _ = DisconnectAsync();
        data.ServerUrl = url;
        data.RefreshToken = null;
        data.Save();
        api.Dispose();
        api = CreateApi();
        username = null;
        return true;
    }

    private Task ConnectAsync()
    {
        if (connection is null)
        {
            connection = new GameConnection(api);
            connection.MatchStarted += found => StartMatch(found, new OnlineMatch());
        }
        if (connection.Status != ConnectionStatus.Disconnected) return connecting ?? Task.CompletedTask;
        return connecting = connection.ConnectAsync();
    }

    private async Task DisconnectAsync()
    {
        if (connection is not { } open) return;
        connection = null;
        connecting = null;
        try
        {
            await open.DisposeAsync();
        }
        catch (Exception)
        {
            // Already gone.
        }
    }

    private void ShowOnline()
    {
        if (api.IsLoggedIn) ShowLobby();
        else ShowLogin();
    }

    /// <summary>Runs a server call for a form: one at a time, errors shown on <paramref name="form"/>.</summary>
    private async void Run(Page form, string working, Func<Task> call)
    {
        if (busy) return;
        busy = true;
        form.Error = "";
        form.Notice = working;
        try
        {
            await call();
            form.Notice = "";
        }
        catch (Exception error)
        {
            form.Notice = "";
            form.Error = Texts.ServerError(error);
        }
        finally
        {
            busy = false;
        }
    }

    private void ShowLogin()
    {
        var email = new FieldItem("Email") { Value = pendingEmail ?? "" };
        var password = new FieldItem("Password") { Secret = true };
        var form = new Page
        {
            Title = "Log in",
            Subtitle = $"Server: {data.ServerUrl}",
            Back = () => ShowHome()
        };
        form.Items =
        [
            email,
            password,
            Button("Log in", LogIn),
            Button("Create account", ShowRegister, "You confirm a new account with an emailed code."),
            Button("Back", () => ShowHome())
        ];
        password.Submit = LogIn;
        form.FocusOn(email.Value.Length > 0 ? password : email);
        Show(form);

        void LogIn() => Run(form, "Logging in…", async () =>
        {
            try
            {
                await api.LoginAsync(email.Value.Trim(), password.Value);
            }
            catch (ApiException error) when (error.Code == "email_not_confirmed")
            {
                pendingEmail = email.Value.Trim();
                ShowConfirm();
                return;
            }
            await LoadUsernameAsync();
            ShowLobby();
        });
    }

    private void ShowRegister()
    {
        var name = new FieldItem("Username") { MaxLength = 24 };
        var email = new FieldItem("Email");
        var password = new FieldItem("Password") { Secret = true, Description = "At least 8 characters with upper and lower case letters and a digit." };
        var repeat = new FieldItem("Repeat password") { Secret = true };
        var form = new Page
        {
            Title = "New account",
            Subtitle = $"Server: {data.ServerUrl}",
            Back = ShowLogin
        };
        form.Items = [name, email, password, repeat, Button("Create account", Create), Button("Back", ShowLogin)];
        repeat.Submit = Create;
        Show(form);

        void Create()
        {
            if (password.Value != repeat.Value)
            {
                form.Error = "Passwords don't match.";
                return;
            }
            Run(form, "Creating the account…", async () =>
            {
                await api.RegisterAsync(name.Value.Trim(), email.Value.Trim(), password.Value);
                pendingEmail = email.Value.Trim();
                ShowConfirm();
            });
        }
    }

    private void ShowConfirm()
    {
        var email = new FieldItem("Email") { Value = pendingEmail ?? "" };
        var code = new FieldItem("Emailed code") { MaxLength = 6 };
        var form = new Page
        {
            Title = "Confirm your email",
            Subtitle = "We sent a 6-digit code to your address.",
            Body =
            [
                [new Span("On a local server the codes are in Mailpit: http://localhost:8026", Palette.Dim)]
            ],
            Back = ShowLogin
        };
        form.Items = [email, code, Button("Confirm", Confirm), Button("Back", ShowLogin)];
        code.Submit = Confirm;
        form.FocusOn(email.Value.Length > 0 ? code : email);
        Show(form);

        void Confirm() => Run(form, "Confirming…", async () =>
        {
            await api.ConfirmEmailAsync(email.Value.Trim(), code.Value.Trim());
            pendingEmail = null;
            await LoadUsernameAsync();
            ShowLobby();
        });
    }

    private string LobbyKnightId => knightId ?? catalog.Knights[0].Id;

    private void ShowLobby()
    {
        if (!api.IsLoggedIn)
        {
            ShowLogin();
            return;
        }
        EndMatch();

        var knights = catalog.Knights;
        var knight = new ChoiceItem("Knight", knights.Select(k => $"{k.Name} · {k.MaxHp} HP").ToArray())
        {
            Index = Math.Max(0, knights.ToList().FindIndex(k => k.Id == knightId)),
            Changed = index => knightId = knights[index].Id,
            Description = "Change it with ←/→."
        };
        knightId = knights[knight.Index].Id;
        var code = new FieldItem("Invite code") { MaxLength = 12 };
        var lobby = new Page
        {
            Title = "Online",
            Subtitle = $"Player: {username ?? "…"}",
            Back = () => ShowHome()
        };
        lobby.Items =
        [
            knight,
            Button("Ranked match", () => Queue(MatchMode.Ranked), "Changes your rating. Opponents of a similar level."),
            Button("Casual match", () => Queue(MatchMode.Casual), "Doesn't change your rating."),
            Button("Create private match", CreatePrivate, "You get a code to give to a friend."),
            code,
            Button("Join with code", JoinPrivate),
            Button("Profile and history", ShowProfile, "Rank, record and match replays from the server."),
            Button("Back", () => ShowHome())
        ];
        code.Submit = JoinPrivate;
        Show(lobby, () => lobby.Body = [ConnectionLine()]);
        Connect();

        async void Connect()
        {
            try
            {
                await ConnectAsync();
            }
            catch (Exception error)
            {
                lobby.Error = Texts.ServerError(error);
            }
        }

        void Queue(MatchMode matchMode) => Run(lobby, "", async () =>
        {
            await ConnectAsync();
            await connection!.JoinQueueAsync(matchMode, LobbyKnightId);
            ShowWaiting(Waiting.Queue, Texts.Mode(matchMode), null);
        });

        void CreatePrivate() => Run(lobby, "", async () =>
        {
            await ConnectAsync();
            var invite = await connection!.CreatePrivateMatchAsync(LobbyKnightId);
            var copied = Clipboard.TrySetClipboardData(invite);
            ShowWaiting(Waiting.Private, Texts.Mode(MatchMode.Private), (invite, copied));
        });

        void JoinPrivate()
        {
            if (code.Value.Trim().Length == 0)
            {
                lobby.Error = "Enter the invite code.";
                lobby.FocusOn(code);
                return;
            }
            Run(lobby, "Joining…", async () =>
            {
                await ConnectAsync();
                await connection!.JoinPrivateMatchAsync(code.Value.Trim(), LobbyKnightId);
            });
        }
    }

    private Span[] ConnectionLine()
    {
        var server = data.ServerUrl;
        return connection?.Status switch
        {
            ConnectionStatus.Connected => [new("● ", Palette.Green), new($"Connected to {server}", Palette.Text)],
            ConnectionStatus.Connecting => [new("○ ", Palette.Gold), new($"Connecting to {server}…", Palette.Text)],
            ConnectionStatus.Reconnecting => [new("○ ", Palette.Gold), new("Connection lost, reconnecting…", Palette.Text)],
            _ => [new("✕ ", Palette.Red), new($"Not connected to {server}", Palette.Text)]
        };
    }

    /// <summary>Waiting for an opponent; the match screen opens when the server starts the match.</summary>
    private void ShowWaiting(Waiting waiting, string modeName, (string Code, bool Copied)? invite)
    {
        var started = Now;
        var wait = new Page
        {
            Title = waiting == Waiting.Queue ? "Finding an opponent" : "Private match",
            Subtitle = $"{modeName} match",
            CenterBody = true,
            Items = [Button("Cancel", Cancel)],
            Back = Cancel
        };
        Show(wait, () =>
        {
            var seconds = (int)(Now - started);
            // A card sliding back and forth along the bar while waiting.
            const int track = 24;
            var step = (int)((Now - started) * 8) % (2 * track - 2);
            var at = step < track ? step : 2 * track - 2 - step;
            Span[] bar = [new("[", Palette.Dim), new(new string('·', at), Palette.Dim), new("♠", Palette.Gold),
                new(new string('·', track - 1 - at), Palette.Dim), new("]", Palette.Dim)];
            wait.Body = invite is { } shown
                ?
                [
                    [new Span("Invite code", Palette.Dim)],
                    [new Span(shown.Code, Palette.Gold)],
                    [new Span(shown.Copied ? "Copied to the clipboard. Your opponent joins with it in their lobby." : "Your opponent joins with this code in their lobby.", Palette.Dim)],
                    [],
                    bar
                ]
                :
                [
                    bar,
                    [],
                    [new Span($"Waiting {seconds / 60}:{seconds % 60:00}", Palette.Bright)],
                    [new Span("The match starts as soon as an opponent is found.", Palette.Dim)]
                ];
        });

        async void Cancel()
        {
            ShowLobby();
            if (connection is not { } open) return;
            try
            {
                if (waiting == Waiting.Queue) await open.LeaveQueueAsync();
                else await open.CancelPrivateMatchAsync();
            }
            catch (Exception)
            {
                // Nothing to cancel any more (e.g. the match just started).
            }
        }
    }

    private void ShowProfile()
    {
        var profile = new Page
        {
            Title = "Profile",
            Subtitle = username ?? "",
            Body = [[new Span("Loading…", Palette.Dim)]],
            Back = ShowLobby
        };
        profile.Items = [Button("Log out", LogOut), Button("Back", ShowLobby)];
        Show(profile);
        Run(profile, "", async () =>
        {
            var me = await api.GetMyProfileAsync();
            var history = await api.GetMatchHistoryAsync(pageSize: 20);
            username = me.Username;
            profile.Subtitle = me.Username;
            profile.Body =
            [
                [new("Rank     ", Palette.Dim), new($"{Texts.Tier(me.Rank)}  ·  {me.Rating}", Palette.Gold)],
                [new("Ranked   ", Palette.Dim), new($"wins {me.RankedWins}  ·  losses {me.RankedLosses}  ·  draws {me.RankedDraws}", Palette.Bright)],
                [new("Matches  ", Palette.Dim), new($"{me.MatchesPlayed}", Palette.Bright)],
                [],
                [new(history.Count == 0 ? "No matches played yet." : "RECENT MATCHES  (Enter: replay)", Palette.Gold)]
            ];
            profile.Items = [.. history.Select(HistoryItem), Button("Log out", LogOut), Button("Back", ShowLobby)];
        });

        void LogOut() => Run(profile, "Logging out…", async () =>
        {
            await DisconnectAsync();
            try
            {
                await api.LogoutAsync();
            }
            catch (Exception)
            {
                // The server forgets the token on its own; locally we're logged out either way.
            }
            username = null;
            ShowHome("Logged out.");
        });

        ButtonItem HistoryItem(MatchHistoryEntry entry)
        {
            var outcome = entry.Outcome switch
            {
                MatchOutcome.Win => "Win",
                MatchOutcome.Loss => "Loss",
                _ => "Draw"
            };
            var change = entry.RatingAfter - entry.RatingBefore is { } c ? (c >= 0 ? $"+{c}" : $"{c}") : "";
            string Knight(string id) => catalog.FindKnight(id)?.Name ?? id;
            return Button($"{outcome,-8} vs {entry.OpponentUsername ?? "?",-16} {change,5}", () => OpenServerReplay(profile, entry),
                $"{entry.EndedAtUtc.ToLocalTime():dd.MM HH:mm} · {Texts.Mode(entry.Mode)} · {Knight(entry.YourKnightId)} vs {Knight(entry.OpponentKnightId)} · {entry.Rounds} rounds");
        }
    }

    private void OpenServerReplay(Page profile, MatchHistoryEntry entry)
    {
        if (!entry.ReplayAvailable)
        {
            profile.Error = "No replay for this match.";
            return;
        }
        Run(profile, "Downloading the replay…", async () =>
            StartMatch(ReplaySession.FromJson(await api.GetReplayAsync(entry.MatchId)), new ReplayView(ShowProfile)));
    }
}
