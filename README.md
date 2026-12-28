# Education Management SaaS — Release 1 Baseline

Multi-tenant SaaS for independent teachers in Egypt: students, academic years, groups, sessions, QR/manual attendance, optional same-subject makeup attendance, and status-only student payment tracking (`Paid`/`Unpaid`).

**Status:** Sprint 0 (documentation reconciliation) and Sprint 1 (solution foundation) are complete. Sprint 2 (teacher authentication and account foundation) is implemented backend-only: the 7 approved tables with per-module migrations applied only by the dedicated deployment-time migration runner, auth/account endpoints (public registration launch-gated and disabled by default), and a Development-only Scalar API reference at `/scalar/v1`. The Angular shell from Sprint 1 is untouched; no auth screens exist yet.

**Baseline date:** 14 December 2026

## Start here

Read the documents in this order:

| Order | Document | Authority |
| :--- | :--- | :--- |
| 1 | [`docs/product/PRD.md`](docs/product/PRD.md) | Product scope and requirements |
| 2 | [`docs/product/DOMAIN-MODEL.md`](docs/product/DOMAIN-MODEL.md) | Vocabulary, entities, and business invariants |
| 3 | [`docs/product/ERD.md`](docs/product/ERD.md) | PostgreSQL logical data model |
| 4 | [`docs/architecture/ARCHITECTURE.md`](docs/architecture/ARCHITECTURE.md) | Technical baseline and approved ADRs |
| 5 | [`docs/governance/DECISION-REGISTER.md`](docs/governance/DECISION-REGISTER.md) | Approved and deferred decisions |
| 6 | [`docs/governance/GLOSSARY.md`](docs/governance/GLOSSARY.md) | Canonical entities, statuses, and naming |
| 7 | [`docs/governance/DEFERRED-AND-LEGAL.md`](docs/governance/DEFERRED-AND-LEGAL.md) | Deferred features, unresolved items, and legal gates |
| 8 | [`docs/architecture/MODULE-OWNERSHIP-MAP.md`](docs/architecture/MODULE-OWNERSHIP-MAP.md) | Module-to-table ownership and cross-module policy |
| 9 | [`.specify/memory/constitution.md`](.specify/memory/constitution.md) | Engineering principles and quality gates |
| 10 | [`AGENTS.md`](AGENTS.md) | Working rules for human and AI contributors |

Architecture Decision Records live in [`docs/architecture/decisions/`](docs/architecture/decisions/).

The Sprint 0 completion record and recommended Sprint 1 plan are in [`docs/governance/SPRINT-0-VERIFICATION-REPORT.md`](docs/governance/SPRINT-0-VERIFICATION-REPORT.md).

## Spec-Driven Development with Spec Kit

The repository is initialized with [GitHub Spec Kit](https://github.com/github/spec-kit) 1.5.0 using the `opencode` integration and PowerShell scripts. The ratified engineering constitution remains at [`.specify/memory/constitution.md`](.specify/memory/constitution.md); Spec Kit templates, scripts, integration metadata, and the bundled SDD workflow live under `.specify/`.

Run Spec Kit commands inside OpenCode using dotted notation:

| Command | Purpose |
| :--- | :--- |
| `/speckit.constitution` | Create or amend project principles. Only an approved amendment may replace the ratified constitution. |
| `/speckit.specify` | Create or update a feature specification from a natural-language description. |
| `/speckit.clarify` | Resolve ambiguous requirements before planning. |
| `/speckit.plan` | Produce the implementation plan and design artifacts. |
| `/speckit.tasks` | Break the plan into actionable tasks. |
| `/speckit.analyze` | Check consistency across spec, plan, and tasks. |
| `/speckit.checklist` | Generate a feature-specific quality checklist. |
| `/speckit.implement` | Execute the task list. |
| `/speckit.converge` | Compare implementation with the artifacts and append remaining work. |

The first feature is [`specs/001-solution-foundation/`](specs/001-solution-foundation/spec.md) for the Sprint 1 solution foundation. It contains the specification, a requirements checklist, the implementation plan, research decisions, the persistence design, API contracts, a quickstart validation guide, and an ordered task list. Spec Kit artifacts do not override the PRD, Domain Model, ERD, Architecture, Decision Register, or Constitution. If a generated artifact conflicts with the approved baseline or requests a deferred/legally blocked feature, stop and report it.

The Specify CLI is installed with `uv tool`:

```powershell
uv tool install specify-cli==1.5.0
& "$env:USERPROFILE\.local\bin\specify.exe" version
& "$env:USERPROFILE\.local\bin\specify.exe" integration status
```

If `%USERPROFILE%\.local\bin` is already on `PATH`, the shorter `specify` command works.

## Precedence

1. **PRD** governs product scope and requirements.
2. **Domain Model** governs vocabulary, entities, and invariants.
3. **ERD** governs the logical data model within the approved product/domain.
4. **Architecture** governs technical implementation within those constraints.
5. An approved decision is binding only after it is propagated to every affected document.

No document silently overrides another. Report conflicts instead of guessing.

## Repository layout

```text
.
|-- AGENTS.md
|-- CONTRIBUTING.md
|-- README.md
|-- compose.yaml
|-- .env.example
|-- .github/
|   |-- pull_request_template.md
|   `-- workflows/ci.yml
|-- .specify/            # Constitution, Spec Kit templates, scripts, workflow
|-- .opencode/commands/  # Spec Kit slash commands for OpenCode
|-- docs/                # Product, architecture, and governance baseline
|-- specs/               # Feature specifications and plans
|-- backend/
|   |-- global.json
|   |-- Directory.Build.props
|   |-- Directory.Packages.props
|   |-- EducationManagement.sln
|   |-- src/
|   |   |-- EducationManagement.API/
|   |   |-- EducationManagement.BuildingBlocks/
|   |   `-- EducationManagement.Modules.{IdentityAccess,TenantWorkspace,AcademicManagement,Scheduling,Attendance,StudentPayments,PlatformOperations}/
|   `-- tests/
|       |-- EducationManagement.UnitTests/
|       |-- EducationManagement.IntegrationTests/
|       `-- EducationManagement.ArchitectureTests/
|-- docker/postgres/init/01-databases.sql
`-- frontend/
```

Each module project has `Domain/`, `Application/`, and `Infrastructure/` folders and exactly one DbContext. The API is the only composition root.

## Build and test

Prerequisites: .NET SDK 10 (pinned in `backend/global.json`), Node.js 24 with npm, and Docker Desktop or Docker Engine with Compose v2. No production credential or real student data is needed or permitted.

### Local database

```powershell
Copy-Item .env.example .env      # set POSTGRES_PORT if 5432 is already in use
docker compose up -d postgres
docker compose ps                # expect the postgres service to report healthy
```

`docker/postgres/init/01-databases.sql` creates both `education_management` and `education_management_test`. Connection strings are never committed; supply them through environment variables or user secrets.

### Backend

Run these from `backend/` so `global.json` applies:

```powershell
cd backend
dotnet restore EducationManagement.sln --locked-mode
dotnet build EducationManagement.sln --no-restore -warnaserror
dotnet format EducationManagement.sln --verify-no-changes --no-restore

# Unit and architecture tests (no database needed)
dotnet test EducationManagement.sln --filter "Category!=Integration"

# Integration tests (need the test database created by the compose init script)
$env:ConnectionStrings__Test = "Host=localhost;Port=<POSTGRES_PORT>;Database=education_management_test;Username=<user>;Password=<password>"
dotnet test EducationManagement.sln --filter "Category=Integration"
```

### Run the API and the shell

```powershell
# 1) Apply the approved migrations (deployment-time runner only; the API never
#    migrates at startup). Optionally set MIGRATION_PLAN_CODE / MIGRATION_PLAN_NAME
#    to provision the single approved plans row - values are never invented.
$env:ConnectionStrings__Default = "Host=localhost;Port=<POSTGRES_PORT>;Database=education_management;Username=<user>;Password=<password>"
dotnet run --project tools/EducationManagement.MigrationRunner

# 2) Run the API. It validates ConnectionStrings:Default, Auth:Jwt:* and
#    Cors:AllowedOrigins:* at startup (failures never echo values). In
#    Development these may come from user secrets instead of env vars:
#      dotnet user-secrets set "ConnectionStrings:Default" "<same connection string>"
#      dotnet user-secrets set "Auth:Jwt:Issuer" "<issuer>"
#      dotnet user-secrets set "Auth:Jwt:Audience" "<audience>"
#      dotnet user-secrets set "Auth:Jwt:SigningKey" "<secret-at-least-32-bytes>"
#      dotnet user-secrets set "Cors:AllowedOrigins:0" "http://localhost:4200"
dotnet run --project src/EducationManagement.API     # http://localhost:5080
# Development-only API reference: http://localhost:5080/scalar/v1

cd ../frontend
npm ci
npm start                                           # http://localhost:4200
```

The Angular development server proxies `/api` to `http://localhost:5080` (`frontend/proxy.conf.json`). The API still enforces a strict exact-origin CORS allow-list (`Cors:AllowedOrigins`); the frontend origin must be listed there (in Development, `http://localhost:4200` is accepted). Health probes are `GET /api/v1/health/live` and `GET /api/v1/health/ready`; both return `text/plain` `Healthy` or `Unhealthy`, readiness returns `503` when PostgreSQL is unreachable within 5 seconds, and both respond with `Cache-Control: no-store`.

### Frontend checks

```powershell
cd frontend
npm run build
npm test -- --watch=false
```

### Notes and known deviations

- The bootstrap machine has SDK 11.0.101 and no SDK 10 band, so `backend/global.json` pins `10.0.100` with `rollForward: latestMajor`; CI installs `10.0.x` explicitly. The deviation is recorded as an approved amendment in `plan.md` §Technical Context and `research.md` §R1. All projects target `net10.0` and run on the .NET 10 runtime.
- NuGet lock files are committed (`RestorePackagesWithLockFile`); CI restores with `--locked-mode`. Regenerate and commit them when a package version changes.
- Migration orchestration is resolved (`DEF-T13` / `DEF-15`): per-module migrations live in each module's `Migrations/` folder (shared `public` schema) and are applied only by `tools/EducationManagement.MigrationRunner` in ownership-map order under a shared advisory lock — never at API startup and with no runtime DDL. The evolved guard test still rejects `EnsureCreated(`, API-startup `Database.Migrate(`, runtime DDL, `AspNet*` tables, and unapproved migration locations/orders under `backend/src`. `DEF-T15` (Arabic/RTL) remains deferred, and MediatR stays out until the `ADR-002` licence tier is verified.

### Troubleshooting

| Symptom | Resolution |
| :--- | :--- |
| Port 5432 already in use | Set `POSTGRES_PORT` in `.env`, restart the service, and use the same port in both connection strings |
| Docker daemon not running | Start Docker Desktop/Engine; `docker compose ps` should not error |
| Stale volume or inconsistent state | `docker compose down -v` then `docker compose up -d postgres`, then re-run the migration runner; the local volume holds only synthetic development data, which this reset discards |
| API fails to start with a configuration error | The message names the missing setting (`ConnectionStrings__Default`, `Auth:Jwt:*`, or `Cors:AllowedOrigins`) and never prints the value; set it via env var or user secrets (Development) and restart |
| Readiness is `503` | Check `docker compose ps`, the container health, and that `ConnectionStrings__Default` points at the running database |
| Integration tests fail with a connection error | Ensure `ConnectionStrings__Test` points at `education_management_test`, created by the compose init script |
| `dotnet` cannot find SDK 10 | Run backend commands from `backend/` so `global.json` applies, or install an SDK 10 band |
| Angular build fails on Node version | Switch to Node 24 LTS and confirm the Angular 22 engine range |
| CI cannot restore in locked mode | Regenerate the lock files with `dotnet restore` and commit `packages.lock.json` |

## Legal and privacy guardrail

Student and guardian data are children's personal data. Do not onboard real children or guardians, import real student lists, or issue real QR cards until the pre-pilot legal gates (`LEGAL-01`–`LEGAL-12`) are complete. Use synthetic or anonymized data for demos and testing. Engineering must not invent consent, retention, deletion, DPIA, or data-residency rules.

## Release 1 boundaries

- Student payment tracking is `Paid`/`Unpaid` only. No amounts, balances, installments, arrears, receipts, accounting, or payment gateway.
- `PaymentCycle` is `Monthly` or `PerSession`; there is no `None`.
- Makeup attendance requires the same Tenant and same Subject. Cross-group makeup payment rules are outside Release 1.
- Subscription lifecycle (`Trial`, `Active`, `GracePeriod`, `ReadOnly`), Tenant access state (`Full`, `ReadOnly`, `Suspended`), and suspension records (`Admin`, `OwnerPause`) are separate. There is no `Cancelled` subscription status.
- Platform Admin is a separate platform-level principal with MFA. Support access requires an explicit, purpose-bound, time-limited Teacher grant and is audited.
- Release 1 excludes microservices, external brokers, event sourcing, Kubernetes, and mandatory Redis. The approved direction is a modular monolith on PostgreSQL 16+ with EF Core/Npgsql.

## Next step

Sprint 1 is implemented and validated, including a green CI run and the failure-scenario probes on pull request [#1](https://github.com/MohamedOsama011/education-management/pull/1); its task list at [`specs/001-solution-foundation/tasks.md`](specs/001-solution-foundation/tasks.md) is complete. Sprint 2 is implemented and converged (`/speckit.converge`: no remaining gaps, 83/83 tasks): see [`specs/002-teacher-auth-foundation/quickstart.md`](specs/002-teacher-auth-foundation/quickstart.md) for gate evidence. Public registration remains disabled by default until the `DEF-08`/`DEF-T06` manual-recovery SOP and operator identity are actually available, and MediatR stays out until the `ADR-002` licence tier is verified. Do not start Sprint 3 or bypass deferred/legal gates without an explicit instruction and a new Spec Kit feature cycle.

## Quick links

- Contributor conventions: [`CONTRIBUTING.md`](CONTRIBUTING.md)
- Sprint 1 validation guide and observed evidence: [`specs/001-solution-foundation/quickstart.md`](specs/001-solution-foundation/quickstart.md)
- Sprint 2 validation guide and observed gate evidence: [`specs/002-teacher-auth-foundation/quickstart.md`](specs/002-teacher-auth-foundation/quickstart.md)
- Engineering constitution: [`.specify/memory/constitution.md`](.specify/memory/constitution.md)
