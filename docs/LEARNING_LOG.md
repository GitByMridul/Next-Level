# Learning Log

One short entry per milestone: what I learned, and which interview topics it covers.

## M0: Repo setup (2026-12-08)

**What was built:** git repo, .NET solution (`.slnx`) with an API project and an xUnit test project, an Angular 21 app, and a `GET /api/health` endpoint that the Angular app calls through the dev proxy.

**What I learned**
- `.slnx` is the new XML solution format (default in .NET 10); a solution groups projects the way an Nx/Angular workspace groups apps and libs.
- `Directory.Build.props` applies shared MSBuild settings to every project below it, similar to a base `tsconfig.json`. We turned on `Nullable` (like `strictNullChecks`) and `TreatWarningsAsErrors`.
- `Program.cs` has two halves: **service registration** (`builder.Services...`, like Angular providers) and the **middleware pipeline** (`app.Use...`, like a chain of HTTP interceptors, and the order matters).
- `[ApiController]` + `[Route("api/[controller]")]` gives attribute routing and automatic 400s for invalid models.
- `ActionResult<T>` lets an action return either data (`Ok(dto)`) or a status (`NotFound()`).
- C# PascalCase properties are serialized to camelCase JSON by default, so the Angular interface uses camelCase.
- The Angular dev proxy forwards `/api` to the backend, so the browser sees one origin and CORS isn't needed in development.

**Interview topics touched:** middleware pipeline basics, REST routing, DTOs (`record`), unit testing with Arrange/Act/Assert.

## M1-M9: Built in build mode (2026-12-09)

The rest of the app was written in one go so it could be used right away. Each entry below is a study topic: read the files, then answer the interview questions out loud. The day-by-day order is in [STUDY_PLAN.md](STUDY_PLAN.md).

### M1: Quest CRUD (controllers, DTOs, DI)
- **Files:** `Controllers/QuestsController.cs`, `Dtos/Quests/*`, `Services/QuestService.cs`, `Program.cs`
- **Concepts:** attribute routing; `ActionResult<T>`; `CreatedAtAction` (201 + Location); automatic 400 from `[ApiController]`; why `Category` is `QuestCategory?` + `[Required]`; DI lifetimes (services Scoped because they use the Scoped `DbContext`; stateless helpers Singleton).
- **Interview:** DTO vs entity? What do the three DI lifetimes mean, and what goes wrong if a Singleton depends on a Scoped service (captive dependency)?

### M2: EF Core + SQLite
- **Files:** `Data/AppDbContext.cs`, `Migrations/`, `Models/*`
- **Concepts:** `DbContext` as unit of work; Fluent API config (unique indexes, enum-to-string, delete behaviours); migrations (`dotnet ef migrations add`, applied at startup); tracking vs `AsNoTracking`; why SQLite needs the UTC `DateTime` converter.
- **Interview:** What is a migration? When do you use `AsNoTracking`? Why `Restrict` instead of `Cascade` on one foreign key?

### M3: Game rules
- **Files:** `Game/*`, `Services/CompletionService.cs`, tests in `Tests/Game` and `Tests/Services`
- **Concepts:** pure functions are easy to test; `TimeProvider` for a fake clock; local dates vs UTC; idempotency (unique index + catching the violation); transactions; atomic `ExecuteUpdate` to avoid lost updates.
- **Interview:** What does idempotent mean and why does it matter for a "complete" endpoint? How do you handle a race between two identical requests?

### M4: History
- **Files:** `Services/HistoryService.cs`, `Dtos/History/HistoryDtos.cs`
- **Concepts:** `IQueryable` builds SQL step by step, nothing runs until `ToListAsync` (deferred execution); `Select` projection avoids N+1; stable paging needs a tie-breaker; `[FromQuery]` record + `IValidatableObject`.
- **Interview:** `IEnumerable` vs `IQueryable`? What is the N+1 problem and how did you avoid it? Skip/take vs cursor paging?

### M5: Auth
- **Files:** `Auth/*`, `Services/AuthService.cs`, `Controllers/AuthController.cs`, `Program.cs`
- **Concepts:** authentication (who are you: JWT bearer) vs authorization (what may you do: `[Authorize]` + filtering every query by `playerId`); password hashing (PBKDF2 via `PasswordHasher`); Options pattern with `ValidateOnStart`; secrets in user-secrets/env vars; CORS; rate limiting on login.
- **Interview:** AuthN vs AuthZ? What is inside a JWT and why must the key stay secret? Why return 404 (not 403) for another player's quest? What does CORS protect?

### M6: Quality
- **Files:** `Program.cs` (pipeline), `Tests/Integration/ApiTests.cs`, `Tests/Support/*`, `.github/workflows/ci.yml`
- **Concepts:** middleware order; `AddProblemDetails` + `UseExceptionHandler` + `UseStatusCodePages`; structured logging with message templates; `WebApplicationFactory<Program>` integration tests; a real SQLite DB in tests instead of the EF InMemory provider; CI.
- **Interview:** Walk me through the middleware pipeline. Unit vs integration tests: what does each catch? (An integration test caught that `[Produces("application/json")]` was hiding `application/problem+json`.)

### M7: Angular UI
- **Files:** `frontend/next-level/src/app/**`
- **Concepts:** functional interceptor adds the token, handles 401; functional guards; signals + `computed`; `toSignal` + `switchMap` for URL-driven loading (history); reactive forms; filters and paging live in the URL; four states per data region (loading, empty, error, full).

### M8: AI bridge
- **Files:** `Services/Insights/*`
- **Concepts:** interface vs abstract class (an interface here: no shared code, just a contract); plain-data input/output so an ML.NET/ONNX model or a Python service can implement it; Singleton because it is stateless.
- **Interview:** Interface or abstract class, and why? How would you swap in an ML model?

### M9: Ship
- **Files:** `README.md`, `Dockerfile`, `scripts/start.sh`, `docs/HOSTING.md`, `docs/DEMO_SCRIPT.md`
- **Concepts:** one deployable (API serves the SPA from `wwwroot`); multi-stage Docker builds; configuration via environment variables (`Jwt__SigningKey`).

### M10: Game loop (ranks, Daily Clear, trials, focus, moments)
- **Files:** `Game/Ranks.cs`, `Game/ProgressChange.cs`, `Game/DailyClear.cs`, `Game/Trials.cs`, `Services/CompletionService.cs`, `Services/TrialService.cs`, `Controllers/TrialsController.cs`, migration `RanksDailyClearTrials`; frontend `core/celebration.service.ts`, `core/focus.service.ts`, `shared/tick-number.ts`, `shared/celebration-dialog.*`, `shell/focus-bar.*`, `features/trials/*`
- **Concepts:**
  - Static rules live in code (`TrialCatalog`). The database stores only what happened (`PlayerTrial`, `DailyClear`).
  - Idempotent bonus: a unique index plus catching the violation. Detach the failed entity so the `DbContext` stays usable.
  - Idempotent claim: a conditional `ExecuteUpdate` (`WHERE State = Active`). Only one request can change the row, and only that request awards XP.
  - `ProgressChange.Between(before, after)` is a pure function that tells the UI when to celebrate.
  - Frontend: a signal-based queue of moments, a native `<dialog>`, a `requestAnimationFrame` number ticker, and a timer stored in `localStorage` with an absolute `endsAt` so it survives a page reload. Animations use only `transform` and `opacity`.
- **Interview:**
  - Two "claim" requests arrive at the same time. How do you award XP only once?
  - Why store `endsAt` instead of "seconds remaining"?
  - Rules in code or in the database: what are the trade-offs?

### M11: Liveliness (Ember, rank emblems, stat glyphs, motion)
- **Files:** `shared/companion.*`, `shared/rank-badge.*`, `shared/stat-glyph.ts`, `features/dashboard/*`, `shared/celebration-dialog.*`
- **Concepts:** presentational components (inputs in, no services); host bindings (`[attr.data-mood]`) drive CSS states; `@switch` inside SVG; CSS-only animation on SVG with `transform-box: view-box`; a `computed` that turns state into one next-step sentence; `prefers-reduced-motion` turns it all off.
- **Interview:** Smart vs presentational components? Why animate `transform`/`opacity` and not `width`/`top`?

### M12: iOS-style redesign and the welcome questionnaire (2026-12-09)
- **Files:** `Game/GoalCatalog.cs`, `Controllers/OnboardingController.cs`, `Dtos/Onboarding/*`, `PlayerService.CompleteOnboardingAsync`, migration `Onboarding`; frontend `features/welcome/*`, `styles/tokens.css`, `styles.css`, `shell/*`
- **Concepts:**
  - The goal catalog lives on the server. The client sends only keys, so it can never create an invalid quest.
  - A one-time action returns 409 the second time. Repeating it would wipe quests set up since.
  - Data migration inside a schema migration: `migrationBuilder.Sql(...)` marks existing players as onboarded.
  - One `SaveChanges` = one transaction: the starter quests are never deleted without the new ones being added.
  - The login response carries `onboarded`, so routing needs no extra request and no guard.
  - CSS: design tokens make a full restyle mostly a token change. `backdrop-filter` creates a containing block for `position: fixed` children (the phone tab bar bug).
- **Interview:**
  - Is POST /api/onboarding idempotent? Should it be?
  - Why validate goal keys on the server when the UI only offers valid ones?
  - How do you change data, not just schema, in an EF Core migration?

### M13: Power, ladder, contract and the 28 Hard pack (2026-12-09)
- **Files:** `Game/Power.cs` (PowerCalculator, Ladder, Contracts), `PlayerService.GetLadderAsync/AcceptContractAsync`, `MeController` (`/contract`, `/ladder`), migration `Contracts`; frontend `features/pact/*`, `features/dashboard/ladder-panel.*`, `features/quests` (28 Hard pack)
- **Concepts:**
  - Derived, not stored: power is recomputed from completions and Daily Clears on every read, so it can never drift or be edited by hand. Trade-off: O(days) per request, fine for years of data.
  - A pure function walks the days (`PowerCalculator.Calculate`), so every rule has a unit test with no database.
  - `??=` keeps the first contract date across renewals; 409 stops signing a new contract to escape a running one.
  - Static rival data in code (like the trial catalog); only the player's own facts live in the database.
  - Frontend: one route (`/pact`) reused for first sign-up and renewal; a presentational panel scrolls its own container (not `scrollIntoView`, which scrolls the page too).
- **Interview:**
  - Store a running score or derive it from events? What changes at scale?
  - How would you make power cheap to read for millions of players (snapshot per week, then add recent days)?
  - Why does the client send only `{ days: 30 }` and not the start date?


### M14: Progress chart and ADHD side quests (2026-12-09)
- **Files:** `Game/Progress.cs` (ProgressBuckets), `InsightsService.GetProgressAsync`, `GET /api/insights/progress?range=Week|Month|Overall`; frontend `features/dashboard/progress-chart.*`, `features/dashboard/side-quests.ts`
- **Concepts:**
  - Bucketing is a pure function (window + group by day or month, zero-filled), unit-tested with no database; the service only fetches rows.
  - Enum query binding: `?range=Decade` fails model binding, and `[ApiController]` turns that into a 400 ProblemDetails automatically.
  - Two filtered projections (completions, Daily Clears) merged in memory instead of loading entities.
  - Frontend: an `effect` reloads on range change; a late reply for an old range is ignored (a simple guard instead of `switchMap`).
  - Side quests reuse existing pieces: taking one creates a one-off quest, so the focus timer, XP and history need no new code.
- **Interview:**
  - Why bucket on the server and not in the browser? (time zone, one source of truth, less data sent)
  - How would you stop a slow request from overwriting a newer one in RxJS? (`switchMap`)
  - Overall view for 5 years of data: what query or index keeps it fast?
