# Next Level

A personal "life RPG": complete real-life quests, earn XP, level up four stats and keep a daily streak.

Built with **ASP.NET Core 10 (controllers) + EF Core + SQLite** and **Angular 21**.

## Why a backend: the server is the source of truth

Habit apps often lose streaks or double-count progress because the device decides what happened. Here the API decides:

- **Durable:** every completion is a row in the database, timestamped in UTC.
- **Idempotent:** completing a quest twice on the same day returns the existing completion (HTTP 200 instead of 201) and never awards XP twice. A unique index on `(QuestId, LocalDate)` enforces this even for two parallel requests.
- **Time-zone aware:** "today" is computed on the server in the player's own time zone (default `Asia/Kolkata`), so a quest done at 00:30 counts for the right day.
- **Derived, not stored:** level, stats and streak are calculated from completions, so they can never drift out of sync.
- **Progress never disappears:** missing a day resets the streak and shows a penalty banner, but XP is never deducted.

## Run it

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download) and Node 24 LTS.

```bash
# one-time: a signing key for login tokens (stored outside the repo)
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project backend/NextLevel.Api

# everything on one port: http://localhost:5215
./scripts/start.sh
```

**For development** (hot reload), use two terminals instead:

```bash
dotnet run --project backend/NextLevel.Api        # API + Swagger UI at http://localhost:5215/swagger
cd frontend/next-level && npm install && npm start  # web at http://localhost:4200 (proxies /api to the API)
```

**Demo data:** `dotnet run --project backend/NextLevel.Api -- --Seed:DemoData=true` creates `demo@nextlevel.dev` / `Demo1234!` with 30 days of history.

**Tests:**

```bash
dotnet test backend/NextLevel.slnx                          # 57 tests: unit, service (real SQLite), HTTP integration
cd frontend/next-level && npx ng test --watch=false        # 21 tests (Vitest)
```

## Architecture

```mermaid
flowchart LR
  subgraph Browser
    A[Angular 21 app<br/>signals, standalone components]
  end
  subgraph API[ASP.NET Core 10 API]
    M[Middleware<br/>errors, CORS, rate limit, JWT auth]
    C[Controllers<br/>thin: HTTP in, status codes out]
    S[Services<br/>quests, completions, history, insights]
    G[Game rules<br/>pure functions: level, streak, clock]
    I[IQuestSuggester<br/>rule-based today, ML later]
  end
  D[(SQLite<br/>EF Core migrations)]
  A -- "JSON + Bearer token" --> M --> C --> S
  S --> G
  S --> I
  S --> D
```

```
backend/
  NextLevel.Api/
    Controllers/   Auth, Me, Quests, History, Insights, Health
    Services/      business logic; Insights/ holds the AI bridge (IQuestSuggester)
    Game/          LevelCalculator, StreakCalculator, PlayerClock (pure, unit-tested)
    Data/          AppDbContext, migrations, demo seeder
    Dtos/          request/response records (entities are never returned)
    Auth/          JWT options and token service
  NextLevel.Api.Tests/
    Game/          rule tests (XP curve, streaks, midnight in two time zones)
    Services/      completion rules against a real in-memory SQLite database
    Integration/   WebApplicationFactory tests through the full HTTP pipeline
frontend/next-level/src/app/
  core/            API client, auth service, interceptor, guards, models
  features/        auth, dashboard, quests, history pages
  shell/           top bar layout
```

## API

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/auth/register`, `/api/auth/login` | Create account / sign in, returns a JWT |
| GET, PUT | `/api/me` | Level, XP progress, stats, streak; update name or time zone |
| GET, POST | `/api/quests` | List (`?includeInactive=true`) and create |
| GET | `/api/quests/today` | Active quests with done status for today or this week |
| PUT, DELETE | `/api/quests/{id}` | Update; deactivate (soft delete, history kept) |
| POST | `/api/quests/{id}/reactivate` | Bring a quest back |
| POST, DELETE | `/api/quests/{id}/complete` | Complete for a date (idempotent); undo |
| GET | `/api/history?skip&take&sort&category&from&to` | Paged, sorted, filtered completion log |
| GET | `/api/insights/weekly` | Weekly summary and suggested quests |

Errors use the standard `ProblemDetails` JSON shape. Full, interactive docs: Swagger UI at `/swagger` in development.

## Design decisions

| Decision | Why |
|---|---|
| Controllers, not minimal APIs | Familiar structure, attribute routing, `[ApiController]` validation; easy to read in an interview |
| No repository layer over EF Core | `DbContext` already is a unit of work and `DbSet` a repository; another layer adds code, not value |
| Services return result types (`CompleteStatus`) | Controllers map outcomes to status codes; no exceptions for expected cases |
| `TimeProvider` injected | Tests freeze the clock to test midnight boundaries |
| Atomic `ExecuteUpdate` for XP | `UPDATE ... SET TotalXp = TotalXp + @xp` avoids lost updates when two quests complete at once |
| `IQuestSuggester` interface | The rule-based suggester can be replaced by an ML.NET/ONNX model or a Python service without touching anything else |
| One deployable | In production the API serves the built Angular app from `wwwroot`: one origin, no CORS, one container |

More: [docs/HOSTING.md](docs/HOSTING.md) (free hosting), [docs/DEMO_SCRIPT.md](docs/DEMO_SCRIPT.md), [docs/LEARNING_LOG.md](docs/LEARNING_LOG.md), [docs/STUDY_PLAN.md](docs/STUDY_PLAN.md).

## Your data

Locally, everything is in `backend/NextLevel.Api/App_Data/nextlevel.db` (git-ignored). Back it up by copying that file while the app is stopped.
