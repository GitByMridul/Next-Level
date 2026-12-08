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
