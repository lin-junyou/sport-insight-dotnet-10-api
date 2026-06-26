# Sport Insight — Backend (.NET 10 CMS API)

N-Tier Web API for the Sport Insight sports-tech article platform.

```
src/
  SportInsight.API/         Presentation: controllers, Program.cs, JWT/Swagger, middleware
  SportInsight.Core/        Domain: entities, enums, DTOs, repository & service interfaces
  SportInsight.Service/     Business logic: services, validation, JWT, mapping
  SportInsight.Repository/  Data access: EF Core (Postgres), Identity, repositories, storage
tests/
  SportInsight.Tests/       xUnit tests
```

Dependency direction (one-way): `API → Service → Repository → Core`.

## Prerequisites
- .NET SDK 10
- Docker (for PostgreSQL) — or a local Postgres matching the connection string

## Run

```bash
# 1. Create your local secrets file and fill in real values
cp .env.example .env
#    - set POSTGRES_PASSWORD + the matching password in ConnectionStrings__Default
#    - (optional) set Seed__AdminEmail / Seed__AdminPassword to seed an admin
#    - Jwt__Key can stay blank in Development (auto-generated)

# 2. Start PostgreSQL (reads .env)
docker compose up -d

# 3. Run the API (loads .env; migrations + seed run automatically on startup)
ASPNETCORE_URLS="http://localhost:5080" dotnet run --project src/SportInsight.API

# Swagger UI: http://localhost:5080/swagger
```

### Secrets & configuration

**No credentials are committed to the repo.** All secrets come from environment variables,
loaded from a gitignored `.env` (via DotNetEnv) shared with docker-compose. Copy
`.env.example` → `.env` and fill it in. Keys (env var → config):

- `ConnectionStrings__Default` — Postgres connection (required)
- `Jwt__Key` — JWT signing key (≥32 chars). Blank in Development → an ephemeral key is
  generated on startup; **required** in Production (startup fails if missing).
- `Seed__AdminEmail` / `Seed__AdminPassword` — initial admin. **Leave blank to skip** —
  no admin (and no sample article) is created unless both are set.
- `POSTGRES_DB` / `POSTGRES_USER` / `POSTGRES_PASSWORD` / `POSTGRES_PORT` — used by docker-compose.

Non-secret settings live in `appsettings.json` (`Storage`, `Cors:Origins`, Serilog, JWT
issuer/audience/lifetimes).

## Migrations

```bash
export PATH="$PATH:$HOME/.dotnet/tools"   # if dotnet-ef not on PATH
dotnet ef migrations add <Name> --project src/SportInsight.Repository
dotnet ef database update --project src/SportInsight.Repository
```

The design-time factory reads the connection string from `.env`
(`ConnectionStrings__Default`) or the environment, so make sure `.env` exists first.

## Docker / deployment

This repo ships the **backend stack only** (PostgreSQL + API). The frontend is deployed
separately from its own repo.

```bash
# Fill .env first — POSTGRES_* and Jwt__Key are required for prod; Seed__* optional.
docker compose -f docker-compose.prod.yml up -d --build
# API: http://localhost:8080  (set API_PORT / PUBLIC_WEB_ORIGIN to override)
```

- `Dockerfile` — multi-stage build → `dotnet/aspnet:10.0` runtime, listens on `:8080`.
- `docker-compose.prod.yml` — `db` + `api`. Uploads persist in the `uploads` volume,
  DB data in `pgdata`. Allow the frontend's origin via `PUBLIC_WEB_ORIGIN`.
- The dev `docker-compose.yml` (Postgres only) is for running the API locally via `dotnet run`.

## CI

`.github/workflows/ci.yml` runs on push / PR to `main`: restore → **CSharpier format check**
→ build (Release) → **test**.

## Tests

```bash
dotnet test
```

## Code style & formatting

Formatting is handled by **CSharpier** (pinned in `.config/dotnet-tools.json`); code style
and analyzer severities live in `.editorconfig`.

```bash
dotnet tool restore          # once, installs CSharpier from the manifest
dotnet csharpier format .    # format the whole solution
dotnet csharpier check .     # CI check — fails if anything is unformatted
dotnet format                # apply .editorconfig style/analyzer fixes
```

VS Code formats C# on save via the CSharpier extension (`.vscode/settings.json` +
recommended extensions in `.vscode/extensions.json`). `Migrations/` and `bin`/`obj`
are excluded in `.csharpierignore`.

### Git hooks (Husky.Net)

A **pre-commit** hook (`.husky/`, config in `.husky/task-runner.json`) runs CSharpier on
staged `.cs` files and re-stages the formatted result, so commits are always formatted.
The hook auto-installs on `dotnet restore`/`build` via an MSBuild target in
`SportInsight.API.csproj`. To set it up manually:

```bash
dotnet tool restore
dotnet husky install
```

Skip hook installation (e.g. in CI) with `HUSKY=0`.

## API surface
- **Auth**: `POST /api/auth/{register,login,refresh}`, `GET /api/auth/me`
- **Public**: `GET /api/articles`, `/api/articles/{slug}`, `/api/articles/search`, `/api/categories`, `/api/tags`, article comments & likes
- **Admin** (`Admin`/`Editor` roles, `/api/admin/*`): articles, categories, tags, comment moderation, media upload, dashboard stats
