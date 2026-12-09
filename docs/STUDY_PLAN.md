# Study plan: learning the codebase day by day

About 1 to 2 hours a day. Each day: read the files, run the thing, answer the questions out loud (as if in an interview), then do the small exercise. Tick it off.

| Day | Topic | Read | Exercise |
|---|---|---|---|
| 1 | Big picture | `README.md`, `Program.cs` top to bottom | Draw the request path for `GET /api/me` from browser to database and back |
| 2 | Controllers and routing | `HealthController`, `QuestsController` | Add `GET /api/health/time` returning the server's UTC time |
| 3 | DTOs and validation | `Dtos/Quests/*`, `Dtos/History/*` | Send a bad quest in Swagger; read the 400 body; add a rule: title can't be only spaces |
| 4 | Dependency injection | `Program.cs` services section, every constructor | Explain why `CompletionService` is Scoped; make `RuleBasedQuestSuggester` Scoped and explain why nothing breaks |
| 5 | EF Core basics | `AppDbContext`, `Models/*`, `Migrations/` | Add a `Notes` column to `Quest` with a migration |
| 6 | Queries | `QuestService`, `HistoryService`, `DbQueries` | Turn on SQL logging (`Microsoft.EntityFrameworkCore.Database.Command: Information`) and read the generated SQL for history |
| 7 | Review day | LEARNING_LOG M1, M2 | Answer every interview question without looking |
| 8 | Game rules | `Game/*` and their tests | Add a "best week" calculation with tests first |
| 9 | Idempotency and concurrency | `CompletionService.CompleteAsync` | Write a test that fires two completes in parallel and checks XP is awarded once |
| 10 | Time zones | `PlayerClock`, `PlayerClockTests` | Change your time zone via `PUT /api/me` and watch "today" change |
| 11 | Auth | `Auth/*`, `AuthService`, `AuthController` | Decode your token at jwt.io; explain each claim |
| 12 | Authorization and isolation | every `playerId` filter, `Players_CannotSeeOrChangeEachOthersQuests` | Remove one filter, watch the test fail, put it back |
| 13 | Errors and middleware | `Program.cs` pipeline | Throw an exception in a controller; see the 500 ProblemDetails and the log line |
| 14 | Review day | LEARNING_LOG M3 to M6 | Mock interview: "walk me through a .NET API you built" (5 minutes, no notes) |
| 15 | Integration tests | `Tests/Integration`, `Tests/Support` | Add a test for `PUT /api/me` with an invalid time zone |
| 16 | Angular core | `core/*` | Explain the interceptor's 401 handling; write a test for `authGuard` |
| 17 | Angular pages | `dashboard-page.ts`, `history-page.ts` | Add a "this month" quick filter to history |
| 18 | AI bridge | `Services/Insights/*` | Write a second `IQuestSuggester` and swap it in `Program.cs` |
| 19 | Deploy | `Dockerfile`, `docs/HOSTING.md` | Deploy to one free host and put the link in the README |
| 20 | Final review | everything | Record yourself doing the demo script in under 5 minutes |
| 21 | Game loop backend | `Game/Ranks.cs`, `Game/Trials.cs`, `TrialService`, their tests | Add a new E-rank trial to the catalog with a test |
| 22 | Game loop frontend | `celebration.service.ts`, `focus.service.ts`, `features/trials/*` | Explain how the moment queue works; add a 60-minute focus length |
