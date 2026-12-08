# Next Level

A personal "life RPG": complete real-life quests, earn XP, level up, grow four stats and keep streaks.

**Design principle: the server is the source of truth.** Completions are stored durably, idempotently and with timestamps, and streaks are calculated on the server in the player's time zone, so progress never silently disappears.

> 🚧 Work in progress. Built step by step as a learning and portfolio project (see [docs/LEARNING_LOG.md](docs/LEARNING_LOG.md)).

## Tech stack

| Layer | Tech |
|---|---|
| Backend | .NET 10, ASP.NET Core Web API (controllers), EF Core + SQLite (from M2), xUnit |
| Frontend | Angular 21 (standalone, zoneless, strict), Vitest |

## Run locally

Prerequisites: .NET 10 SDK, Node 24 LTS.

```bash
# terminal 1: API  -> http://localhost:5215/swagger
dotnet run --project backend/NextLevel.Api

# terminal 2: web  -> http://localhost:4200
cd frontend/next-level && npm install && npm start
```

In development, Angular's dev server proxies `/api/*` to the API (`proxy.conf.json`), so no CORS setup is needed locally.

## Tests

```bash
dotnet test backend/NextLevel.slnx
cd frontend/next-level && npm test -- --watch=false
```

## Repository layout

```
backend/    NextLevel.slnx, NextLevel.Api, NextLevel.Api.Tests
frontend/   next-level (Angular app)
docs/       learning log and design decisions
```
