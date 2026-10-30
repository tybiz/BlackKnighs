# Godot scenes

Every scene of the game, what it shows and which library API it uses. Scenes are presentation only:
they read views/DTOs and send commands — all logic comes from `BlackKnights.Client` and Core
(see [architecture.md](architecture.md)).

✱ = needed for the first test build (offline match against a bot), ○ = later.

## Project layout

Every scene has **its own folder** holding the scene, its script and anything only it uses (e.g. a
shader); folders nest by feature. `scripts/` is only for code that isn't attached to a node.

```text
black-knights/
├── autoload/                 singletons registered in Project Settings → Autoload
│   └── app/                  app.tscn + App.cs (later online/, storage/, audio/)
├── scenes/
│   ├── menus/                boot/, main_menu/, settings/, credits/
│   ├── select/               character_select/, opponent_select/
│   ├── match/                match.tscn + Match.cs; match_result/, pause_menu/, replay_controls/
│   │   └── components/       card/, card_drag_preview/, suit_icon/, fan_hand/ (+ pixel_minify.gdshader), table_row/,
│   │                         table_surface/ (+ table_perspective.gdshader), cooldown_tile/, pile/,
│   │                         player_panel/, portrait/, round_timer/
│   ├── online/               login, register, online_lobby, queue_overlay, private_match, history…
│   ├── replays/              local_replays
│   ├── campaign/             campaign_map, dialogue, lore_stop, campaign_ending
│   └── ui/                   confirm_dialog/, loading_overlay/, error_dialog/
├── scripts/                  code without a scene
│   └── Presentation/         presentation helpers (AssetPaths, label formatting, colours)
├── themes/                   theme.tres: buttons with the hard shadow, panels, fonts
└── assets/                   art, fonts, sound (see test-build-art.md)
```

Conventions:

- Scene files `snake_case.tscn`; their C# script next to them, named after the class in `PascalCase.cs`
  (Godot requires file name = class name), e.g. `scenes/match/components/card/card.tscn` + `Card.cs`.
- Namespaces stop at the feature folder: a scene's own folder adds no segment (`Card` is in
  `BlackKnights.Game.Scenes.Match.Components`, not `…Components.Card`).
- Scripts are `public partial class X : <NodeType>` (Godot's source generators need `partial`).
- Namespaces follow the folders under `BlackKnights.Game`: `BlackKnights.Game.Scenes.Match.Components`,
  `BlackKnights.Game.Presentation`… (`BlackKnights.Client` is the library, not the Godot project.)
- A scene script only reads views/DTOs and calls the session; anything that decides game state belongs in
  the libraries.

```csharp
// scenes/match/components/Card.cs — attached to the root of card.tscn
namespace BlackKnights.Game.Scenes.Match.Components;

public partial class Card : Control
{
    [Signal] public delegate void ClickedEventHandler(int cardId);

    public CardView? View { get; private set; }

    /// <summary>Shows a card from the session's view; no game logic, only display.</summary>
    public void Display(CardView view) { /* set textures, rank label, values like "1/11" */ }
}

## Flow

```text
Boot ─► Main menu ─┬─► Quick match ─► Character select ─► Opponent select ─► Match ─► Result
                   ├─► Campaign ─► Character select ─► Campaign map ◄─► Dialogue / Match
                   ├─► Online ─► Login/Register ─► Online lobby ─┬─► Character select ─► Queue ─► Match
                   │                                             ├─► Private match ─► Match
                   │                                             ├─► Live matches ─► Match (observer)
                   │                                             └─► History ─► Match (replay)
                   ├─► Replays (local) ─► Match (replay)
                   ├─► Settings
                   └─► Credits
```

## Autoloads (singletons, not scenes)

Glue only: they hold library objects and switch scenes, no game rules.

| | Autoload | Holds / does | Library API |
|---|---|---|---|
| ✱ | `App` | Loaded content, current session, scene switching (`GoTo(scene, args)`) | `ContentCatalog.LoadBuiltIn()` (content embedded in the library) |
| ○ | `Online` | The API client and hub connection; calls `Connection.Update()` every frame | `ApiClient`, `GameConnection` |
| ○ | `Storage` | Settings, saved refresh token, local replays, campaign progress in `user://` | `MatchLogSerializer` for replays |
| ○ | `Audio` | Music and sound effects, volume buses | – |

## Scenes

### Start and menus — `scenes/menus/`

| | Scene | Shows | Uses |
|---|---|---|---|
| ✱ | `boot.tscn` | Logo, loading; loads content, tries to restore the online login | `ContentCatalog`, `ApiClient.RestoreAsync` |
| ✱ | `main_menu.tscn` | Quick match, Campaign, Online, Replays, Settings, Credits, Quit | – |
| ○ | `settings.tscn` | Window/fullscreen, pixel scale, music/SFX volume, server address | – |
| ○ | `credits.tscn` | Authors, fonts and asset licenses | – |

### Choosing knights — `scenes/select/`

| | Scene | Shows | Uses |
|---|---|---|---|
| ✱ | `character_select.tscn` | The hall with fire; knights as silhouettes, the selected one lit, with name, crest, HP, skills and description. Reused by quick match, campaign and online (returns the chosen knight id). For the test build a simple list is enough. | `ContentCatalog.Knights`, `AssetPaths` |
| ✱ | `opponent_select.tscn` | Bot to play against (every knight bot + goblin) | `ContentCatalog.Bots` |

### The match — `scenes/match/`

One scene for every mode: it takes an `IGameSession` and only listens to its events.

| | Scene | Shows | Uses |
|---|---|---|---|
| ✱ | `match.tscn` | The table: opponent's hand hanging as a small fan from the top, yours fanned at the bottom (cards glide into place, the hovered one lifts); both tables between them tilted in perspective (`table_surface.tscn`: a SubViewport shown through `table_perspective.gdshader`); square portraits (`portrait.tscn`) above both player panels, outside their frames; discard pile at the top of the right column, deck at the bottom; cooldown tiles dropping in on the left, timer, deck, totals and discard pile on the right, ornaments between the columns. Calls `session.Update(delta)` in `_Process`. | `IGameSession` (`LocalSession`, `OnlineSession`, `ReplaySession`) |
| ✱ | `match_result.tscn` (overlay) | Win/loss/draw, end reason, rating before → after and rank (online ranked) | `session.Ended` → `SessionResult` |
| ✱ | `pause_menu.tscn` (overlay) | Local: resume, forfeit, quit. Online: forfeit only (the match doesn't stop). | `LocalSession.IsPaused`, `Send(new ForfeitCommand())` |
| ○ | `replay_controls.tscn` (overlay) | Play/pause, speed, seek bar, whose view (player 1/2) | `ReplaySession.IsPlaying/Speed/Seek/Perspective` |
| ○ | `observer_match.tscn` | Like the match, but both sides public (no hands) | `ObserverSession` (`ObserverView`) |

**Components of the match** — `scenes/match/components/`, reused in the match, replay and observer scenes:

| | Component | Shows | Data |
|---|---|---|---|
| ✱ | `card.tscn` | One card: face (rank, suit, values like `1/11`, decayed value) or back; selected, disabled, revealed states | `CardView` |
| ✱ | `hand.tscn` | Your hand (clickable cards) or the opponent's backs | `SelfView.Hand`, `PublicPlayerView.HandCount` |
| ✱ | `table_row.tscn` | Cards played this round and your total (opponent: backs + cards revealed by Peek) | `SelfView.Table/TableSum`, `PublicPlayerView.TableCount/RevealedTable` |
| ✱ | `pile.tscn` | Deck or discard stack with a count (opponent's deck: no count) | `DeckCount`, `DiscardCount` |
| ✱ | `player_panel.tscn` | Portrait, name, rank, HP bar, "passed" flag, connection status (online) | `SessionPlayer`, `Hp/MaxHp`, `ShowsPassed` |
| ✱ | `round_timer.tscn` | Round time left, intermission countdown | `session.SecondsUntil(view.PhaseEndTick)` |
| ✱ | `action_bar.tscn` | Draw, Play (selected card), Discard, Pass buttons with cooldown radials | `DrawReadyTick`, `PlayReadyTick`, `GlobalReadyTick`… → `Send(...)` |
| ✱ | `cooldown_tile.tscn` | Dark grey tile with an action's name and time left (0.00); drops in when the action is used, leaves when it's ready. Not a button. | `SelfView` ready ticks, `SkillView` |
| ✱ | `round_banner.tscn` | Round start, then totals, damage, overshoot ("bust") at resolution | `RoundStarted`, `RoundResolved` events |
| ✱ | `damage_popup.tscn` | Floating damage number | `RoundResolved.Damage` |
| ✱ | `toast.tscn` | Short message for rejected commands ("On cooldown", "Hand full") | `CommandRejected` |

### Online — `scenes/online/`

| | Scene | Shows | Uses |
|---|---|---|---|
| ○ | `login.tscn` | Email, password; link to register | `ApiClient.LoginAsync` |
| ○ | `register.tscn` | Username, email, password | `ApiClient.RegisterAsync` |
| ○ | `confirm_email.tscn` | 6-digit code from the email | `ApiClient.ConfirmEmailAsync` |
| ○ | `forgot_password.tscn` | Request and enter a reset code | REST `/auth/forgot-password`, `/auth/reset-password` |
| ○ | `online_lobby.tscn` | Your rating, rank emblem and stats; Ranked, Casual, Private, Live, History, Log out | `GetMyProfileAsync`, `GameConnection` |
| ○ | `queue_overlay.tscn` | "Searching…", time waited, Cancel | `JoinQueueAsync`, `LeaveQueueAsync`, `MatchStarted` |
| ○ | `private_match.tscn` | Create (shows the code, waits) or join (enter a code) | `CreatePrivateMatchAsync`, `JoinPrivateMatchAsync`, `CancelPrivateMatchAsync` |
| ○ | `match_found.tscn` (overlay) | Both knights and names, countdown to the start | `OnlineSession.Players`, `StartsAtUtc` |
| ○ | `live_matches.tscn` | Running matches to watch | `GetLiveMatchesAsync`, `ObserveAsync` |
| ○ | `match_history.tscn` | Past matches: opponent, knights, result, rating change, Watch replay | `GetMatchHistoryAsync`, `GetReplayAsync` |
| ○ | `player_profile.tscn` | Another player's rating and stats | `GetPlayerAsync` |

### Replays — `scenes/replays/`

| | Scene | Shows | Uses |
|---|---|---|---|
| ○ | `local_replays.tscn` | Replays saved from offline matches | `ReplaySession.FromJson` (files from `Storage`) |

Online replays open from `match_history.tscn`; both open `match.tscn` with a `ReplaySession`.

### Campaign — `scenes/campaign/` (before release, see [campaign.md](campaign.md))

| | Scene | Shows | Uses |
|---|---|---|---|
| ○ | `campaign_map.tscn` | The journey: tournament → road → Black Castle → dragon; current stop, completed duels | Campaign progress (to be added to the client library) |
| ○ | `dialogue.tscn` (overlay) | Portrait + text box for lore lines before/after duels | Campaign content (`content/campaign/`, to do) |
| ○ | `lore_stop.tscn` | A short illustrated lore page between chapters | Campaign content |
| ○ | `campaign_ending.tscn` | The Black Sword, credits roll | – |

Campaign duels use `match.tscn` with a `LocalSession` (bot + optional rules override).

### Shared UI — `scenes/ui/`

| | Scene | Shows |
|---|---|---|
| ✱ | `button.tscn` / theme | The pixel button with hard shadow (better as a Godot `Theme` resource: `ui/theme.tres`) |
| ✱ | `confirm_dialog.tscn` | "Forfeit the match?" and similar |
| ○ | `loading_overlay.tscn` | Spinner while waiting for the server |
| ○ | `error_dialog.tscn` | Server errors by code (`ApiException.Code`, `GameServerException.Code`) mapped to friendly text |

## Test build in short

`boot` → `main_menu` → `character_select` (simple) → `opponent_select` → `match` (with its components,
result overlay and pause menu). That's enough to play full matches against every bot.
