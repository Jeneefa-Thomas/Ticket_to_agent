# SiteTrack: conventions for coding agents

SiteTrack is a construction project and punch-list tracker. It has an ASP.NET Core (.NET 10)
Web API and an Angular 22 front end in one repository. Read this file before changing anything.

## Layout

```
src/SiteTrack.Api/
  Models/        EF Core entities (Project, Issue) and enums (ProjectStatus, IssueStatus, IssuePriority, Trade)
  Data/          SiteTrackDbContext, SeedData (sample projects and issues)
  Dtos/          request/response records + mapping (ProjectDtos.cs, IssueDtos.cs)
  Services/      business logic behind interfaces (IProjectService, IIssueService)
  Controllers/   thin HTTP layer: Projects, Issues, Dashboard
tests/SiteTrack.Api.Tests/   xUnit integration tests via WebApplicationFactory (in-memory SQLite)
web/src/app/
  core/models.ts       TypeScript types that mirror the API DTOs
  core/api.service.ts  the only place that calls HttpClient
  core/format.ts       labels for enums, money and date helpers
  pages/<page>/        one standalone component per route (dashboard, projects, project-detail)
web/src/styles.css     all styles (design tokens + shared classes)
```

## Commands (the same checks run in CI and before every agent PR)

| Check | Command |
|---|---|
| API format | `dotnet format --verify-no-changes` |
| API build | `dotnet build -warnaserror` |
| API tests | `dotnet test` |
| Web lint | `npm --prefix web run lint` |
| Web build | `npm --prefix web run build` |
| Web tests | `npm --prefix web run test:ci` |

All six must pass. Fix the code, never the check.

## API conventions

- Controllers only translate HTTP: call one service method, return `Ok`, `CreatedAtAction`,
  `NoContent` or `NotFound`. No logic in controllers.
- Services take the `DbContext` and `TimeProvider` by constructor injection. Use
  `timeProvider.GetUtcNow()`, never `DateTime.Now`, so tests can control time.
- DTOs are `record`s. Request validation uses data annotations (`[Required]`, `[MaxLength]`,
  `[EnumDataType]`) or `IValidatableObject` for rules across fields. Invalid input returns
  `400` with `ValidationProblemDetails` (automatic through `[ApiController]`).
- Enums go over JSON as strings and are stored as strings. That means **sort and aggregate in
  memory** after `ToListAsync()`: SQL ordering would be alphabetical, and SQLite can't `Sum`
  decimals. The data set is small, so this is fine.
- New entity fields: add them to the model, configure them in `SiteTrackDbContext` if needed,
  add them to the DTO and its `FromEntity`, and add sample values in `SeedData`.
- The database is created with `EnsureCreated()` (no migrations). After a model change, delete
  the local `src/SiteTrack.Api/sitetrack.db` file and restart. Tests use a fresh in-memory
  database, so they need nothing.
- Dates without a time (e.g. due dates, start dates) use `DateOnly`. Timestamps use UTC `DateTime`.

## Angular conventions

- Standalone components, `signal`/`computed` for state, built-in control flow (`@if`, `@for`).
- Reactive forms (`FormBuilder.nonNullable`) for any input form.
- Every HTTP call goes through `ApiService` in `core/api.service.ts`. Keep `core/models.ts` in
  sync with the API DTOs.
- Human-readable labels for enums live in `core/format.ts` (`TRADE_LABELS` etc.), not in templates.
- Components have no style files: put styles in `web/src/styles.css`, reusing the existing
  tokens (`--primary`, `--danger`, …) and classes (`card`, `chip`, `table`, `bar`, `btn`, `text-danger`).

## Tests

- Every acceptance criterion gets at least one test **whose name starts with its id**:
  - xUnit: `public async Task AC1_PastDueDate_Returns400()`
  - Angular: `it('AC3: highlights overdue issues in red', …)`
- API behaviour is tested through HTTP in `tests/SiteTrack.Api.Tests/` (see `IssuesApiTests.cs`).
- UI behaviour is tested with component specs next to the component, mocking HTTP with
  `HttpTestingController` (see `project-detail.spec.ts`).
- Don't delete or weaken existing tests. Update them only when the story changes the behaviour they cover.

## Scope and limits

- Change only what the story needs. No drive-by refactors or renames.
- **No new dependencies.** Don't edit `*.csproj`, `web/package.json` or the lock file. If a story
  really needs a package, say so in the PR notes instead.
- Don't edit `.agent/`, `.github/`, `CLAUDE.md`, `global.json` or `nuget.config`.
