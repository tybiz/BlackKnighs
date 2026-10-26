# Black Knights

Real-time 1v1 card game based on head-to-head blackjack. Game rules: [docs/game-rules.md](docs/game-rules.md).

## Projects

| Project | Contents |
|---|---|
| `src/BlackKnights.Core` | Deterministic game simulation (no dependencies, net8.0 + net10.0 so Godot can use it) |
| `src/BlackKnights.Domain` | Entities (`User`), domain exceptions + `ErrorCodes` |
| `src/BlackKnights.Application` | Mediator commands/queries, FluentValidation validators, interfaces |
| `src/BlackKnights.Infrastructure` | EF Core + Npgsql, Redis (refresh tokens, verification codes), JWT, MailKit |
| `src/BlackKnights.Api` | Minimal API endpoints, exception middleware, OpenAPI/Scalar |
| `tests/BlackKnights.Core.Tests` | xUnit tests for Core, including replay determinism |
| `content/` | Rules and knight definitions (JSON) |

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
dotnet test
./migrate.sh add <Name>   # needs Postgres and Redis running
```
