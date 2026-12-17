# Tasks: Sprint 1 — Solution Foundation

**Input**: Design documents from `specs/001-solution-foundation/`

**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/

**Tests**: Included — the specification explicitly requires unit, integration, and architecture test projects (FR-011), and Constitution X makes tests part of the feature. Test tasks appear inside the story they verify.

**Organization**: Tasks are grouped by user story so each story can be implemented and validated independently.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1–US4)
- Every task names the exact file or directory it produces or verifies

## Path Conventions

Web application layout from `plan.md`:

- Backend: `backend/src/`, `backend/tests/`
- Frontend: `frontend/`
- Repository root: `compose.yaml`, `.github/`, `.env.example`

## Guardrails for every task

- **No migrations**: do not run `dotnet ef migrations add`, do not create a `Migrations/` folder, do not call `EnsureCreated()` or `Database.Migrate()`. `DEF-T13` / `DEF-15` is unresolved (`data-model.md` §2 rules 4–6).
- **No MediatR**: the `ADR-002` licence tier is not verified; do not add the package or a licence file.
- **No business code**: no entity, table, business endpoint, or seed data (`spec.md` FR-017).

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Repository and build scaffolding that every story depends on.

- [X] T001 Create the backend solution skeleton at `backend/EducationManagement.sln` with `backend/src/` and `backend/tests/` directories
- [X] T002 [P] Pin the .NET 10 SDK in `backend/global.json` (`rollForward: latestFeature`) per `research.md` R1
- [X] T003 [P] Create `backend/Directory.Build.props` with `Nullable=enable`, `TreatWarningsAsErrors=true`, `EnforceCodeStyleInBuild=true`, `AnalysisLevel=latest`, deterministic builds, and `RestorePackagesWithLockFile=true`
- [X] T004 [P] Create `backend/Directory.Packages.props` with central package versions for EF Core 10, Npgsql EF provider 10, `EFCore.NamingConventions`, Serilog, xUnit v3, `Microsoft.AspNetCore.Mvc.Testing`, ArchUnitNET, coverlet, and `Microsoft.AspNetCore.OpenApi`; record the resolved versions
- [X] T005 [P] Create `.editorconfig` at the repository root and `backend/.editorconfig` with naming, formatting, and analyzer severity rules per `research.md` R11
- [X] T006 [P] Create `.gitattributes` normalizing text files to LF per `research.md` R15
- [X] T007 [P] Extend `.gitignore` for `bin/`, `obj/`, `node_modules/`, `coverage/`, `.env`, `*.user`, and local secret files
- [X] T008 [P] Create `.env.example` documenting `POSTGRES_PORT`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, and `POSTGRES_DB` placeholders only

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Project graph, API host, and cross-cutting baseline required before any story can be validated.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

- [X] T009 Create the seven module projects under `backend/src/EducationManagement.Modules.{IdentityAccess,TenantWorkspace,AcademicManagement,Scheduling,Attendance,StudentPayments,PlatformOperations}/`, each with `Domain/`, `Application/`, and `Infrastructure/` folders per `plan.md` project structure
- [X] T010 [P] Create `backend/src/EducationManagement.BuildingBlocks/` with `Persistence/`, `Observability/`, and `Errors/` folders
- [X] T011 [P] Create `backend/tests/EducationManagement.UnitTests/`, `EducationManagement.IntegrationTests/`, and `EducationManagement.ArchitectureTests/` projects with xUnit v3 and the packages from T004
- [X] T012 Add project references and solution entries in `backend/EducationManagement.sln` and the affected `*.csproj` files: API → the seven modules and BuildingBlocks; each module → BuildingBlocks; UnitTests → all modules and API; IntegrationTests → API; ArchitectureTests → all backend projects
- [X] T013 Define the module registration contract `IModuleRegistration` in `backend/src/EducationManagement.BuildingBlocks/Modules/IModuleRegistration.cs` so the API composes modules without touching their internals (Constitution III.6)
- [X] T014 Create the API host in `backend/src/EducationManagement.API/Program.cs` with startup configuration validation: a missing or unparseable `ConnectionStrings__Default` fails startup with a message naming the setting and no credential value (`data-model.md` §5). Also create `backend/src/EducationManagement.API/Properties/launchSettings.json` with the development URL `http://localhost:5080` that `quickstart.md` uses
- [X] T015 Implement `ModuleDbContext` in `backend/src/EducationManagement.BuildingBlocks/Persistence/ModuleDbContext.cs` with the `snake_case` naming convention applied, no `DbSet` properties, and no schema-creation call (`data-model.md` §2 rules 3–5, §4 naming and key conventions)
- [X] T016 Configure Serilog bootstrap logging and request logging in `backend/src/EducationManagement.API/Program.cs` plus `appsettings.json`/`appsettings.Development.json`, excluding bodies, credentials, and personal data (`research.md` R5)
- [X] T017 Implement correlation-ID middleware in `backend/src/EducationManagement.BuildingBlocks/Observability/CorrelationIdMiddleware.cs` honoring `contracts/api-conventions.md` §Correlation (1–64 chars, `[A-Za-z0-9._-]`, generate when absent)
- [X] T018 Implement problem-details error handling in `backend/src/EducationManagement.BuildingBlocks/Errors/` with stable error codes and no exception leakage, per `contracts/api-conventions.md` §Error response shape
- [X] T019 Configure the `/api/v1` route group and Development-only OpenAPI document at `/openapi/v1.json` in `backend/src/EducationManagement.API/Program.cs`, with the health probes mapped inside the same versioned group (`contracts/api-conventions.md` §Base path)
- [X] T020 Add unit tests for correlation-ID validation and the error-shape mapper in `backend/tests/EducationManagement.UnitTests/Observability/CorrelationIdTests.cs` and `backend/tests/EducationManagement.UnitTests/Errors/ProblemDetailsTests.cs` (SC-010)

**Checkpoint**: Solution builds with warnings-as-errors; the API host starts and refuses invalid configuration.

---

## Phase 3: User Story 1 — Run the foundation locally (Priority: P1) 🎯 MVP

**Goal**: A developer can start PostgreSQL, run the API, call health endpoints, and serve the Angular shell that reaches the API.

**Independent Test**: From a clean checkout, `docker compose up -d postgres` plus `dotnet run` yields `200 Healthy` on `/api/v1/health/live` and `/api/v1/health/ready`; stopping PostgreSQL makes readiness `503` within 5 seconds while liveness stays `200`; the shell loads on port 4200 and reports connectivity.

### Implementation for User Story 1

- [X] T021 [US1] Create `compose.yaml` with a `postgres` service on `postgres:18-alpine`, `POSTGRES_PORT` mapping, named volume, `pg_isready` healthcheck, and `docker/postgres/init/01-databases.sql` creating `education_management` and `education_management_test` (`research.md` R12, FR-008)
- [X] T022 [P] [US1] Register the `NpgsqlDataSource` singleton and database health check wiring in `backend/src/EducationManagement.API/Program.cs` reading `ConnectionStrings__Default` (`data-model.md` §5)
- [X] T023 [P] [US1] Map `/api/v1/health/live` in `backend/src/EducationManagement.API/Health/LivenessEndpoint.cs` with no dependency checks and no-store caching (`contracts/health-endpoints.md` §GET /api/v1/health/live)
- [X] T024 [US1] Map `/api/v1/health/ready` in `backend/src/EducationManagement.API/Health/ReadinessEndpoint.cs` using the 5-second database probe with the plain-text writer and no detail leakage (`contracts/health-endpoints.md` §GET /api/v1/health/ready)
- [X] T025 [US1] Add integration tests in `backend/tests/EducationManagement.IntegrationTests/Health/HealthEndpointsTests.cs` asserting healthy responses, the 503-within-5-seconds behavior against an unreachable port, and absence of connection detail in bodies (`quickstart.md` V2–V3). Each test is tagged `[Trait("Category", "Integration")]` so the `quickstart.md` filters select it
- [X] T026 [US1] Scaffold the Angular 22 workspace in `frontend/` with standalone components, zoneless change detection, and no business route (`research.md` R13). Then add `frontend/.editorconfig` consistent with the repository baseline
- [X] T027 [P] [US1] Add `frontend/src/environments/environment.ts` with `apiBaseUrl` and `frontend/proxy.conf.json` wired into `frontend/angular.json` so the dev server proxies `/api` to the API
- [X] T028 [US1] Implement the placeholder shell in `frontend/src/app/app.component.ts`, `frontend/src/app/app.routes.ts`, `frontend/src/app/app.config.ts`, and `frontend/src/app/core/health/health.service.ts`, calling `/api/v1/health/ready` and rendering reachable/unreachable state
- [X] T029 [P] [US1] Add unit specs for the shell and `HealthService` in `frontend/src/app/app.component.spec.ts` and `frontend/src/app/core/health/health.service.spec.ts`
- [X] T030 [US1] Document prerequisites, start/stop/reset, API run, and frontend run in `README.md` after the commands exist (FR-016), then execute `quickstart.md` V1–V4 and record the observed results

**Checkpoint**: User Story 1 is fully functional and testable on its own.

---

## Phase 4: User Story 2 — Add code without crossing module boundaries (Priority: P1)

**Goal**: Each module owns its persistence configuration and its own DbContext, and automated architecture checks reject cross-module implementation and DbContext access.

**Independent Test**: Every module has `Domain/`, `Application/`, `Infrastructure/`, and exactly one DbContext; a deliberately introduced reference to another module's implementation or DbContext fails the architecture tests; no migration file, `DbSet`, or `EnsureCreated`/`Migrate` call exists.

### Implementation for User Story 2

- [X] T031 [P] [US2] Create the seven module DbContexts (for example `backend/src/EducationManagement.Modules.IdentityAccess/Infrastructure/IdentityAccessDbContext.cs`) deriving from `ModuleDbContext`, with no entities and no `DbSet`, per `data-model.md` §2 table and rules 1–3
- [X] T032 [US2] Implement each module's `Add<Module>Module` registration method wiring its DbContext to the shared connection without `EnsureCreated` or `Migrate`, per `data-model.md` §2 rules 4–6
- [X] T033 [P] [US2] Add architecture tests in `backend/tests/EducationManagement.ArchitectureTests/ModuleIsolationTests.cs` rejecting references from one module to another module's `Domain`/`Infrastructure` types (Constitution III.7)
- [X] T034 [P] [US2] Add architecture tests in `backend/tests/EducationManagement.ArchitectureTests/BoundaryTests.cs` covering no cross-module DbContext use, API-only composition root references, BuildingBlocks purity, and no dependency cycles (Constitution III.6, III.8, III.12)
- [X] T035 [P] [US2] Add structural tests in `backend/tests/EducationManagement.ArchitectureTests/StructureTests.cs` asserting each module contains the three Clean Architecture folders and exactly one DbContext subtype
- [X] T036 [US2] Add integration tests in `backend/tests/EducationManagement.IntegrationTests/Persistence/DbContextRegistrationTests.cs` resolving all seven contexts and asserting `information_schema` reports zero application tables in the `public` schema (`data-model.md` §7). Each test is tagged `[Trait("Category", "Integration")]` so the `quickstart.md` filters select it
- [X] T037 [US2] Add a guard test in `backend/tests/EducationManagement.ArchitectureTests/NoMigrationsGuardTests.cs` failing if a `Migrations/` folder, `DbSet` property, `EnsureCreated`, or `Database.Migrate` appears, protecting `DEF-T13` (`spec.md` FR-006, SC-009)

**Checkpoint**: Module boundaries and the no-migration guard are enforced by tests.

---

## Phase 5: User Story 3 — Trust the CI gate (Priority: P1)

**Goal**: A pull request is automatically built, tested, format-checked, architecture-checked, and frontend-tested, with clear failure attribution and reported coverage.

**Independent Test**: A clean pull request passes both jobs in under 15 minutes; each deliberately introduced build error, failing test, formatting violation, warning, and forbidden module reference fails the run and names the violated check.

### Implementation for User Story 3

- [X] T038 [US3] Create `.github/workflows/ci.yml` with a `backend` job using `actions/setup-dotnet` 10.0.x, a `postgres:18-alpine` service container, a provisioning step that creates `education_management_test` with `psql` before the test step, `ConnectionStrings__Test` exported for that step, `dotnet restore` (locked mode enabled by T042), `dotnet build -warnaserror`, `dotnet format --verify-no-changes`, and `dotnet test` (`research.md` R10)
- [X] T039 [P] [US3] Add a `frontend` job to `.github/workflows/ci.yml` using `actions/setup-node` 24, `npm ci`, `npm run build`, and headless unit tests
- [X] T040 [P] [US3] Configure workflow triggers for `pull_request` and pushes to `main`, with concurrency cancellation, in `.github/workflows/ci.yml`
- [X] T041 [US3] Enable coverage collection and artifact upload in `.github/workflows/ci.yml` using `--collect:"XPlat Code Coverage"`, with no numeric threshold (`spec.md` SC-003)
- [X] T042 [US3] Generate and commit the NuGet lock files, then change the CI restore in `.github/workflows/ci.yml` to `--locked-mode` (`research.md` R10)
- [X] T043 [US3] Execute `quickstart.md` V6 on a throwaway branch, confirm green and each red scenario, then record results in `specs/001-solution-foundation/quickstart.md` §5 — recorded from pull request #1: green run `49740331305` (1 min 23 s) and four red runs (`49740628519` build, `49740996276` test, `49741246639` format, `49741666755` architecture), then green again at `49741910687`.

**Checkpoint**: The CI gate is green on a clean change and red on each listed violation.

---

## Phase 6: User Story 4 — Contribute with consistent Git conventions (Priority: P2)

**Goal**: A new contributor can follow documented branch, commit, pull-request, and review conventions without asking.

**Independent Test**: Reading only repository documentation yields the branch format, commit format, PR expectations, required checks, and review rules; a sample branch and commit follow them.

### Implementation for User Story 4

- [X] T044 [US4] Create `CONTRIBUTING.md` documenting `NNN-short-name` branches, Conventional Commit types and scopes, squash merge, review expectations, and required CI checks (`research.md` R15)
- [X] T045 [P] [US4] Create `.github/pull_request_template.md` prompting for scope, verification evidence, and the constitution/security checklist
- [X] T046 [P] [US4] Document the protected-`main` setting and required status checks in `CONTRIBUTING.md`, noting that branch protection is a repository setting rather than a committed file
- [X] T047 [US4] Validate the convention by creating a sample `001-solution-foundation` commit, confirming `git log` history matches the documented format, and recording the check in `CONTRIBUTING.md`

**Checkpoint**: User Story 4 is usable from documentation alone.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Final documentation, verification evidence, and governance guards.

- [X] T048 [P] Document exact build, test, format, architecture-check, and health-verification commands in `README.md` with troubleshooting for the `quickstart.md` §4 cases
- [X] T049 [P] Update `AGENTS.md` "Build/test status" with the exact commands and package boundaries now that scaffolding exists
- [X] T050 Execute the full `quickstart.md` validation matrix (V1–V9) on a clean environment and record the evidence and elapsed times in `specs/001-solution-foundation/quickstart.md` §5 — V1–V9 recorded, including the detached-worktree run of the committed tree and the CI runs from pull request #1.
- [X] T051 Verify no MediatR package, licence file, migration folder, business entity, or seed data exists, and record the `DEF-T13` and `ADR-002` follow-ups in `specs/001-solution-foundation/research.md` §R16
- [X] T052 Run the secret-hygiene review (`quickstart.md` V8): confirm `.env` is ignored, no credential is committed, and `.env.example` holds placeholders only
- [X] T053 Run the final gate: `dotnet build -warnaserror`, `dotnet format --verify-no-changes`, all test projects, and the frontend build and unit tests, then confirm SC-001–SC-010 status in `specs/001-solution-foundation/spec.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; T001 precedes T002–T008 usage but the files themselves are independent.
- **Foundational (Phase 2)**: Depends on Setup; T009–T011 precede T012; T012 precedes T014–T020; T015 precedes T031.
- **User Stories (Phase 3–6)**: All depend on Foundational.
  - US1 (Phase 3) and US2 (Phase 4) can proceed in parallel after Phase 2; US1 does not require module DbContexts.
  - US3 (Phase 5) depends on US1 and US2 so the pipeline has real build, test, and architecture targets.
  - US4 (Phase 6) depends only on Setup and can run in parallel with US1–US3.
- **Polish (Phase 7)**: Depends on all four stories.

### Within Each Story

- US1: T021 → T022 → T023/T024 → T025; T026 → T027 → T028 → T029; T030 last.
- US2: T031 → T032 → T033–T037 (tests may be written alongside, but T032 must precede T036).
- US3: T038 → T041; T039 and T040 are independent; T042 follows T038 and precedes T043; T043 last.
- US4: T044 → T045/T046 → T047.

### Parallel Opportunities

- Setup: T002–T008 all target distinct files and can run together.
- Foundational: T010, T011, T013, T015, T017, T018 touch distinct files; T009 blocks T012.
- US1: T022/T023/T024 are distinct files; T027 and T029 are distinct from T028/T030.
- US2: T031 (seven files, parallelizable per module), T033–T035 and T037 are distinct test files.
- US3: T039 and T040 run alongside T038 once the workflow file is created; T041 follows T038.
- US4: T045 and T046 are independent of T044's prose.

---

## Parallel Example: User Story 2

```bash
# Create module contexts in parallel (one file each):
Task: "Create IdentityAccessDbContext in backend/src/EducationManagement.Modules.IdentityAccess/Infrastructure/IdentityAccessDbContext.cs"
Task: "Create SchedulingDbContext in backend/src/EducationManagement.Modules.Scheduling/Infrastructure/SchedulingDbContext.cs"

# Then run the independent architecture suites together:
Task: "Module isolation tests in backend/tests/EducationManagement.ArchitectureTests/ModuleIsolationTests.cs"
Task: "Boundary tests in backend/tests/EducationManagement.ArchitectureTests/BoundaryTests.cs"
Task: "Structure tests in backend/tests/EducationManagement.ArchitectureTests/StructureTests.cs"
Task: "No-migrations guard in backend/tests/EducationManagement.ArchitectureTests/NoMigrationsGuardTests.cs"
```

---

## Implementation Strategy

### MVP First (User Story 1)

1. Complete Phase 1: Setup.
2. Complete Phase 2: Foundational (blocks everything).
3. Complete Phase 3: User Story 1 and validate V1–V4.
4. **STOP and VALIDATE**: a developer can run the foundation locally with reliable health signals.
5. Then add US2 (boundaries), US3 (CI), and US4 (conventions).

### Incremental Delivery

1. Setup + Foundational → buildable solution with the cross-cutting baseline.
2. US1 → runnable local foundation → validate → demo.
3. US2 → enforced boundaries and the no-migration guard.
4. US3 → protected pipeline.
5. US4 → contributor conventions.
6. Polish → documented commands and recorded verification evidence.

### Parallel Team Strategy

- One developer completes Setup; a second can prepare `compose.yaml` and the Angular workspace independently.
- After Foundational: Developer A on US1, Developer B on US2, Developer C on US4.
- US3 starts once US1 and US2 have produced build and test targets.

---

## Notes

- `[P]` marks tasks that touch different files with no incomplete-task dependency.
- Every story ends with a checkpoint that can be validated without later stories.
- Migration generation, migration history tables, MediatR, business entities, authentication, background jobs, and seed data are intentionally absent.
- Commit after each task or logical group using Conventional Commits per `CONTRIBUTING.md`.

---

## Phase 8: Convergence

- [X] T054 Add an automated test proving the correlation identifier is attached to request log entries and render it in the development log output, per FR-019 / SC-010 / `contracts/api-conventions.md` §Logging interaction (`partial`). Evidence: `CorrelationIdMiddleware` pushes a `CorrelationId` log scope and `appsettings.json` enables `Enrich.FromLogContext()`, but the Console sink has no output template so the property is not visible, and `backend/tests/EducationManagement.UnitTests/Observability/CorrelationIdTests.cs` asserts only header behaviour. Target files: `backend/src/EducationManagement.API/appsettings.json`, `backend/tests/EducationManagement.UnitTests/Observability/CorrelationIdTests.cs` (or a new logging test).
- [X] T055 Enable `main` branch protection with the documented required checks, per FR-015 / US3/AC4 (`partial`). Evidence: `CONTRIBUTING.md` documents the setting and the `gh api` invocation, but the repository reports "Branch not protected"; required checks are `Backend (build, format, tests)` and `Frontend (build, unit tests)`, with one approval, up-to-date branches, no force pushes, no deletions, squash-merge only.
- [X] T056 Align the SDK pin with the plan or record an approved amendment, per `plan.md` §Technical Context / T002 (`partial`). Evidence: `backend/global.json` pins `10.0.100` with `rollForward: latestMajor` (documented deviation because no SDK 10 band is installed), while the plan pins the 10.0.x line with `latestFeature`. Either install an SDK 10 feature band and restore `latestFeature`, or obtain approval to amend the plan and update the README/research notes accordingly.
- [X] T057 Add unit tests for startup configuration validation of a missing and a malformed `ConnectionStrings__Default`, per spec §Edge Cases / T014 (`partial`). Evidence: `StartupConfiguration.GetValidatedConnectionString` implements the behaviour but no test in `backend/tests/EducationManagement.UnitTests/` covers it. Target file: `backend/tests/EducationManagement.UnitTests/Configuration/StartupConfigurationTests.cs`.

---

## Phase 9: Convergence

- [ ] T058 Configure two-stage Serilog bootstrap logging so startup failures are logged and flushed through Serilog, per T016 (`partial`). Evidence: `Program.cs` validates `ConnectionStrings__Default` before `UseSerilog` and has no `CreateBootstrapLogger`/`CloseAndFlush`; running the API without a connection string exits with an unhandled runtime exception on stderr and no Serilog output. Wrap host startup in a bootstrap logger plus `try`/`catch`/`finally` that logs the failure and closes the logger. Target file: `backend/src/EducationManagement.API/Program.cs`.

