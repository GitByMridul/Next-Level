# Demo script (about 5 minutes)

**Setup:** run with demo data (`dotnet run --project backend/NextLevel.Api -- --Seed:DemoData=true` plus `npm start`), sign in as `demo@nextlevel.dev` / `Demo1234!`. Have Swagger open in a second tab.

1. **The pitch (30 s).** "Habit apps lose streaks because the phone decides. Here the server is the source of truth: idempotent completions, streaks computed in the player's time zone, XP never deducted."
2. **Dashboard (1 min).** Level figure and XP track, streak heat, four stats. Complete a quest: toast with XP, numbers update from the server.
3. **Idempotency (1 min).** In Swagger, call `POST /api/quests/{id}/complete` twice: 201 then 200 with `alreadyCompleted: true`, `xpGained: 0`. Mention the unique index and the race handling.
4. **History (45 s).** Filter by stat, sort by XP, page. Point out the URL holds the state; mention IQueryable + projection (no N+1).
5. **Quest manager (30 s).** Create, edit, deactivate with undo (soft delete keeps history).
6. **Weekly insight (30 s).** Suggestions for the weakest stat; `IQuestSuggester` can be swapped for an ML model.
7. **Quality (45 s).** Show the test list (`dotnet test`: 57 backend tests incl. midnight in two time zones and player isolation), the CI workflow, and ProblemDetails errors.
