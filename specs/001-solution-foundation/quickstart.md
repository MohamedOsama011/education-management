# Quickstart Validation Guide — Sprint 1 Solution Foundation

**Feature**: `specs/001-solution-foundation/spec.md` | **Date**: 2026-12-15 | **Evidence run**: 2026-12-16

> **Status of this guide**: the commands below were executed against the implemented foundation and are the authoritative local procedure. Observed versions and results are recorded in §5, including the CI runs from pull request [#1](https://github.com/MohamedOsama011/education-management/pull/1).

## 1. Prerequisites

| Tool | Required | Verify with | Observed on the evidence run |
| :--- | :--- | :--- | :--- |
| .NET SDK 10.0.x | 10.0.x (LTS) | `dotnet --version` | SDK 11.0.101 selected; `backend/global.json` pins `10.0.100` with `rollForward: latestMajor`; runtime `Microsoft.NETCore.App 10.0.16` |
| Node.js | 24 LTS | `node --version` | v24.15.0 |
| npm | bundled with Node 24 | `npm --version` | 11.12.1 |
| Docker Desktop / Docker Engine with Compose v2 | current stable | `docker compose version` | Docker 29.10.1, Compose v5.8.1 |
| PostgreSQL | 18 | `docker exec education-management-postgres-1 postgres --version` | 18.7 (`postgres:18-alpine`) |
| Angular | 22 | `npx ng version` in `frontend/` | 22.3.1 |
| Git | current stable | `git --version` | current stable |
| Free local ports | configurable DB port, 5080 (API), 4200 (frontend) | `netstat -ano \| findstr :5432` (Windows) | 5432 was occupied by a native PostgreSQL service, so the container was published on **55432** |

No production credential, licence key, or real student/guardian/child data is needed or permitted.

## 2. First run from a clean checkout

```powershell
# 1. Local database
Copy-Item .env.example .env          # set POSTGRES_PORT if 5432 is taken (reference machine: 55432)
docker compose up -d postgres
docker compose ps                    # expect the service to report healthy

# 2. Backend gates (run from backend/ so backend/global.json pins the SDK)
cd backend
dotnet restore EducationManagement.sln --locked-mode
dotnet build   EducationManagement.sln --no-restore -warnaserror
dotnet format  EducationManagement.sln --verify-no-changes --no-restore

# 3. Backend tests (unit + architecture need no database)
dotnet test EducationManagement.sln --filter "Category!=Integration"
$env:ConnectionStrings__Test = "Host=localhost;Port=<POSTGRES_PORT>;Database=education_management_test;Username=<user>;Password=<password>"
dotnet test EducationManagement.sln --filter "Category=Integration"

# 4. Run the API (http://localhost:5080)
$env:ConnectionStrings__Default = "Host=localhost;Port=<POSTGRES_PORT>;Database=education_management;Username=<user>;Password=<password>"
dotnet run --project src/EducationManagement.API

# 5. Frontend (http://localhost:4200)
cd ../frontend
npm ci
npm start
```

The API has no committed connection string. It reads `ConnectionStrings__Default` from the environment or user secrets and fails startup with a message that names the setting when it is missing or unparseable.

The Angular development server proxies `/api` to the API origin, so no CORS configuration is introduced in this sprint.

> Windows note: keep `.env` LF-only. A CRLF file makes the PostgreSQL container password include a trailing carriage return.

## 3. Validation scenarios

### V1 — Foundation runs locally (SC-001)

1. Start from a clean checkout with prerequisites installed.
2. Follow section 2 once, without consulting other notes.
3. **Expected**: PostgreSQL healthy, API listening, frontend shell served.
4. **Record**: elapsed time from checkout to running shell; must be under 20 minutes.

**Recorded**: the committed tree was checked out detached into a separate worktree and passed `dotnet restore --locked-mode`, `dotnet build -warnaserror`, `dotnet format --verify-no-changes`, all 30 backend tests, `npm ci`, `npm run build`, and the 5 frontend tests. On the already-restored workstation the run took about 3 minutes (`npm ci` 22 s, Angular build 3 s) with warm NuGet caches. A truly cold-cache timing remains a pre-declaration check.

### V2 — Health signals (SC-004)

```powershell
Invoke-WebRequest http://localhost:5080/api/v1/health/live  -UseBasicParsing | Select-Object StatusCode, Content
Invoke-WebRequest http://localhost:5080/api/v1/health/ready -UseBasicParsing | Select-Object StatusCode, Content
```

**Expected**: `200` / `Healthy` for both. Bodies contain no host, database name, user, or connection detail.

**Recorded**: `live: 200 body='Healthy'`, `ready: 200 body='Healthy'`, `Cache-Control: no-store`, and a generated `X-Correlation-Id`. Bodies contained no connection detail.

### V3 — Database failure is distinguishable (SC-004)

```powershell
docker compose stop postgres
Measure-Command { try { Invoke-WebRequest http://localhost:5080/api/v1/health/ready -UseBasicParsing } catch { $_.Exception.Response.StatusCode } }
Invoke-WebRequest http://localhost:5080/api/v1/health/live -UseBasicParsing | Select-Object StatusCode
docker compose start postgres
```

**Expected**: readiness returns `503` / `Unhealthy` within 5 seconds; liveness still returns `200` / `Healthy`; readiness recovers after PostgreSQL restarts.

**Recorded**: readiness `503` in **0.17 s**; liveness stayed `200 Healthy`; readiness returned `200 Healthy` again after `docker compose start postgres`.

### V4 — Frontend reaches the API

Open `http://localhost:4200` in a browser.

**Expected**: the placeholder shell renders and shows database connectivity as reachable; no business screen, login, or data grid appears. Stopping PostgreSQL and reloading shows an unreachable/offline state rather than an unhandled error.

**Recorded**: `npm start` served the shell at `http://localhost:4200` (`200`, `<app-root>` present) and the dev proxy forwarded `GET http://localhost:4200/api/v1/health/ready` to the API (`200 Healthy`). Reachable/unreachable rendering is covered by the component and `HealthService` unit specs (5 tests passing); an interactive browser check of the offline state was not repeated on this run.

### V5 — Module boundaries are enforced (SC-002)

Add a temporary reference from one module's `Application` code to another module's `Infrastructure` type, then rebuild and run the architecture tests.

**Expected**: the build or architecture test fails and names the offending reference. Revert the change afterwards; a clean build passes.

**Recorded**: a temporary `Scheduling.Application.BoundaryProbe` referencing `Attendance.Infrastructure.AttendanceDbContext` (plus a temporary project reference) built successfully and failed `ModuleIsolationTests.Modules_do_not_depend_on_another_modules_domain_or_infrastructure` with `Assert.Empty() Failure: Collection was not empty — EducationManagement.Modules.Scheduling: …`. After reverting, the build and all 10 architecture tests passed.

### V6 — CI gate behaves correctly (SC-003)

1. Open a pull request with a clean change.
2. Confirm the backend and frontend jobs pass, coverage is reported, and the run completes under 15 minutes.
3. Introduce (one at a time, on throwaway commits) a compiler warning, a failing test, a formatting violation, and a forbidden module reference.

**Expected**: each introduces a failing run that identifies the violated check; no run requires a developer machine, a committed secret, or a pre-created database.

**Recorded**: pull request [#1](https://github.com/MohamedOsama011/education-management/pull/1) ran the full pipeline on 2026-12-16. The green run [49740331305](https://github.com/MohamedOsama011/education-management/actions/runs/49740331305) passed both jobs in **1 min 23 s**, well under the 15-minute budget, and uploaded the `backend-coverage` artifact without enforcing a threshold. Four throwaway probes then failed exactly the intended check while the other job stayed green:

| Injected defect | Run | Failed step |
| :--- | :--- | :--- |
| Compiler warning (CS0219 unused variable) | [49740628519](https://github.com/MohamedOsama011/education-management/actions/runs/49740628519) | Build (warnings as errors) |
| Failing test (`Assert.Fail`) | [49740996276](https://github.com/MohamedOsama011/education-management/actions/runs/49740996276) | Test (unit, architecture, integration) |
| Indentation violation | [49741246639](https://github.com/MohamedOsama011/education-management/actions/runs/49741246639) | Check formatting |
| Forbidden `Scheduling → Attendance.Infrastructure` reference | [49741666755](https://github.com/MohamedOsama011/education-management/actions/runs/49741666755) | Test (unit, architecture, integration) |

After the probes were reverted, run [49741910687](https://github.com/MohamedOsama011/education-management/actions/runs/49741910687) returned both jobs to success in 51 s. No run used a developer machine, a committed secret, or a pre-created database; the backend job creates `education_management_test` with `psql` before testing.

One nuance: the first version of the failing-test probe failed at **Build** because an xUnit analyzer warning was promoted to an error. That is the documented warnings-as-errors behaviour, not a pipeline defect; the probe was rewritten to fail at runtime so the test gate itself was exercised.

### V7 — No migrations or business schema (SC-005, SC-009)

```powershell
Get-ChildItem -Recurse -Filter *.cs -Path backend | Select-String -Pattern "Migration|DbSet|EnsureCreated|Database\.Migrate"
```

**Expected**: no migration folder, no `DbSet`, and no `EnsureCreated`/`Migrate` call exists; the database contains zero application tables (`\dt` in `psql` shows only system catalogs).

**Recorded**: the only matches were documentation comments and the guard test itself (`NoMigrationsGuardTests.cs`). No `Migrations/` folder exists under `backend/src`, and `information_schema.tables` reports **0** base tables in the `public` schema of `education_management_test` (asserted by `DbContextRegistrationTests.Public_schema_contains_no_application_tables`).

### V8 — No committed secrets (SC-006)

```powershell
git status --porcelain
git grep -n -i "password=" -- ":!*.md"
```

**Expected**: `.env` is untracked/ignored, no password or connection secret is committed, and `.env.example` contains placeholders only.

**Recorded**: `.env` is untracked and ignored (`git ls-files .env` reports no tracked path) and `.env.example` holds `replace-with-a-local-only-password`. A scan of `HEAD` (`git grep -n -i -E "password=|secret=|api[_-]?key=" HEAD -- ':!*.md' ':!*.lock.json'`) returns only:

- `.env.example` — the placeholder above;
- `.github/workflows/ci.yml` — `education_ci_only`, the fixed password of the ephemeral `postgres:18-alpine` service container that exists only for the duration of a CI job and is discarded with it;
- `backend/tests/.../TestDatabase.cs` — an example string inside an error message that ends in `Password=...`;
- `backend/tests/.../ProblemDetailsTests.cs` — a fixture value (`Password=secret`) used to prove error responses redact credentials.

None is a usable credential: no developer, staging, or production secret is committed, and no committed value grants access to any persistent system.

### V9 — MediatR gate and migration gate are visible

**Expected**: no MediatR package reference exists in any project; the plan/tasks record that both `DEF-T13` and the `ADR-002` licence check must be resolved before migrations or mediator registration are added.

**Recorded**: no `MediatR` reference exists in `backend/Directory.Packages.props` or any `*.csproj`; `tasks.md` guardrails, `plan.md`, and `research.md` §R16 record both gates.

## 4. Reset and troubleshooting

| Symptom | Resolution |
| :--- | :--- |
| Port 5432 already in use | Set `POSTGRES_PORT` in `.env`, restart the service, and use the same port in both connection strings (the reference machine used 55432) |
| Docker daemon not running | Start Docker Desktop/Engine; `docker compose ps` should not error |
| Stale volume or inconsistent schema | `docker compose down -v` then `docker compose up -d postgres`; no data is lost because no application data exists |
| API starts but readiness is unhealthy | Check the container health (`docker compose ps`) and that `ConnectionStrings__Default` points at the running database |
| API fails to start on configuration | The message names the missing setting and never prints the credential; set it via user secrets or environment variable |
| Integration tests fail with a connection error | Ensure `ConnectionStrings__Test` points at `education_management_test`, created by the compose init script |
| `dotnet` reports an SDK above 10 | Expected with `rollForward: latestMajor`; run backend commands from `backend/` so `global.json` applies, and confirm projects still target `net10.0` |
| Database password rejected after editing `.env` | Recreate the container with `docker compose down && docker compose up -d postgres`; keep `.env` LF-only (Windows editors often write CRLF) |
| Angular build fails on Node version | Switch to Node 24 LTS (`nvm use 24`) and confirm the Angular 22 engine range |
| CI cannot restore in locked mode | Commit the regenerated lock files (`dotnet restore` then commit `packages.lock.json`) |

## 5. Definition of done and evidence

- Every command in sections 2–3 has been executed successfully, including V6 on pull request #1; V1 was executed from a detached worktree of the committed tree with warm package caches.
- The recorded versions (.NET SDK/runtime, Node, npm, Angular, PostgreSQL, Docker) are in §1.
- Any command that changed during implementation is updated here.

| Scenario | Result | Evidence |
| :--- | :--- | :--- |
| V1 | Pass with warm caches | Detached worktree of the committed tree: locked restore, build, format, 30 backend tests, `npm ci`, frontend build and 5 tests green; about 3 minutes total |
| V2 | Pass | `200 Healthy` on both probes, `no-store`, correlation header echoed/generated |
| V3 | Pass | Readiness `503` in 0.17 s, liveness `200`, readiness recovered to `200` |
| V4 | Pass (proxy/unit level) | Shell `200` with `<app-root>`, dev proxy `200 Healthy`, 5 Vitest specs green |
| V5 | Pass | `ModuleIsolationTests` failed for the injected `Scheduling → Attendance.Infrastructure` reference; reverted build and tests green |
| V6 | Pass | Green PR run 49740331305 in 1 min 23 s; warning, failing-test, format, and module-boundary probes each failed the intended step; post-revert run 49741910687 green |
| V7 | Pass | No migration folder; `information_schema` base-table count `0` |
| V8 | Pass | `.env` ignored/untracked, no `password=` match, placeholders only |
| V9 | Pass | No MediatR package; `DEF-T13` / `ADR-002` recorded as open gates |

Backend suite totals on the evidence run: **11 unit + 10 architecture + 9 integration = 30 tests passing**. Frontend: **5 tests passing**, production build succeeds.
