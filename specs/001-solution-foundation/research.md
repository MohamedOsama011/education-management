# Phase 0 Research — Sprint 1 Solution Foundation

**Feature**: `specs/001-solution-foundation/spec.md` | **Date**: 2026-12-15

Each decision below resolves a Technical Context unknown, a dependency choice, or an integration pattern. Approved constraints from `docs/architecture/ARCHITECTURE.md` and `.specify/memory/constitution.md` are not re-opened here.

---

## R1. Runtime and framework versions

**Decision**: .NET 10 (LTS) with C# 14; Angular 22; Node.js 24 LTS; PostgreSQL 18 (latest minor).

**Rationale**:
- .NET 10 is the current LTS line (released 2025-11-11, supported to 2028-11-14). .NET 8 and .NET 9 both reached end of support on 2026-11-10, and .NET 11 is an STS release from 2026-11-10. Choosing .NET 10 satisfies "supported stable version at implementation time" (ARCHITECTURE §3) with the longest supported window.
- Angular 22 (released 2026-06-03) is the current stable line with active support to 2027-12-03 and LTS to 2028. Angular 21 is security-fix only; Angular 20 is end-of-life.
- Node.js 24 is a maintenance LTS line supported to 2028-04-30 and was the Active LTS line when Angular 22 shipped, so it is the low-risk runtime. Node.js 26 is the Active LTS line but its support in Angular 22's engine range must be verified before adopting it.
- PostgreSQL 18 is a mature major (18.7) inside the approved "16+" baseline. PostgreSQL 19.0 was released 2026-11-19 and is under one month old.

**Alternatives considered**:
- .NET 11 (STS): shorter support window and released one month ago; rejected.
- Angular 21: only security fixes; rejected for a new workspace.
- Node.js 26: longest runway but unverified against Angular 22 engines; rejected until verified.
- PostgreSQL 19.0: newest features but too new for a foundation that other sprints depend on; rejected. 16 was rejected as close to its end-of-life window relative to 18.

**Follow-up at scaffolding**: confirm the chosen Node major against the Angular 22 `engines` field; if Node 26 is listed, it may be adopted in place of 24.

**Implementation note (2026-12-16)**: Node 24.15.0 satisfies the Angular 22 engine range and was used for the workspace. The bootstrap workstation has SDK 11.0.101 but no SDK 10 band, so `backend/global.json` pins `10.0.100` with `rollForward: latestMajor`; every project still targets `net10.0` and runs on the installed 10.0.16 runtime. This deviation was accepted as an approved plan amendment on 2026-12-16 (`plan.md` §Technical Context) rather than as a future revisit, because CI installs `10.0.x` explicitly through `actions/setup-dotnet`.

---

## R2. Solution and module project structure

**Decision**: Follow `ARCHITECTURE.md` §4 exactly — `EducationManagement.API`, `EducationManagement.Modules.<Name>` for the seven modules, `EducationManagement.BuildingBlocks`, and the three named test projects. Clean Architecture layers are folders inside each module project. Central package management via `Directory.Packages.props`; shared compiler/analyzer settings via `Directory.Build.props`.

**Rationale**: The structure is already approved and the constitution requires folder-per-layer inside each module. Central package management keeps 12 projects on one version set and makes the licence review auditable in a single file.

**Alternatives considered**: Separate Domain/Application/Infrastructure projects per module (rejected by Constitution III.2); a single project with folders (rejected by III.1/III.6 and the ownership model).

---

## R3. Per-module DbContext without migrations

**Decision**: Each module exposes exactly one `DbContext` derived from a shared `ModuleDbContext` base in `EducationManagement.BuildingBlocks.Persistence`. All contexts point at the same database and connection string but are registered and resolved independently. No entities are configured, no `OnModelCreating` entity mappings exist, no `Database.Migrate()` or `EnsureCreated()` is called, and no migration files are generated. The migrations-history table name per module is **not** fixed in this sprint; it belongs to the `DEF-T13` resolution.

**Rationale**: It delivers the requested "foundation for independent module DbContexts" without pre-empting the unresolved orchestration decision, and it lets architecture tests prove that no module can resolve another module's context. Deferring the history-table naming avoids inventing part of the orchestration design.

**Alternatives considered**:
- Generate empty baseline migrations now: contradicts the Sprint 0 report and the clarified spec; requires an explicit governance override.
- One shared application DbContext: violates Constitution IV.2 and the module isolation rules.
- `EnsureCreated()` for a smoke schema: creates schema outside migration discipline and would hide the missing orchestration decision.

**Verification**: an architecture test asserts that each module has its own `DbContext` subtype and that no module references another module's context type.

---

## R4. Database connectivity and health checks

**Decision**: Use ASP.NET Core health checks with two endpoints — `/api/v1/health/live` (process liveness, no dependency checks) and `/api/v1/health/ready` (database check). The database check uses a custom `IHealthCheck` over a singleton `NpgsqlDataSource` with a 5-second timeout. Responses use the default plain-text writer (`Healthy`/`Unhealthy`) with no exception details, and the health pipeline is configured not to write exception messages or stack traces. Both probes sit inside the `/api/v1` route group so no route is exempt from Constitution IX.1.

**Rationale**: `NpgsqlDataSource` is already required for the EF Core provider, so a small custom check avoids another community dependency. Plain-text responses disclose nothing beyond health state. A 5-second timeout matches SC-004.

**Alternatives considered**:
- `AspNetCore.HealthChecks.NpgSql`: fewer lines of code, but an extra community package for a check that is a few lines.
- Health checks inside `/api/v1`: rejected because probes would inherit API versioning.
- Returning JSON detail payloads: rejected because readiness detail can leak connection metadata.

---

## R5. Structured logging and correlation IDs

**Decision**: Serilog with a bootstrap logger, console sink, and JSON formatting outside Development. A correlation-ID middleware reads `X-Correlation-ID`, validates length and character set, generates a UUID when absent, pushes it into the log context and response header, and is included in every request log line. Logs never include connection strings, tokens, cookies, or request bodies containing personal data.

**Rationale**: Constitution XII.1 requires correlation IDs in structured logs; Serilog is the approved logging library. Header-based correlation is the simplest mechanism that also works through the Angular shell.

**Alternatives considered**: `Activity.TraceId`/OpenTelemetry only (correct but heavier than this sprint needs); no correlation middleware (violates XII.1).

---

## R6. Error contract

**Decision**: `AddProblemDetails()` plus an exception handler producing RFC 9457 problem details with `type`, `title`, `status`, `detail`, `instance`, and an extension `code` carrying a stable machine-readable value. Unknown failures return `500` with a generic detail; stack traces and exception messages are never sent to clients. A health/error test verifies the shape and the absence of internals.

**Rationale**: Constitution IX.4 requires ProblemDetails with a stable error code; the extension property keeps the code stable while `type` stays a URI.

**Alternatives considered**: Custom error envelope (rejected: not ProblemDetails); `BadRequest(string)` (rejected: no stable code, leaks detail).

---

## R7. API documentation and routing

**Decision**: Built-in .NET OpenAPI document generation, exposed only in Development at `/openapi/v1.json`. All routes, including the health probes, are grouped under `/api/v1`. JSON uses camelCase with ISO 8601 timestamps.

**Rationale**: Constitution IX.1/IX.7 require versioned routes and maintained OpenAPI. The built-in generator avoids the Swashbuckle dependency and the .NET 9+ template direction already uses it.

**Alternatives considered**: Swashbuckle + Swagger UI (extra dependency and UI surface not needed this sprint); Scalar UI (nice, but not required to satisfy "documentation available").

---

## R8. Test strategy with real PostgreSQL

**Decision**: Three xUnit v3 projects. Integration tests use `WebApplicationFactory` against the API and a real PostgreSQL instance selected by `ConnectionStrings__Test`; locally the database is created by the compose init script, in CI by a GitHub Actions service container. Tests create and drop their own schema objects per run and never depend on a pre-migrated schema. No Testcontainers dependency.

**Rationale**: Constitution V.11/X.3 forbid InMemory-only verification. An environment-variable connection string works identically locally and in CI without adding a container-orchestration library to the test code. Since no tables exist this sprint, integration tests verify connectivity, provider behavior, and readiness degradation rather than persistence.

**Alternatives considered**: Testcontainers (robust, but another dependency and slower local startup); EF Core InMemory (explicitly disallowed); SQLite (provider divergence).

---

## R9. Architecture tests

**Decision**: ArchUnitNET as a test-only dependency, enforcing: no module references another module's `Domain`/`Infrastructure`; no module references another module's `DbContext`; API references module public surfaces only; BuildingBlocks references no module; no dependency cycles; every module has `Domain`, `Application`, `Infrastructure` types; every module declares exactly one `DbContext`.

**Rationale**: ArchUnitNET is actively maintained and expresses these rules with readable fluent assertions. The rules are the exact set in Constitution III and the ownership map.

**Alternatives considered**: NetArchTest.Rules (viable but less actively maintained); hand-written reflection tests (no dependency, but re-implements a rule engine that will grow).

---

## R10. CI pipeline design

**Decision**: One GitHub Actions workflow with two jobs on `ubuntu-latest`:
1. **backend** — setup-dotnet 10.0.x, `dotnet restore` (locked mode after T042 commits the lock files), `dotnet build -warnaserror`, `dotnet format --verify-no-changes`, PostgreSQL 18 service container, a step that creates `education_management_test` and exports `ConnectionStrings__Test` before the tests, `dotnet test` with `--collect:"XPlat Code Coverage"`, coverage artifact upload.
2. **frontend** — setup-node 24, `npm ci`, `npm run build`, `npm test -- --watch=false --browsers=ChromeHeadless`.

Runs on `pull_request` and pushes to `main`. No coverage threshold. No secret-scanning action (clarified as out of scope).

**Rationale**: Two jobs give fast, unambiguous failure signals; a service container is the least surprising way to provide PostgreSQL in CI; `--locked-mode` with committed lock files makes restores reproducible.

**Alternatives considered**: One combined job (simpler YAML, slower feedback and muddier failure attribution); a build matrix (no platform requirement this sprint).

---

## R11. Build and formatting gates

**Decision**: `Directory.Build.props` sets `Nullable=enable`, `TreatWarningsAsErrors=true`, `EnforceCodeStyleInBuild=true`, `AnalysisLevel=latest`, `Deterministic=true`. `.editorconfig` defines naming and formatting; `dotnet format` verifies it in CI. NuGet lock files are committed and restores run in locked mode.

**Rationale**: Directly implements Constitution XI.1–XI.3 and prevents "warning debt" from day one.

**Alternatives considered**: Warnings-as-errors only in CI (local builds would drift); StyleCop analyzers (extra ruleset with no stated need).

---

## R12. Local environment and configuration

**Decision**: `compose.yaml` runs `postgres:18-alpine` with a named volume, a `pg_isready` healthcheck, a configurable host port (`POSTGRES_PORT`, default 5432), and an init script that creates `education_management` and `education_management_test`. `.env.example` documents variables; `.env` is ignored. The API reads `ConnectionStrings__Default`; missing configuration fails startup with a clear, non-sensitive message. The API development URL is fixed at `http://localhost:5080`. User secrets are the local-development path; no secret is committed.

**Rationale**: Satisfies FR-008 and the edge cases for port conflicts and resets while keeping credentials out of source control.

**Alternatives considered**: Hard-coded credentials in compose (rejected: secret in source); SQL Server container (rejected by the approved stack).

---

## R13. Angular workspace foundation

**Decision**: Angular 22 standalone, zoneless workspace at `frontend/`, one placeholder route, environment files supplying `apiBaseUrl`, a `HealthService` that calls `/api/v1/health/ready`, and a shell component that renders connectivity state. Unit tests use the CLI's default runner with a small number of placeholder specs. No routing guards, auth, state library, or business components.

**Rationale**: Proves the shell, the API connection, and the test harness without inventing UI. Environment files keep the API base URL out of code.

**Alternatives considered**: Deferring the workspace (excluded by clarification); adding NgRx or a UI kit (unjustified for a placeholder).

---

## R14. Dependency and licence review

**Decision**:
- MediatR — **not added**. `ADR-002`/`ARCH-04` require licence-tier verification first; MediatR 13+ is dual-licensed (RPL-1.5 or commercial) while 12.5.0 and earlier are Apache-2.0. If verification completes later, registration may be added with no handlers.
- FluentValidation — **not added**; no request models exist to validate.
- FluentAssertions — **avoided**; version 8+ requires a paid licence for commercial use. xUnit assertions cover the need.
- Serilog, EFCore.NamingConventions, ArchUnitNET, coverlet — permissive licences (Apache-2.0/MIT/Apache-2.0/MIT respectively); confirm each package's licence text at restore time.
- Policy: no licence keys or licence files in the repository; central package management makes the full dependency set reviewable in one file.

**Rationale**: Prevents a silent commercial-licence obligation in a repository that will become a product, and keeps the approved-stack boundary intact.

**Alternatives considered**: Adding MediatR 12.5.0 now to avoid the gate (rejected: an explicit architecture decision governs this, and the plan must not pre-empt it).

---

## R15. Git workflow and repository hygiene

**Decision**: Conventional Commits with GitHub Flow, confirmed in the 2026-12-15 clarification. `CONTRIBUTING.md` documents `NNN-short-name` branches, commit types and scopes, the pull-request template, squash merge, and required checks. `.gitattributes` normalizes text to LF in the repository; `.editorconfig` holds editor defaults. Branch protection is documented as a repository setting because it cannot be enforced from committed files.

**Rationale**: The user requested Git conventions; the convention must match the Spec Kit `NNN-feature` directory naming and stay short-lived for a small team.

**Alternatives considered**: GitFlow (ceremony without a release-train need); trunk-based with no branch naming (would weaken traceability to spec directories); free-form messages (rejected: no reviewable history).

---

## R16. Open risks and gated items

| Risk / gate | Impact | Handling |
| :--- | :--- | :--- |
| `DEF-T13` / `DEF-15` migration orchestration unresolved | Blocks migration generation and any schema bringing-up task | Plan and tasks stop at DbContext scaffolding; no migration file is created. Resolution is an architecture decision, not an implementation guess. |
| MediatR licence tier unverified | Blocks adding MediatR | Not added; the licence check is a prerequisite recorded for the first slice that needs commands. |
| Angular 22 / Node 24 engine compatibility | Could force a Node major change | Verify `engines` at scaffolding; the plan's runtime choice is otherwise unaffected. |
| PostgreSQL 19 availability | Tempting "newest" choice | Deliberately using 18.7; revisit after 19.1 and managed-service support. |
| Integration tests without tables | Limited persistence coverage this sprint | Explicitly scoped: tests verify connectivity, provider wiring, and readiness behavior; table-level tests arrive with the first entities. |

### Gate verification record (2026-12-16)

- **Migration gate (`DEF-T13` / `DEF-15`)**: still unresolved. No `Migrations/` folder exists under `backend/src`; no `DbSet<`, `EnsureCreated(`, or `Database.Migrate(` call exists in source. `NoMigrationsGuardTests` fails the build if any of them reappears, and `DbContextRegistrationTests` asserts zero base tables in the `public` schema. The first sprint that needs schema must resolve `DEF-T13` before adding a migration.
- **MediatR gate (`ADR-002` / `ARCH-04`)**: licence tier still unverified. No MediatR package appears in `Directory.Packages.props` or any project; no licence file was added. Resolve before the first command/handler slice.
- **Node engine check**: Node 24.15.0 accepted by Angular 22.3.1; no change needed.
- **PostgreSQL version**: `postgres:18-alpine` reports 18.7 and is the version used for every evidence run.
- **SDK pin deviation**: `rollForward: latestMajor` (see §R1 implementation note) is the only deviation from this plan; it does not change the target framework.
- **Deferred/legal gates**: no consent, retention, deletion, QR, suspension, schedule-conflict, or session-generation behavior was implemented or invented. No real children's data was processed; the test database contains no application tables and no seed data.
