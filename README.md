# Black Knights

Real-time 1v1 card game based on head-to-head blackjack.

- Architecture (logic vs presentation layers): [docs/architecture.md](docs/architecture.md)
- Game rules: [docs/game-rules.md](docs/game-rules.md)
- Server protocol (SignalR hub, REST, ranking, replays): [docs/server.md](docs/server.md)

## Projects

| Project | Contents |
|---|---|
| `src/BlackKnights.Core` | Game logic: deterministic simulation, bots, offline matches, replays, content catalog (no dependencies, net8.0 + net10.0) |
| `src/BlackKnights.Contracts` | DTOs and hub interfaces shared by server and clients |
| `src/BlackKnights.Client` | Client logic for every front end: local/online/replay sessions, REST client, SignalR connection |
| `src/BlackKnights.Domain` | Entities (`User`, `PlayerProfile`, `MatchRecord`, `MatchReplay`), Glicko-2, rank tiers, `ErrorCodes` |
| `src/BlackKnights.Application` | Mediator commands/queries, validators, interfaces; match runtime (`MatchRunner`, `MatchSession`, `Matchmaker`) |
| `src/BlackKnights.Infrastructure` | EF Core + Npgsql, Redis (tokens, codes, matchmaking queue, private lobbies), JWT, MailKit, match/matchmaking/cleanup workers |
| `src/BlackKnights.Api` | Minimal API endpoints, SignalR game hub, exception middleware, OpenAPI/Scalar |
| `tests/BlackKnights.Core.Tests` | xUnit tests for Core, including replay determinism |
| `tests/BlackKnights.Server.Tests` | Glicko-2, ranks, matchmaking, match sessions and the game flow through the real handlers |
| `tests/BlackKnights.Client.Tests` | Client library: sessions, REST client, online play against a running stack |
| `tests/BlackKnights.Api.IntegrationTests` | SignalR end-to-end tests against a running stack |
| `black-knights/` | Godot project (presentation only); uses the libraries as NuGet packages, not source |
| `scripts/pack-libs.sh` | Packs Core, Contracts and Client into `packages/` for the Godot project |
| `content/` | Rules and knight definitions (JSON) |

## Build the game

The Godot project consumes the libraries from the local feed in `packages/` (git-ignored). Pack them once
after cloning and again after every change in `src/` or `content/` (content is embedded in the packages):

```bash
./scripts/pack-libs.sh
```

## Run the backend

```bash
docker compose up --build
```

Host ports are offset so the stack can run next to other local projects:

| Service | URL / port |
|---|---|
| API | http://localhost:8081 (docs: http://localhost:8081/scalar/v1) |
| Mailpit (sent emails) | http://localhost:8026 |
| Postgres | localhost:5433 |
| Redis | localhost:6380 |

The database is migrated on startup. All secrets in `docker-compose.yml` are dev-only placeholders.

To run the API from the IDE instead, start only the infrastructure (`docker compose up postgres redis mailpit`);
`appsettings.json` already points at the ports above.

## Auth

`/auth`: `register`, `login`, `refresh`, `logout`, `confirm-email`, `resend-confirmation`, `forgot-password`, `reset-password`
`/users/me` (Bearer): `GET`, `PATCH`, `DELETE`, `POST email/confirm`

- Registration emails a 6-digit code; login returns 403 `email_not_confirmed` until `confirm-email`.
- Access token: 15 min (HS256, `sub` = user id). Refresh token: 30 days in Redis, rotated on refresh.

## Tests and migrations

```bash
dotnet test                                   # integration tests are skipped
BK_API_URL=http://localhost:8081 dotnet test  # also runs them against `docker compose up`
./migrate.sh add <Name>                       # needs Postgres and Redis running
```
