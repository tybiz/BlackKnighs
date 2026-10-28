# Black Knights – game server

How clients talk to the server. .NET front ends don't need to implement this by hand: `BlackKnights.Client`
(`ApiClient`, `GameConnection`, `OnlineSession`) does it — see [architecture.md](architecture.md). This page
describes the protocol underneath. Auth endpoints are in the
[README](../README.md); game rules in [game-rules.md](game-rules.md).

## Overview

- **REST** for data: content, profiles, match history, live matches, replays.
- **SignalR hub** at `/hubs/game` for everything real-time: queue, private matches, match commands, observing.
- The server is authoritative. Clients send commands; the server stamps each with the tick it arrives in,
  runs the Core simulation and pushes filtered views back. Clients never simulate online matches.
- Live matches are held in memory by the single API instance (a restart ends them without a result).
  The matchmaking queue and private lobbies are in Redis; finished matches, profiles and replays in Postgres.

Inside the server: `MatchRunner` (all live `MatchSession`s, advanced every tick by `MatchLoopWorker`),
`Matchmaker` (pairs the queue every second), `CompleteMatchCommand` (saves the result, replay and ratings).

## Connecting

```text
ws(s)://<host>/hubs/game?access_token=<JWT from /auth/login>
```

With the .NET client: `WithUrl(url, o => o.AccessTokenProvider = ...)` and
`AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))`.
Enums are strings everywhere (`"Ranked"`, `"Diamonds"`, `"Round"`). The access token lives 15 minutes;
reconnect with a fresh one when it expires.

A user may have several connections. When the **last** one closes, the user leaves the queue, their
private lobby closes, and in a match their reconnect budget starts draining.

## Hub methods (client → server)

| Method | Returns | Notes |
|---|---|---|
| `JoinQueue(mode, knightId)` | – | `mode`: `Ranked` or `Casual`. `MatchFound` follows when paired. |
| `LeaveQueue()` | – | |
| `CreatePrivateMatch(knightId)` | invite code | 6 characters (`A–Z`, `2–9`, no `0/O/1/I`), valid 10 minutes. |
| `JoinPrivateMatch(code, knightId)` | match id | Case-insensitive. Both players get `MatchFound`. |
| `CancelPrivateMatch()` | – | |
| `SendCommand(matchId, command)` | – | Runs on the next tick; rejections come back as `CommandRejected`. |
| `Forfeit(matchId)` | – | Same as sending `{"type":"forfeit"}`. |
| `Observe(matchId)` | `ObserverView` | Then `ObserverView`, `MatchEvents`, `MatchEnded` for that match. |
| `StopObserving(matchId)` | – | |

A player is in at most one of: a match, the queue, an open private lobby.

### Commands (Core `Command` JSON)

```json
{ "type": "draw" }
{ "type": "pass" }
{ "type": "forfeit" }
{ "type": "play", "card": 12 }
{ "type": "discard", "card": 3 }
{ "type": "skill", "skillId": "peek" }
{ "type": "skill", "skillId": "merge", "cards": [4, 5] }
```

`card` ids come from your view. Put `type` first: the server accepts any order, but Core's own
deserializer (used in Godot on .NET 8) needs it first.

### Errors

Expected failures throw a `HubException` whose message is `"<code>: <message>"`:

| Code | When |
|---|---|
| `validation_failed` | Bad arguments (e.g. queueing with mode `Private`). |
| `unknown_knight` | No knight with that id. |
| `already_queued` / `already_in_match` / `lobby_already_open` | The player is busy. |
| `lobby_not_found` | Wrong, expired or already used invite code. |
| `cannot_join_own_lobby` | The host used their own code. |
| `match_not_found` | No live match with that id (also after it ended). |
| `not_in_match` | Sending commands to a match you don't play in. |

## Server → client messages

| Method | Payload | When |
|---|---|---|
| `MatchFound` | `{ matchId, mode, yourIndex, players[], startsAtUtc, tickRate }` | Match created, or you reconnected to a running one. |
| `MatchView` | `{ matchId, view: MatchView }` | Something visible to you changed (≤ 20/s). |
| `ObserverView` | `{ matchId, view: ObserverView }` | For observers, same rhythm. |
| `MatchEvents` | `{ matchId, events: MatchEvent[] }` | `roundStarted`, `playerPassed`, `roundResolved`, `matchEnded` (players and observers). |
| `CommandRejected` | `{ matchId, command, reason }` | `reason` is Core's `RejectionReason`. |
| `MatchEnded` | `{ matchId, result, yourIndex, outcome, ratingBefore, ratingAfter, rank }` | Rating fields are null for unrated matches and observers. |

`players[]` entries: `{ index, userId, username, knightId, rating, rank }`.

`MatchView` / `ObserverView` / `MatchEvent` are the Core types (`MatchView.cs`, `MatchEvents.cs`), so a
.NET client can deserialize straight into them.

### Timers

Views carry `tick`, `tickRate`, `phaseEndTick` and the ready ticks of cooldowns. Seconds left are
`(someTick - view.tick) / tickRate`; count them down locally from when the view arrived. Views are only
sent on changes, not every tick. Tick 0 runs at `startsAtUtc` (3 s after `MatchFound`).

## Match lifecycle

1. Queue (or private code) → `MatchFound` for both players. Seats (`yourIndex`) are random.
2. At `startsAtUtc` the first `MatchView` arrives; send commands from then on.
3. **Disconnects:** the match keeps running. Each player has **30 s of reconnect time per match in total**;
   it only drains while all their connections are gone. When it runs out, the server sends a logged
   `forfeit` for them (both at once = draw). Reconnecting sends `MatchFound` + `MatchView` again.
4. The match ends (HP, out of cards, max rounds, forfeit) → `MatchEnded`. The result, replay and ratings
   are saved; the player can queue again right away.

**Observers:** any logged-in user can `Observe` a live match by id. `GET /matches/live` lists ranked and
casual matches (private ones are not listed, but can be observed by id). Observers see only public
information: no hands, and cards revealed by a skill stay private to the player who revealed them.

## REST endpoints

| Endpoint | Auth | Returns |
|---|---|---|
| `GET /content` | – | `{ rules, knights }`, the same JSON as `content/`. |
| `GET /players/me`, `GET /players/{username}` | Bearer | `{ userId, username, rating, rank, rankedWins, rankedLosses, rankedDraws, matchesPlayed }` |
| `GET /matches/me?page=1&pageSize=20` | Bearer | History, newest first, with opponent, outcome, rating change, `replayAvailable`. |
| `GET /matches/live` | Bearer | Live ranked/casual matches. |
| `GET /matches/{id}/replay` | Bearer | Replay JSON; only for the match's players, for 7 days (403 / 404 otherwise). |

## Ranking

- Glicko-2 (Glickman 2012), every ranked match is its own rating period. New players: 1500 / 350 / 0.06.
- Only decided **ranked** matches change ratings. Draws and casual/private matches don't.
- `rating` shown to players is the conservative estimate `round(rating − 2·deviation)`, starting at 800.
- Ranks by that number: **Copper** < 1000 ≤ **Bronze** < 1200 ≤ **Silver** < 1400 ≤ **Iron** < 1600 ≤ **Steel** < 1800 ≤ **Black**.
- Matchmaking pairs by Glicko rating: the accepted difference starts at 100 and grows 10 per second of
  waiting, up to 800. Casual uses the same rating for pairing but never changes it.

## Replays

The replay is Core's match log (`MatchLogSerializer`, format version 1): seed, the ruleset and knight
definitions used, end tick and every command with its tick. It embeds the content, so balance changes
don't break old replays. Play it back with:

```csharp
var log = MatchLogSerializer.Deserialize(bytes);
var match = MatchReplayer.Replay(log, untilTick: t); // or step it yourself for a ReplaySession
```

Replays are kept 7 days (`Game:ReplayRetentionDays`) and deleted hourly afterwards; the match stays in the history.

## Configuration

`Game` section (`appsettings.json`, env `Game__...`):

| Key | Default | |
|---|---|---|
| `ContentPath` | `content` | Relative to the app directory. |
| `StartDelaySeconds` | 3 | `MatchFound` → tick 0. |
| `ReconnectBudgetSeconds` | 30 | Per player per match. |
| `ReplayRetentionDays` | 7 | |
| `LobbyLifetimeMinutes` | 10 | Private match invites. |
| `Matchmaking:BaseRatingWindow` / `WindowGrowthPerSecond` / `MaxRatingWindow` / `IntervalMs` | 100 / 10 / 800 / 1000 | |

`Ranking` section: `Tau` (0.5) and `Tiers` (minimum display rating per rank).
