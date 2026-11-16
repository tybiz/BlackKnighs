using System.Diagnostics;
using System.Text.Json;
using BlackKnights.Client.Sessions;
using BlackKnights.Core;
using BlackKnights.Core.Cards;
using BlackKnights.Core.Content;

namespace BlackKnights.Terminal;

internal sealed class GameController(ContentCatalog catalog, GameScreen screen, ReplayLibrary replays) : IDisposable
{
    private sealed record MenuItem(string Title, Action Select);
    private sealed record CardAction(string Title, int Count, Func<IReadOnlyList<CardId>, Command> Create);

    private readonly List<CardId> targets = [];
    private IReadOnlyList<MenuItem> menu = [];
    private Action? goBack;
    private IGameSession? session;
    private CardAction? pending;
    private CardId? selectedCard;
    private string message = "";
    private string roundResult = "";
    private string menuTitle = "";
    private string menuDetails = "";
    private int menuIndex;
    private long lastUpdate;

    public void ShowHome(string notice = "")
    {
        Dispose();
        ShowMenu("Black Knights", [
            new("Pojedynek z botem", ShowKnights),
            new("Powtórki", ShowReplays),
            new("Sterowanie i zasady", ShowHelp),
            new("Wyjdź", screen.Exit)
        ], screen.Exit, notice);
    }

    private void ShowKnights() => ShowMenu("Wybierz rycerza",
        catalog.Knights.Select(knight => new MenuItem(
            $"{knight.Name}  |  HP {knight.MaxHp}  |  {string.Join(", ", knight.Skills.Select(skill => skill.Name ?? skill.Id))}",
            () => ShowBots(knight))).ToArray(), () => ShowHome());

    private void ShowBots(KnightDefinition knight) => ShowMenu("Wybierz przeciwnika",
        catalog.Bots.Select(bot => new MenuItem(bot.Name,
            () => Start(new LocalSession(catalog, knight.Id, bot.Id, knight.Name)))).ToArray(),
        ShowKnights, $"Twój rycerz: {knight.Name}");

    private void ShowHelp() => ShowMenu("Sterowanie i zasady", [new("Wróć", () => ShowHome())], () => ShowHome(),
        """
        Ułóż na stole sumę możliwie bliską celowi rundy. Przekroczenie celu kosztuje HP.
        Runda kończy się po upływie czasu lub gdy obie strony spasują.
        ♦ daje pancerz, ♣ rozbija pancerz wroga, ♥ leczy, ♠ zadaje obrażenia.
        ←/→ wybiera kartę, Enter zagrywa ją na stół, E odrzuca, Q dobiera, R pasuje.
        1–9 to umiejętności. Gdy umiejętność wymaga kart, wybierz je i zatwierdź Enterem.
        Esc otwiera pauzę lub anuluje wybór. Po meczu S zapisuje powtórkę.
        """);

    private void ShowReplays()
    {
        try
        {
            var files = replays.List();
            var items = files.Select(file => new MenuItem(Path.GetFileNameWithoutExtension(file)[..Math.Min(19,
                Path.GetFileNameWithoutExtension(file).Length)], () => OpenReplay(file))).ToArray();
            ShowMenu("Powtórki", items, () => ShowHome(), files.Length == 0 ? "Brak zapisanych meczów. Zapisz mecz klawiszem S na ekranie wyniku." : "");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ShowHome($"Błąd odczytu powtórek: {error.Message}");
        }
    }

    private void OpenReplay(string file)
    {
        try
        {
            Start(replays.Open(file));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException
            or ArgumentException or InvalidOperationException or NullReferenceException or KeyNotFoundException)
        {
            ShowHome($"Błąd otwierania powtórki: {error.Message}");
        }
    }

    private void ShowMenu(string title, IReadOnlyList<MenuItem> choices, Action back, string details = "")
    {
        menuTitle = title;
        menuDetails = details;
        menu = choices;
        goBack = back;
        menuIndex = 0;
        screen.Reset();
        RenderMenu();
    }

    private void RenderMenu() => screen.RenderMenu(menuTitle, menuDetails, menu.Select(item => item.Title).ToArray(), menuIndex);

    private void Start(IGameSession next)
    {
        session = next;
        goBack = null;
        selectedCard = null;
        pending = null;
        targets.Clear();
        message = "";
        roundResult = "";
        session.CommandRejected += (_, reason) => message = GameScreen.Rejection(reason);
        session.EventsReceived += events =>
        {
            foreach (var resolved in events.OfType<RoundResolved>())
            {
                roundResult = $"Runda {resolved.Round}  |  sumy {resolved.Sums[0]} : {resolved.Sums[1]}  |  obrażenia {resolved.Damage[0]} : {resolved.Damage[1]}";
            }
        };
        screen.Reset();
        lastUpdate = Stopwatch.GetTimestamp();
        session.Update(TimeSpan.Zero);
        RenderMatch();
    }

    public void Update()
    {
        if (session is null || goBack is not null) return;
        var now = Stopwatch.GetTimestamp();
        session.Update(Stopwatch.GetElapsedTime(lastUpdate, now));
        lastUpdate = now;
        RenderMatch();
    }

    public bool Handle(ConsoleKey key)
    {
        if (goBack is { } back)
        {
            if (key == ConsoleKey.Escape) back();
            else if (menu.Count > 0)
            {
                switch (key)
                {
                    case ConsoleKey.UpArrow: menuIndex = (menuIndex + menu.Count - 1) % menu.Count; RenderMenu(); break;
                    case ConsoleKey.DownArrow: menuIndex = (menuIndex + 1) % menu.Count; RenderMenu(); break;
                    case ConsoleKey.Enter: menu[menuIndex].Select(); break;
                    default: return false;
                }
            }
            return true;
        }

        if (session is ReplaySession replay)
        {
            switch (key)
            {
                case ConsoleKey.Escape: Dispose(); ShowReplays(); return true;
                case ConsoleKey.Spacebar: replay.IsPlaying = !replay.IsPlaying; break;
                case ConsoleKey.LeftArrow: Seek(replay, -5 * replay.TickRate); break;
                case ConsoleKey.RightArrow: Seek(replay, 5 * replay.TickRate); break;
                case ConsoleKey.P: replay.Perspective = 1 - replay.Perspective; break;
                case ConsoleKey.R: Seek(replay, -replay.Tick); replay.IsPlaying = true; break;
                default: return false;
            }
        }
        else if (session is LocalSession local)
        {
            if (local.IsFinished)
            {
                if (key is ConsoleKey.Escape or ConsoleKey.Enter) { ShowHome(); return true; }
                if (key != ConsoleKey.S) return false;
                SaveReplay(local);
            }
            else if (!HandleMatch(key, local)) return false;
        }

        RenderMatch();
        return true;
    }

    private void Seek(ReplaySession replay, int ticks)
    {
        replay.Seek(replay.Tick + ticks);
        roundResult = "";
    }

    private bool HandleMatch(ConsoleKey key, LocalSession local)
    {
        if (key == ConsoleKey.Escape)
        {
            if (pending is not null) CancelSelection();
            else Pause(local);
            return true;
        }

        if (local.View is not { } view) return false;
        var hand = view.You.Hand;
        switch (key)
        {
            case ConsoleKey.LeftArrow: MoveSelection(hand, -1); break;
            case ConsoleKey.RightArrow: MoveSelection(hand, 1); break;
            case ConsoleKey.Enter:
                if (pending is not null) PickTarget(local);
                else if (selectedCard is { } play) local.Send(new PlayCommand(play));
                break;
            case ConsoleKey.E:
                CancelSelection();
                if (selectedCard is { } discard) local.Send(new DiscardCommand(discard));
                break;
            case ConsoleKey.Q: CancelSelection(); local.Send(new DrawCommand()); break;
            case ConsoleKey.R: CancelSelection(); local.Send(new PassCommand()); break;
            case >= ConsoleKey.D1 and <= ConsoleKey.D9:
                var index = (int)key - (int)ConsoleKey.D1;
                if (index >= view.You.Skills.Count) return false;
                UseSkill(local, view.You.Skills[index]);
                break;
            default: return false;
        }
        return true;
    }

    private void UseSkill(LocalSession local, SkillView skill)
    {
        CancelSelection();
        if (skill.CardTargets == 0) local.Send(new UseSkillCommand(skill.Id));
        else pending = new(skill.Name ?? skill.Id, skill.CardTargets, cards => new UseSkillCommand(skill.Id, cards));
    }

    private void PickTarget(LocalSession local)
    {
        if (pending is not { } action || selectedCard is not { } card || targets.Contains(card)) return;
        targets.Add(card);
        if (targets.Count < action.Count) return;
        local.Send(action.Create(targets.ToArray()));
        CancelSelection();
    }

    private void CancelSelection()
    {
        pending = null;
        targets.Clear();
        message = "";
    }

    private void MoveSelection(IReadOnlyList<CardView> hand, int direction)
    {
        if (hand.Count == 0) return;
        var index = Array.FindIndex(hand.ToArray(), card => card.Id == selectedCard);
        selectedCard = hand[(index + direction + hand.Count) % hand.Count].Id;
    }

    private void Pause(LocalSession local)
    {
        local.IsPaused = true;
        void Resume()
        {
            goBack = null;
            local.IsPaused = false;
            lastUpdate = Stopwatch.GetTimestamp();
            screen.Reset();
            RenderMatch();
        }
        ShowMenu("Pauza", [
            new("Wznów", Resume),
            new("Poddaj pojedynek", () => { Resume(); local.Send(new ForfeitCommand()); })
        ], Resume);
    }

    private void SaveReplay(LocalSession local)
    {
        try
        {
            var file = replays.Save(local.Log);
            message = $"Zapisano powtórkę: {Path.GetFileName(file)[..19]}";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            message = $"Błąd zapisu: {error.Message}";
        }
    }

    private void RenderMatch()
    {
        if (session?.View is not { } view || goBack is not null) return;
        var hand = view.You.Hand;
        if (!hand.Any(card => card.Id == selectedCard))
            selectedCard = hand.FirstOrDefault()?.Id;
        targets.RemoveAll(id => !hand.Any(card => card.Id == id));
        var prompt = pending is { } action
            ? $"{action.Title}: wybierz karty ({targets.Count}/{action.Count}), Enter zatwierdza, Esc anuluje."
            : "";
        screen.RenderMatch(session, view, selectedCard, targets, roundResult, prompt, message);
    }

    public void Dispose()
    {
        session?.Dispose();
        session = null;
    }
}

