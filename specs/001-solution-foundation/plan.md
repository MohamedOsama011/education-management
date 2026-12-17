# Implementation Plan: Sprint 1 — Solution Foundation

**Branch**: `001-solution-foundation` (git branch: `main`) | **Date**: 2026-12-15 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/001-solution-foundation/spec.md`

**Note**: This template is filled in by the `/speckit.plan` command; its definition describes the execution workflow.

## Summary

Build the technical foundation for the Education Management SaaS modular monolith: a .NET 10 solution with the API composition root, the seven approved module projects (each with Clean Architecture folders), a shared building-blocks project, and unit/integration/architecture test projects; per-module EF Core DbContexts against one PostgreSQL 18 database with shared schema and **no migrations generated**; an Angular 22 workspace shell with a unit-test harness; a Docker Compose PostgreSQL environment; liveness/readiness health checks; the minimal cross-cutting API baseline (structured logs with correlation IDs, problem-details errors, `/api/v1` route prefix, OpenAPI); and a GitHub Actions pipeline plus Conventional Commits/GitHub Flow repository conventions.

No business entities, tables, endpoints, authentication, background jobs, or seed data are introduced. The migration-orchestration decision (`DEF-T13` / `DEF-15`) remains open, so this plan deliberately stops at DbContext and migration-ownership scaffolding. The MediatR licence gate (`ADR-002` / `ARCH-04`) remains closed until the applicable tier is verified.

## Technical Context

**Language/Version**: C# 14 on .NET 10 (LTS, supported to 2028-11-14). SDK pinned through `global.json` to `10.0.100` with `rollForward: latestMajor` (amended 2026-12-16: the bootstrap workstation carries SDK 11.0.101 only, so a stricter `latestFeature` pin cannot resolve locally; CI installs `10.0.x` explicitly and every project targets `net10.0`). TypeScript as shipped with Angular 22, on Node.js 24 LTS (maintenance support to 2028-04-30; Angular 22's supported Node range must be confirmed at scaffolding time before considering Node 26).

**Primary Dependencies**: ASP.NET Core 10 (controllers, health checks, ProblemDetails, built-in OpenAPI), EF Core 10, Npgsql EF Core provider 10, `EFCore.NamingConventions` (snake_case model convention), Serilog (`Serilog.AspNetCore`), Angular 22 (standalone components, zoneless), xUnit v3 with `Microsoft.NET.Test.Sdk` and `xunit.runner.visualstudio`, `Microsoft.AspNetCore.Mvc.Testing` (integration host), ArchUnitNET (architecture rules), `coverlet.collector` (coverage reporting only). MediatR and FluentValidation are **not** added in this sprint: MediatR is licence-gated, and validation has nothing to validate yet. FluentAssertions is deliberately avoided because of its commercial licence change; xUnit assertions are sufficient.

**Storage**: One PostgreSQL 18 database (latest minor 18.7) with a shared schema. PostgreSQL 18 is chosen over the brand-new 19.0 (released 2026-11-19) to stay within the approved "16+" baseline while avoiding a <1-month-old major. Per-module DbContext types share the database and connection; no tables, no migrations, no `EnsureCreated`, no `Database.Migrate()` call.

**Testing**: xUnit v3; unit tests (pure), integration tests against a real PostgreSQL instance via a `ConnectionStrings__Test` environment variable pointing at a dedicated `education_management_test` database, architecture tests via ArchUnitNET. Coverage is collected and published as a CI artifact with **no numeric threshold** (clarified 2026-12-15).

**Target Platform**: Linux containers for PostgreSQL and CI (`ubuntu-latest`); developer machines on Windows, macOS, or Linux with .NET 10 SDK, Node.js 24 LTS, and Docker.

**Project Type**: Web application — ASP.NET Core API plus Angular SPA in one repository, modular monolith.

**Performance Goals**: Clean checkout to running API + database + frontend shell in under 20 minutes (SC-001); readiness reports unhealthy within 5 seconds of database loss while liveness stays healthy (SC-004); CI completes a clean pull request in under 15 minutes (SC-003). No throughput or latency targets this sprint.

**Constraints**: No business schema, business endpoints, or seed data; no migration files; one shared database and schema; modules must not reference each other's Domain/Infrastructure or DbContext; warnings treated as errors; nullable reference types and analyzers on; secrets outside source control; no SQL Server types or assumptions; no microservices, brokers, event sourcing, Kubernetes, or Redis; every route, including the health probes, is under the `/api/v1` prefix.

**Scale/Scope**: 12 backend projects (1 API, 7 modules, 1 building blocks, 3 test projects), 1 Angular workspace, 1 compose service, 3 operational endpoints plus OpenAPI, 0 database tables, 0 business use cases. The 37 ERD tables remain unimplemented.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| # | Gate (constitution) | Result | Evidence / notes |
| :--- | :--- | :--- | :--- |
| 1 | I. Tenant isolation (NON-NEGOTIABLE) | PASS | No tenant-owned data, endpoint, job, or query exists yet, so nothing can leak. Architecture-test scaffolding and the module-boundary rules are established now so isolation cannot be bypassed later. Cross-tenant tests are not applicable this sprint and remain mandatory for the first tenant-owned query. |
| 2 | II. Approved decisions and document precedence | PASS (with documented deferral) | No source-of-truth document is edited by this feature. `DEF-T13`/`DEF-15` stays unresolved: the plan stops at DbContext scaffolding and creates no migration. `ADR-002` licence gate is preserved; MediatR is not added. |
| 3 | III. Modular monolith and Clean Architecture | PASS | Single solution, module projects with `Domain/`, `Application/`, `Infrastructure/` folders, API as composition root, building blocks limited to technical abstractions, no cross-module implementation references, no HTTP between modules. Enforced by architecture tests. |
| 4 | IV. Module and data ownership | PASS | One DbContext per module; no module resolves or references another module's DbContext; no tables are created, so the 37-table ownership map is untouched. No module migration history is created or edited. |
| 5 | V. PostgreSQL and migration discipline | PASS | PostgreSQL 18 with Npgsql; no SQL Server types; `snake_case` naming convention configured; `uuid`/`timestamptz`/`date`/`time`, `RESTRICT` default, and `xmin` concurrency are recorded as binding rules for the first entities. No migration is applied, so migration discipline cannot be violated. |
| 6 | VI. Data integrity and idempotency | N/A | No aggregates, constraints, or write paths exist yet. Nothing weakens the future requirements. |
| 7 | VII. Security, authentication, secrets | PASS | No auth flow is implemented, and no token, cookie, or credential logic is added. Connection strings come from environment variables or user secrets; no secret is committed. HTTPS/CSRF/CORS/MFA obligations attach to feature slices, not this sprint. |
| 8 | VIII. Privacy and legal | PASS | No real child, guardian, or student data; no consent, retention, or deletion behavior is invented. Pre-pilot legal gates are untouched. |
| 9 | IX. API contracts and quality | PASS | `/api/v1` prefix for every route, including `/api/v1/health/live` and `/api/v1/health/ready`; ProblemDetails with stable codes; generated OpenAPI; camelCase JSON; no entity exposure (no entities exist). |
| 10 | X. Testing and verification | PASS | Unit, integration, and architecture projects exist; integration tests use real PostgreSQL, not InMemory; commands are documented only after they exist; no verification is claimed without running it. |
| 11 | XI. Code quality and review | PASS | Nullable enabled, analyzers enabled, `dotnet format` enforced, warnings as errors in CI, `.editorconfig` and analyzer settings committed. |
| 12 | XII. Observability and operations | PASS | Health checks cover the database; structured logs include correlation IDs; no secrets or unnecessary PII are logged; no background-job observability is required yet. |
| 13 | XIII. Documentation, ADRs, governance | PASS | No ADR is required for choices already fixed by the architecture (stack, module boundaries). New conventions that are not in a source-of-truth document (Git workflow) are recorded as repository conventions, not as approved architecture. Commands are documented after scaffolding. |

**Gate result: PASS.** No unjustified violation. One item is tracked explicitly: the intentional project count at foundation stage.

## Project Structure

### Documentation (this feature)

```text
specs/001-solution-foundation/
├── plan.md              # This file (/speckit.plan command output)
├── research.md          # Phase 0 output (/speckit.plan command)
├── data-model.md        # Phase 1 output (/speckit.plan command)
├── quickstart.md        # Phase 1 output (/speckit.plan command)
├── contracts/           # Phase 1 output (/speckit.plan command)
│   ├── api-conventions.md
│   └── health-endpoints.md
├── checklists/
│   └── requirements.md  # /speckit.specify output
└── tasks.md             # Phase 2 output (/speckit.tasks command — NOT created by /speckit.plan)
```

### Source Code (repository root)

```text
backend/
  EducationManagement.sln
  global.json                     # SDK pin 10.0.100, rollForward: latestMajor
  Directory.Build.props           # nullable, analyzers, warnings-as-errors, deterministic build
  Directory.Packages.props        # central package management
  .editorconfig                   # backend formatting/analyzer rules
  src/
    EducationManagement.API/      # composition root, health checks, ProblemDetails, Serilog, OpenAPI, /api/v1
    EducationManagement.BuildingBlocks/
      Persistence/                # ModuleDbContext base, connection/config abstractions
      Observability/              # correlation-ID middleware
      Errors/                     # problem-details helpers and stable error codes
    EducationManagement.Modules.IdentityAccess/
      Domain/
      Application/
      Infrastructure/             # IdentityAccessDbContext (no entities, no migrations)
    EducationManagement.Modules.TenantWorkspace/
      Domain/
      Application/
      Infrastructure/
    EducationManagement.Modules.AcademicManagement/
      Domain/
      Application/
      Infrastructure/
    EducationManagement.Modules.Scheduling/
      Domain/
      Application/
      Infrastructure/
    EducationManagement.Modules.Attendance/
      Domain/
      Application/
      Infrastructure/
    EducationManagement.Modules.StudentPayments/
      Domain/
      Application/
      Infrastructure/
    EducationManagement.Modules.PlatformOperations/
      Domain/
      Application/
      Infrastructure/
  tests/
    EducationManagement.UnitTests/          # placeholder technical tests (no business logic)
    EducationManagement.IntegrationTests/   # real PostgreSQL via ConnectionStrings__Test
    EducationManagement.ArchitectureTests/  # module boundaries, forbiddances, acyclicity

frontend/                          # Angular 22 workspace (standalone, zoneless)
  angular.json
  package.json
  .editorconfig
  src/
    app/
      app.config.ts                # providers: HttpClient, environment-based API base URL
      app.routes.ts                # placeholder route only
      app.component.ts             # shell + health reachability check
      core/
        health/health.service.ts   # calls readiness, displays connectivity state
    environments/
      environment.ts               # apiBaseUrl (no secrets)

compose.yaml                       # PostgreSQL 18 + healthcheck + named volume + init script
.env.example                       # documented local variables (no real secrets)
.github/
  workflows/ci.yml
  pull_request_template.md
CONTRIBUTING.md                    # Conventional Commits + GitHub Flow
.editorconfig                      # repository-wide baseline
.gitattributes                     # line endings (LF in repo, CRLF-safe on Windows)
```

**Structure Decision**: Use the repository layout already fixed by `docs/architecture/ARCHITECTURE.md` §4 — `backend/EducationManagement.sln` with `EducationManagement.API`, `EducationManagement.Modules.<Name>` projects, `EducationManagement.BuildingBlocks`, and the three named test projects; `frontend/` is the Angular workspace root. Clean Architecture layers stay as folders inside each module project (Constitution III.2). No extra project or layer is introduced beyond the approved tree, so the module ownership map and its dependency graph remain the reference.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
| :--- | :--- | :--- |
| Twelve backend projects before any business code | Constitution III requires each module to be its own project with Clean Architecture folders; creating them now proves the boundary tests and the reference graph before code accumulates. | A single API project would be simpler but would defer the boundary enforcement that this sprint exists to establish, and would force a multi-project migration under load later. |
| `EFCore.NamingConventions` package for `snake_case` model naming | Constitution V.3 requires `snake_case`, and module DbContexts are created now; a convention removes the risk of each module hand-mapping names differently once entities arrive. | Manual per-entity naming keeps dependencies minimal but is error-prone and duplicates the same rule in seven modules; a custom convention re-implements a maintained package. |

## Phase 0 Output

`research.md` resolves every Technical Context unknown: runtime/version selection, DbContext-per-module without migrations, health-check design, correlation-ID and error-shape approach, test strategy with real PostgreSQL, architecture-test tool choice, dependency/licence review (MediatR, FluentAssertions), and CI job design.

## Phase 1 Output

- `data-model.md` — no business entities; the persistence foundation map (module → DbContext → future owned tables), the binding PostgreSQL conventions for the first entities, and the explicit "no migrations" status per module.
- `contracts/health-endpoints.md` — liveness/readiness request-response contract, status codes, and non-disclosure rules.
- `contracts/api-conventions.md` — route prefix, correlation header, problem-details schema with stable codes, and JSON conventions.
- `quickstart.md` — prerequisites, runnable validation scenarios, and the commands that must exist before documentation is finalized.

## Post-Design Constitution Re-evaluation

*Re-check after Phase 1 design.*

| Gate | Result after design | Notes |
| :--- | :--- | :--- |
| I. Tenant isolation | PASS | Design adds no tenant-owned data path; architecture tests seed the enforcement mechanism. |
| II. Precedence / decisions | PASS | No source-of-truth edits; `DEF-T13` and the MediatR licence gate remain explicit blockers inside the artifacts. |
| III. Modular monolith | PASS | Project references are API → module public surfaces → building blocks only; DbContext types stay inside their module; no HTTP between modules. |
| IV. Ownership | PASS | Each module owns its DbContext; no shared DbContext; no migrations; ownership map untouched. |
| V. PostgreSQL | PASS | Same database and schema, Npgsql, snake_case convention, no SQL Server types. |
| IX. API quality | PASS | All routes, including health probes, are under `/api/v1`. |
| X. Testing | PASS | Real PostgreSQL integration host, architecture rules, coverage reported without threshold. |
| XI. Code quality | PASS | Analyzer/warning/format gates defined in build props and CI. |
| XII. Observability | PASS | Correlation IDs and health checks designed; non-disclosure rules in the health contract. |

**Post-design gate result: PASS.**
