# SiteTrack

A construction project and punch-list tracker: a portfolio dashboard, projects with budget and
progress, and site issues by trade and priority.

- **API:** ASP.NET Core (.NET 10), EF Core + SQLite, at `http://localhost:5080`
- **Web:** Angular 22, at `http://localhost:4200`

## Run locally

Needs the .NET 10 SDK and Node 22+.

```bash
# Terminal 1 – API (creates and seeds sitetrack.db on first run)
dotnet run --project src/SiteTrack.Api

# Terminal 2 – web
cd web
npm ci
npm start
```

Open http://localhost:4200. If the page says it can't load data, start the API first.

After changing an entity model, delete `src/SiteTrack.Api/sitetrack.db` and restart the API:
the database is created from the model on startup.

## Checks

```bash
dotnet format --verify-no-changes
dotnet build -warnaserror
dotnet test
npm --prefix web run lint
npm --prefix web run build
npm --prefix web run test:ci
```

The same checks run in GitHub Actions on every push to `main` and every pull request.

## API

| Method | Path | Purpose |
|---|---|---|
| GET | `/api/dashboard` | Portfolio totals and open issues by trade |
| GET | `/api/projects` | All projects with open/critical issue counts |
| GET | `/api/projects/{id}` | One project |
| POST | `/api/projects` | Create a project |
| GET | `/api/projects/{id}/issues` | A project's punch list |
| POST | `/api/projects/{id}/issues` | Raise an issue |
| GET, PUT, DELETE | `/api/issues/{id}` | Read, update or delete an issue |

## For coding agents

Conventions are in [CLAUDE.md](CLAUDE.md). The build, lint and test commands the agent must pass are in
[.agent/config.json](.agent/config.json).
