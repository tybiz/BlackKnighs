# Architecture

The main design rule: **game logic and presentation are separate layers.** All rules, simulation,
bots, sessions, networking, ranking and persistence live in .NET libraries and the server; the Godot
project only displays state and turns player input into commands. The same logic is reused by every front
end (Godot, console client, tests) without changes.

## Layers

```text
┌──────────────────────────────────────────────────────────────────────────────┐
│ Presentation          black-knights/ (Godot)   ·   console client            │
│                       scenes, nodes, input, animation, art, sound            │
└──────────────────────────────────┬───────────────────────────────────────────┘
                                   │ IGameSession: Send(command) · Update(delta)
                                   │ events: ViewChanged, EventsReceived, Ended…
┌──────────────────────────────────▼───────────────────────────────────────────┐
│ Client logic          BlackKnights.Client                                    │
│                       LocalSession · ReplaySession · OnlineSession           │
│                       ApiClient (REST, tokens) · GameConnection (SignalR)    │
└───────────────┬───────────────────────────────────────┬──────────────────────┘
                │                                       │ HTTP + SignalR
┌───────────────▼──────────────┐   ┌───────────────────▼──────────────────────┐
│ Contracts                    │◄──┤ Server                                   │
│   BlackKnights.Contracts     │   │   Api → Application → Domain             │
│   DTOs, IGameHub, IGameClient│   │        Infrastructure (Postgres, Redis)  │
└───────────────┬──────────────┘   │   runs Core authoritatively online       │
┌───────────────▼──────────────┐   └───────────────────┬──────────────────────┘
│ Game logic                   │◄──────────────────────┘
│   BlackKnights.Core          │
│   rules, simulation, views,  │
│   bots, LocalMatch, replays, │
│   content catalog            │
└──────────────────────────────┘
```

| Layer | Projects | Responsibility | Must not |
|---|---|---|---|
| **Game logic** | `src/BlackKnights.Core` | Rules, deterministic simulation, filtered views, bots, offline matches, replay format, content loading and validation | Reference Godot, ASP.NET, a database, or read files directly |
| **Contracts** | `src/BlackKnights.Contracts` | Data exchanged between server and clients (DTOs), hub interfaces `IGameHub` / `IGameClient` | Contain behaviour |
| **Client logic** | `src/BlackKnights.Client` | Sessions (local, online, replay), REST client with token refresh, SignalR connection, reconnects, threading | Reference Godot or server projects |
| **Server domain** | `src/BlackKnights.Domain` | Entities (user, profile, match record, replay), Glicko-2, rank table | Reference anything but Core |
| **Server application** | `src/BlackKnights.Application` | Use cases (Mediator handlers), match runtime, matchmaking; interfaces for infrastructure | Know about HTTP, SignalR, EF Core or Redis |
| **Server infrastructure** | `src/BlackKnights.Infrastructure` | EF Core/Postgres, Redis, email, JWT, background workers | Contain game rules |
| **Server API** | `src/BlackKnights.Api` | REST endpoints, SignalR hub (implements `IGameHub`), auth, error mapping | Contain game rules |
| **Presentation** | `black-knights/` (Godot), console client | Display views, play animations and sounds, map input to `Command`s | Decide game outcomes, compute damage/totals, validate moves, talk to the network directly |

Dependencies only point inward. Core depends on nothing; Contracts only on Core; the client and the
server never reference each other — they share only Contracts and Core. Because the hub implements
`IGameHub` and the client calls methods by `nameof(IGameHub.X)`, a protocol change that isn't made on
both sides fails to compile.

## The boundary: `IGameSession`

The presentation sees a match only through `IGameSession` (`BlackKnights.Client.Sessions`):

| Member | Meaning |
|---|---|
| `Send(Command)` | Player input: `DrawCommand`, `PlayCommand(cardId)`, `PassCommand`, `UseSkillCommand`, `ForfeitCommand` |
| `Update(TimeSpan delta)` | Called every frame (Godot `_Process`); advances the session and raises its events |
| `View`, `ViewChanged` | The player's filtered `MatchView` — everything the UI may show |
| `EventsReceived` | Round started/resolved, pass, match ended — for animations |
| `CommandRejected` | Why an action was refused (cooldown, hand full…) — for feedback |
| `Ended`, `Result` | Outcome, rating change (ranked) |
| `SecondsUntil(tick)` | Smooth countdowns for the round timer and cooldowns |
| `Players`, `YourIndex` | Names, knights, ratings for the HUD |

| Implementation | Logic runs in | Notes |
|---|---|---|
| `LocalSession` | `LocalMatch` (Core) in the client | Quick play and campaign vs a bot; pausable; its `Log` can be saved as a replay |
| `OnlineSession` | Server (`MatchSession` with Core) | Created by `GameConnection` when a match is found; survives reconnects |
| `ReplaySession` | `Match` (Core), re-simulated from the log | Play/pause, speed, seek, switch perspective; read-only |

So one set of scenes displays all three modes, and switching between them doesn't touch game logic.
Every event is raised inside `Update`, on the caller's thread: network messages arriving on background
threads are queued by the client library, so presentation code never deals with threads.

Because the presentation only gets `MatchView`, it **cannot** compute anything it isn't allowed to know
(the opponent's hand, deck count, cooldowns): hidden information is enforced by Core, not by the UI.

### Online flow (presentation side)

```csharp
var api = new ApiClient(new Uri("https://server"));
await api.LoginAsync(email, password);               // tokens refresh automatically
var connection = new GameConnection(api);
connection.MatchStarted += session => Show(session);  // an OnlineSession, used like any IGameSession
await connection.ConnectAsync();
await connection.JoinQueueAsync(MatchMode.Ranked, "spyglass");

// every frame:
connection.Update();
currentSession?.Update(delta);
```

## Godot project layout

| Folder | Layer | Contents |
|---|---|---|
| `scenes/` | Presentation | Scenes (`.tscn`) with their scripts next to them, grouped by feature (menus, match, online, campaign…). |
| `autoload/` | Presentation / glue | Singletons holding library objects (content, session, API connection) and switching scenes. |
| `scripts/Presentation/` | Presentation | Helpers without a scene, e.g. `AssetPaths` (which art belongs to which content id). |
| `themes/`, `assets/` | Presentation | UI theme, art, fonts, sound. |

Godot code uses the `BlackKnights.Game.*` namespaces; the full scene list is in [godot-scenes.md](godot-scenes.md).

The Godot project has no reference to `src/`: it installs the `BlackKnights.Client` NuGet package (which
brings Core and Contracts) from the local feed `packages/`, built by `scripts/pack-libs.sh` (it writes the
version to build against into `packages/version.props`). It sees only the public API — sessions, views, commands, events,
cards and content definitions. The engine (`Match`, state, effects, bots, RNG, hashing) is `internal` to
Core and visible only to Client, the server projects and the tests (`InternalsVisibleTo`).

Rule of thumb for code review: if a Godot script contains a game rule — a number from the rules, a
damage or total calculation, a check whether a move is legal, an HTTP call — it belongs in a library instead.

## Content as data

Rules, knights, enemies and bots are JSON in `content/`. Core's `ContentCatalog` loads and validates
them:

- game clients: `ContentCatalog.LoadBuiltIn()` — the JSON is embedded in the Core assembly at build time,
  so the Godot project has no content files and re-packing the libraries ships content changes,
- server and tests: plain files through the internal `DirectoryContentSource`.

Balance changes are data changes; the logic doesn't change, and the presentation needs no edits.

## Verification

Each layer is tested without the layers above it:

| Tests | What they cover |
|---|---|
| `tests/BlackKnights.Core.Tests` | Game logic alone: rules, bots, offline matches, determinism, content catalog |
| `tests/BlackKnights.Server.Tests` | Server use cases and match runtime with in-memory fakes |
| `tests/BlackKnights.Client.Tests` | Client logic without Godot or server code: sessions, REST client (fake HTTP), and — against a running stack — two `GameConnection`s playing a match |
| `tests/BlackKnights.Api.IntegrationTests` | The HTTP/SignalR protocol end to end |

The client tests drive sessions exactly like a game loop does (`Update` every frame), which shows the
presentation layer is replaceable: Godot, the console client and the tests are three front ends on the
same logic.
