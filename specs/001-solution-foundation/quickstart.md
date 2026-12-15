# Quickstart Validation Guide — Sprint 1 Solution Foundation

**Feature**: `specs/001-solution-foundation/spec.md` | **Date**: 2026-12-15

> **Status of this guide**: the commands below are the target contract for the sprint. Per FR-016 they become authoritative documentation only after they exist and have been run successfully in a clean environment. During implementation, replace any command that differs and record the exact version output.

## 1. Prerequisites

| Tool | Required | Verify with |
| :--- | :--- | :--- |
| .NET SDK 10.0.x | 10.0.x (LTS) | `dotnet --version` |
| Node.js | 24 LTS (confirm Angular 22 `engines`) | `node --version` |
| npm | bundled with Node 24 | `npm --version` |
| Docker Desktop / Docker Engine with Compose v2 | current stable | `docker compose version` |
| Git | current stable | `git --version` |
| Free local ports | 5432 (configurable), 5080 (API), 4200 (frontend) | `netstat -ano | findstr :5432` (Windows) |

No production credential, licence key, or real student/guardian/child data is needed or permitted.

## 2. First run from a clean checkout

```powershell
# 1. Local database
Copy-Item .env.example .env          # adjust POSTGRES_PORT if 5432 is taken
docker compose up -d postgres
docker compose ps                    # expect the service to report healthy

# 2. Backend
dotnet restore backend/EducationManagement.sln --locked-mode   # locked mode is valid once T042 commits the lock files
dotnet build   backend/EducationManagement.sln -warnaserror
dotnet format  backend/EducationManagement.sln --verify-no-changes

# 3. Backend tests (unit + architecture; integration needs the test database)
dotnet test backend/EducationManagement.sln --filter "Category!=Integration"
$env:ConnectionStrings__Test = "Host=localhost;Port=5432;Database=education_management_test;Username=education;Password=<local-only>"
dotnet test backend/EducationManagement.sln --filter "Category=Integration"

# 4. Run the API
dotnet run --project backend/src/EducationManagement.API
# expect: http://localhost:5080

# 5. Frontend
cd frontend
npm ci
npm start
# expect: http://localhost:4200
```

The Angular development server proxies API calls to the API origin, so no CORS configuration is introduced in this sprint.

## 3. Validation scenarios

### V1 — Foundation runs locally (SC-001)

1. Start from a clean checkout with prerequisites installed.
2. Follow section 2 once, without consulting other notes.
3. **Expected**: PostgreSQL healthy, API listening, frontend shell served.
4. **Record**: elapsed time from checkout to running shell; must be under 20 minutes.

### V2 — Health signals (SC-004)

```powershell
Invoke-WebRequest http://localhost:5080/api/v1/health/live  -UseBasicParsing | Select-Object StatusCode, Content
Invoke-WebRequest http://localhost:5080/api/v1/health/ready -UseBasicParsing | Select-Object StatusCode, Content
```

**Expected**: `200` / `Healthy` for both. Bodies contain no host, database name, user, or connection detail.

### V3 — Database failure is distinguishable (SC-004)

```powershell
docker compose stop postgres
Measure-Command { try { Invoke-WebRequest http://localhost:5080/api/v1/health/ready -UseBasicParsing } catch { $_.Exception.Response.StatusCode } }
Invoke-WebRequest http://localhost:5080/api/v1/health/live -UseBasicParsing | Select-Object StatusCode
docker compose start postgres
```

**Expected**: readiness returns `503` / `Unhealthy` within 5 seconds; liveness still returns `200` / `Healthy`; readiness recovers after PostgreSQL restarts.

### V4 — Frontend reaches the API

Open `http://localhost:4200` in a browser.

**Expected**: the placeholder shell renders and shows database connectivity as reachable; no business screen, login, or data grid appears. Stopping PostgreSQL and reloading shows an unreachable/offline state rather than an unhandled error.

### V5 — Module boundaries are enforced (SC-002)

Add a temporary reference from one module's `Application` code to another module's `Infrastructure` type, then rebuild and run the architecture tests.

**Expected**: the build or architecture test fails and names the offending reference. Revert the change afterwards; a clean build passes.

### V6 — CI gate behaves correctly (SC-003)

1. Open a pull request with a clean change.
2. Confirm the backend and frontend jobs pass, coverage is reported, and the run completes under 15 minutes.
3. Introduce (one at a time, on throwaway commits) a compiler warning, a failing test, a formatting violation, and a forbidden module reference.

**Expected**: each introduces a failing run that identifies the violated check; no run requires a developer machine, a committed secret, or a pre-created database.

### V7 — No migrations or business schema (SC-005, SC-009)

```powershell
Get-ChildItem -Recurse -Filter *.cs -Path backend | Select-String -Pattern "Migration|DbSet|EnsureCreated|Database\.Migrate"
```

**Expected**: no migration folder, no `DbSet`, and no `EnsureCreated`/`Migrate` call exists; the database contains zero application tables (`\dt` in `psql` shows only system catalogs).

### V8 — No committed secrets (SC-006)

```powershell
git status --porcelain
git grep -n -i "password=" -- ":!*.md"
```

**Expected**: `.env` is untracked/ignored, no password or connection secret is committed, and `.env.example` contains placeholders only.

### V9 — MediatR gate and migration gate are visible

**Expected**: no MediatR package reference exists in any project; the plan/tasks record that both `DEF-T13` and the `ADR-002` licence check must be resolved before migrations or mediator registration are added.

## 4. Reset and troubleshooting

| Symptom | Resolution |
| :--- | :--- |
| Port 5432 already in use | Set `POSTGRES_PORT` in `.env`, restart the service, and use the same port in the connection string |
| Docker daemon not running | Start Docker Desktop/Engine; `docker compose ps` should not error |
| Stale volume or inconsistent schema | `docker compose down -v` then `docker compose up -d postgres`; no data is lost because no application data exists |
| API starts but readiness is unhealthy | Check the container health (`docker compose ps`) and that `ConnectionStrings__Default` points at the running database |
| API fails to start on configuration | The message names the missing setting and never prints the credential; set it via user secrets or environment variable |
| Integration tests fail with a connection error | Ensure `ConnectionStrings__Test` points at `education_management_test`, created by the compose init script |
| Angular build fails on Node version | Switch to Node 24 LTS (`nvm use 24`) and confirm the Angular 22 engine range |
| CI cannot restore in locked mode | Commit the regenerated lock files (`dotnet restore` then commit `packages.lock.json`) |

## 5. Definition of done for this guide

- Every command in sections 2–3 has been executed successfully on a clean checkout.
- The recorded versions (.NET SDK, Node, npm, Angular, PostgreSQL, Docker) match the plan.
- Any command that changed during implementation is updated here before the sprint is declared complete.
