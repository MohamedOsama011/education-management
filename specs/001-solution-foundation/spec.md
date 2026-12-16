# Feature Specification: Sprint 1 — Solution Foundation

**Feature Branch**: `main` (current branch; no feature-branch hook is installed)

**Created**: 2026-12-15

**Status**: Draft — clarified 2026-12-15; migration generation remains blocked by `DEF-T13`

**Input**: User description: "Create Sprint 1 — Solution Foundation for the existing Education Management SaaS. Use the existing project documentation and approved architectural decisions as the source of truth. Establish a working technical foundation: .NET Web API solution and module project structure; Angular frontend foundation; PostgreSQL through Docker Compose; EF Core and Npgsql integration; foundation for independent module DbContexts and migrations; xUnit test projects; basic health checks and database connectivity checks; Git conventions and CI pipeline. No business features or business entities. Respect the existing modular monolith architecture, module boundaries, Clean Architecture principles, and the updated MediatR decision. Create the specification and requirements checklist only. Do not generate the implementation plan or write application code yet."

**Baseline sources reviewed**: `docs/product/PRD.md`, `docs/product/DOMAIN-MODEL.md`, `docs/product/ERD.md`, `docs/architecture/ARCHITECTURE.md`, `docs/architecture/MODULE-OWNERSHIP-MAP.md`, `docs/architecture/decisions/ADR-002-mediatr.md`, `docs/governance/DECISION-REGISTER.md`, `docs/governance/DEFERRED-AND-LEGAL.md`, `docs/governance/GLOSSARY.md`, `docs/governance/SPRINT-0-VERIFICATION-REPORT.md`, `.specify/memory/constitution.md`, and `AGENTS.md`.

---

## Clarifications

### Session 2026-12-15

- Q: While the migration-orchestrator decision (`DEF-T13` / `DEF-15`) is unresolved, what should the sprint deliver for the per-module database and migration foundation? → A: Per-module DbContext scaffolding, Npgsql wiring, and migration-ownership structure only; no migration file is generated or applied.
- Q: Which Git workflow should the sprint document and enforce? → A: Conventional Commits with GitHub Flow — short-lived branches named `NNN-short-name`, Conventional Commit messages, pull-request template, squash merge, protected `main` with required CI checks.
- Q: Beyond health checks, which cross-cutting technical baseline should the sprint build? → A: The full minimal baseline — structured logging with correlation identifiers, problem-details error shape, versioned route prefix, and generated API documentation.
- Q: How much automated testing should the Angular foundation include? → A: Unit tests only, with placeholder shell specs run in CI; no end-to-end browser tests.
- Q: Should CI enforce a numeric code-coverage threshold in this sprint? → A: No numeric threshold; coverage is reported and the gate is that all tests pass.

---

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Run the foundation locally (Priority: P1)

A developer can start the local data store, run the API, and confirm that the application and database are reachable without any business feature being present.

**Why this priority**: Every later vertical slice depends on a reproducible local environment and a trustworthy database-connectivity signal. Without this, the team cannot safely begin feature work.

**Independent Test**: On a clean checkout with documented prerequisites, start the local PostgreSQL environment, start the API and Angular shell, and call the health endpoints. The foundation is viable when the API reports live, readiness reports database connectivity, and the frontend shell can reach the API.

**Acceptance Scenarios**:

1. **Given** a clean checkout and documented prerequisites, **When** the developer follows the setup instructions, **Then** the local PostgreSQL environment starts through the approved container-based workflow and the API starts successfully.
2. **Given** the API and PostgreSQL are running, **When** the developer calls the liveness and readiness endpoints, **Then** liveness reports healthy and readiness reports healthy with database connectivity confirmed.
3. **Given** PostgreSQL is stopped or unreachable, **When** readiness is checked, **Then** readiness reports unhealthy with a non-sensitive failure indication, while liveness continues to report the API process as live.
4. **Given** the Angular workspace is running, **When** the developer opens the shell, **Then** it builds and serves a placeholder application that can reach the API health endpoint without exposing a business screen.

---

### User Story 2 - Add code without crossing module boundaries (Priority: P1)

A developer can add code to the correct module and rely on automated architecture checks to prevent references to another module's implementation or data context.

**Why this priority**: The modular-monolith architecture is only credible if module boundaries are enforced from the first commit, before business code starts accumulating.

**Independent Test**: Inspect the solution structure and run the architecture tests. The foundation is viable when the API, seven module projects, shared building blocks, and test projects exist; each module has Clean Architecture folders; and a deliberately introduced cross-module implementation reference fails the architecture checks.

**Acceptance Scenarios**:

1. **Given** the solution foundation, **When** the developer inspects the backend structure, **Then** it contains the API composition root, the seven approved module projects, the shared building-blocks project, and the unit, integration, and architecture test projects.
2. **Given** a module project, **When** the developer inspects it, **Then** it has Domain, Application, and Infrastructure folders and contains no business entities, business tables, or business use cases.
3. **Given** the solution, **When** architecture tests run, **Then** they reject a module referencing another module's Domain or Infrastructure implementation, another module's data context, or a circular module dependency.
4. **Given** a module's persistence foundation, **When** the developer inspects it, **Then** the module owns its data-context configuration and migration ownership boundary, and no module accesses another module's data context.

---

### User Story 3 - Trust the CI gate (Priority: P1)

A reviewer can rely on the automated pipeline to reject changes that do not build, do not pass tests, violate formatting or architecture rules, or break the frontend build.

**Why this priority**: The constitution makes tests and architecture enforcement part of the feature. A CI gate is the mechanism that keeps the foundation from drifting as feature work begins.

**Independent Test**: Open a pull request with a clean change and observe a passing pipeline; introduce a build, test, formatting, or module-boundary violation and observe a failing pipeline. The gate is viable when both outcomes are reproducible on a clean checkout.

**Acceptance Scenarios**:

1. **Given** a pull request or a push to the protected branch, **When** CI runs, **Then** it restores dependencies, builds the backend, runs backend tests, checks formatting, runs architecture tests, builds and unit-tests the Angular workspace, and reports test coverage.
2. **Given** a change that introduces a warning, a failing test, a formatting violation, or a forbidden module reference, **When** CI runs, **Then** the pipeline fails and the failure identifies the violated check.
3. **Given** a clean change, **When** CI runs, **Then** the pipeline passes without requiring developer-machine state, committed secrets, or a manually pre-created database.
4. **Given** the repository configuration, **When** a contributor inspects it, **Then** the required CI checks and the protected-branch expectation are documented.

---

### User Story 4 - Contribute with consistent Git conventions (Priority: P2)

A new contributor can follow the repository's branch, commit, and pull-request conventions without asking for undocumented rules.

**Why this priority**: Consistent history and review expectations reduce onboarding friction and make the CI gate meaningful. This is lower priority than a runnable foundation and enforced boundaries, but it is part of the requested foundation.

**Independent Test**: Read the contributor documentation and open a sample pull request. The convention is usable when the branch name, commit message, pull-request description, and required checks all follow documented guidance.

**Acceptance Scenarios**:

1. **Given** a new contributor, **When** they read the repository guidance, **Then** they find the `NNN-short-name` branch naming, Conventional Commit message format, pull-request, squash-merge, and review expectations.
2. **Given** a pull request, **When** it is opened, **Then** the pull-request template prompts for scope, verification evidence, and the constitution/security checklist.
3. **Given** the repository root, **When** the contributor inspects it, **Then** the line-ending, ignore, and editor-consistency files required by the foundation are present and documented.

---

### Edge Cases

- Docker is not installed, the Docker daemon is not running, or the configured PostgreSQL port is already in use.
- PostgreSQL is unavailable at API startup; the API must still expose liveness while readiness reports the dependency failure.
- The database connection string is missing or malformed; startup must fail with a clear, non-sensitive error rather than silently using a default credential.
- A developer runs a second local environment on the same machine; the documented setup must explain how to avoid or resolve port and volume conflicts.
- A stale database volume or previous schema state exists; the documented reset procedure must restore a clean local environment.
- A module boundary violation is introduced accidentally; the architecture tests and CI must fail with an actionable message.
- A future migration fails partway through; the foundation must preserve the approved rule that a migration failure is visible and never leaves a partially applied schema.
- The MediatR licence tier has not been verified; the foundation must not add the package or commit licence material.
- A contributor commits a secret or local environment file; the repository must ignore it and CI/review must catch it.
- The Angular workspace is built on a machine with an unsupported runtime version; the documented prerequisites must fail clearly or direct the contributor to the supported version.
- CI runs on a clean runner with no local cache; the pipeline must restore dependencies and create its own disposable PostgreSQL instance.
- The migration orchestration decision (`DEF-T13`) is still unresolved; no module migration may be generated or applied merely to make the foundation appear complete.

---

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The backend MUST contain a single solution with an API composition root, the seven approved module projects (`IdentityAccess`, `TenantWorkspace`, `AcademicManagement`, `Scheduling`, `Attendance`, `StudentPayments`, `PlatformOperations`), a shared building-blocks project, and unit, integration, and architecture test projects.
- **FR-002**: Each module project MUST contain Clean Architecture folders for Domain, Application, and Infrastructure. The sprint MUST NOT add business entities, business tables, business use cases, or business endpoints.
- **FR-003**: The API MUST act as the composition root and reference module public surfaces only. A module MUST NOT reference another module's Domain or Infrastructure implementation, MUST NOT access another module's data context, and MUST NOT create a circular module dependency.
- **FR-004**: The shared building-blocks project MUST contain only genuinely shared technical abstractions and MUST NOT reference a business module.
- **FR-005**: Each module MUST own its persistence configuration and its migration ownership boundary. The foundation MUST provide an independent data-context structure per module, registered and resolvable for every module, without creating business tables or cross-module data access. Reserved migration locations MUST be per module.
- **FR-006**: The foundation MUST preserve the approved module migration dependency order and the rule that a module cannot edit another module's migration history. No module migration may be generated or applied in this sprint; the documented order remains binding once generation is authorized by the migration orchestration decision (`DEF-T13` / `DEF-15`).
- **FR-007**: The persistence foundation MUST use the approved PostgreSQL baseline: one PostgreSQL 16+ database with a shared schema, EF Core with the Npgsql provider, configuration supplied outside source control, and no SQL Server types or assumptions. Approved conventions for identifiers, timestamps, naming, constraints, delete behavior, and concurrency MUST be established for future entities.
- **FR-008**: The local environment MUST provide PostgreSQL through the approved Docker Compose workflow, including a persistent local volume, a database health check, environment-based credentials, and documented start, stop, and reset procedures. Credentials MUST NOT be committed.
- **FR-009**: The API MUST expose a liveness signal at `/api/v1/health/live` and a readiness signal at `/api/v1/health/ready`. Readiness MUST verify database connectivity; liveness MUST NOT depend on the database. Healthy responses MUST be distinguishable from unhealthy responses without exposing connection strings, credentials, or other sensitive details.
- **FR-010**: The frontend MUST contain an Angular workspace foundation that builds and serves a placeholder shell, uses environment-based API configuration, and contains no business screens, authentication flow, or business data access.
- **FR-011**: The backend MUST include xUnit unit, integration, and architecture test projects. Integration tests MUST exercise a real PostgreSQL instance for provider-dependent behavior; architecture tests MUST enforce module boundaries, forbidden data-context access, and the no-circular-dependency rule.
- **FR-012**: The CI pipeline MUST use GitHub Actions and run on pull requests and the protected branch. It MUST restore, build, test, format-check, and run architecture checks for the backend, and build and unit-test the Angular workspace. It MUST fail on build errors, test failures, formatting violations, architecture violations, and warnings treated as errors. It MUST report test coverage without enforcing a numeric coverage threshold.
- **FR-013**: Engineering gates MUST be established before feature work: nullable reference types enabled, built-in analyzers enabled, formatting enforced, warnings treated as errors in CI, and no secrets or licence keys committed.
- **FR-014**: MediatR MUST NOT be added until the applicable licence tier is verified per `ADR-002` / `ARCH-04`. If verified, the approved mediator registration MAY be established without business handlers. No licence key or licence file may be committed.
- **FR-015**: The repository MUST document and support a consistent Git workflow: short-lived branches named `NNN-short-name`, Conventional Commit messages, a pull-request template covering scope, verification evidence, and the constitution/security checklist, pull-request review, squash merge into `main`, a protected `main` branch with required CI checks, line-ending rules, ignore rules, and local environment setup.
- **FR-016**: Setup and verification documentation MUST be updated only after commands exist. It MUST cover prerequisites, local start/stop/reset, build, test, format, architecture checks, health verification, CI expectations, and troubleshooting for the edge cases in this specification.
- **FR-017**: The sprint MUST NOT implement authentication flows, authorization policies, background jobs, QR, attendance, payments, reports, platform-admin UI, seed data, production deployment, or any deferred/legal-gated feature. It MUST NOT process real children's, guardian, or student data.
- **FR-018**: The Angular workspace MUST include a unit-test harness with placeholder specifications for the shell, and CI MUST run them. No end-to-end browser tests are added in this sprint.
- **FR-019**: The API MUST emit structured logs that include a correlation identifier per request and MUST NOT log secrets, connection strings, or unnecessary personal data.
- **FR-020**: API errors MUST use a problem-details error shape with a stable error code, and unhandled failures MUST NOT expose stack traces, connection details, or other sensitive internals to clients.
- **FR-021**: All API routes MUST use the versioned `/api/v1` prefix, including the liveness and readiness probes, and generated API documentation MUST be available in local development.

### Key Entities

**None.** This feature introduces no business entities, business tables, or business seed data. The artifacts created are infrastructure and engineering assets: solution and module projects, data-context foundations, test projects, local container configuration, CI configuration, health checks, and contributor documentation. The ERD remains the future logical model and is not implemented by this sprint.

---

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A developer can go from a clean checkout to a running API, reachable PostgreSQL instance, and served frontend shell in under 20 minutes on a supported machine with the documented prerequisites, following the instructions on the first attempt.
- **SC-002**: 100% of the approved module-boundary rules are enforced by automated architecture checks; a deliberately introduced cross-module implementation reference or data-context access causes the checks and CI to fail.
- **SC-003**: The CI pipeline completes a clean pull request in under 15 minutes, runs backend and frontend tests, reports test coverage without enforcing a numeric threshold, and fails on every deliberately introduced build, test, formatting, warning, or architecture violation used during acceptance verification.
- **SC-004**: Readiness reports healthy when the database is reachable and unhealthy within 5 seconds when it is not, while liveness continues to report the API process as live.
- **SC-005**: The sprint contains zero business entities, business tables, business endpoints, or business seed records, verified by review and schema inspection.
- **SC-006**: The repository contains zero committed credentials, connection secrets, licence keys, or local environment files, verified by review, repository ignore rules, and cloud-backed repository scanning where available. A dedicated in-pipeline secret-scanning tool is not part of this sprint.
- **SC-007**: 100% of the documented setup, run, build, test, format, and health-verification commands have been executed successfully in a clean environment before the sprint is declared complete.
- **SC-008**: A new contributor can determine the branch, commit, pull-request, and verification expectations from repository documentation without asking for undocumented rules.
- **SC-009**: No deferred decision or legal gate is bypassed: no module migration is generated or applied while `DEF-T13` is unresolved, and no real child, guardian, or student data is introduced.
- **SC-010**: Every request produces a correlation identifier that appears in structured logs, and every simulated API failure returns the problem-details shape with a stable code and no sensitive internals — verified by automated tests added in this sprint.

### Success-criteria status at implementation (2026-12-16)

| Criterion | Status | Basis |
| :--- | :--- | :--- |
| SC-001 | Met with warm caches | Database → API → shell path succeeds with the documented steps; a detached worktree of the committed tree restored, built, formatted, tested, and served the shell in about 3 minutes. A cold-cache timing remains a pre-declaration check. |
| SC-002 | Met | 10 architecture tests enforce BuildingBlocks purity, API-only composition, module Domain/Infrastructure isolation, no cycles, and the Clean Architecture folder shape. A deliberately injected `Scheduling → Attendance.Infrastructure` reference failed `ModuleIsolationTests`. |
| SC-003 | Met | `.github/workflows/ci.yml` runs both jobs with coverage upload and no numeric threshold. Pull request #1 ran green in 1 min 23 s, and a compiler warning, a failing test, an indentation violation, and a forbidden cross-module reference each failed the intended step. |
| SC-004 | Met | Readiness `503` in 0.17 s against a stopped database, liveness `200`, readiness recovered to `200`; 9 integration tests cover healthy, unhealthy, and non-disclosure behaviour. |
| SC-005 | Met | Zero entities (`Model.GetEntityTypes()` empty for all seven contexts) and zero base tables in the `public` schema; no business endpoint or seed data exists. |
| SC-006 | Met | `.env` untracked and ignored; no developer/staging/production credential committed. The only `password=` occurrences are the `.env.example` placeholder, the ephemeral CI service-container password, and two test fixtures used to prove redaction. |
| SC-007 | Met except V6 | Every documented setup, run, build, test, format, and health command was executed successfully on the evidence run; the CI scenario (V6) needs a GitHub remote. |
| SC-008 | Met | `CONTRIBUTING.md` documents branches, Conventional Commit types and scopes, PR template, squash merge, review expectations, required checks, and branch protection. |
| SC-009 | Met | No migration folder or schema-creation call exists and a guard test enforces their absence; no real child, guardian, or student data was used. |
| SC-010 | Met | `CorrelationIdTests` and `ProblemDetailsTests` plus integration tests verify correlation echo/replacement and the problem-details shape without sensitive internals. |

---

## Technical Context and Approved Constraints *(optional)*

This is an infrastructure-only feature. The technology names below are approved constraints from `docs/architecture/ARCHITECTURE.md` and `.specify/memory/constitution.md`, not open design choices:

- Backend: ASP.NET Core / .NET, using a currently supported stable version at implementation time.
- Frontend: Angular with TypeScript and standalone components, using a currently supported stable version at implementation time.
- Database: PostgreSQL 16+ with EF Core and Npgsql.
- Application pattern: pragmatic CQRS with MediatR, subject to the licence-tier gate in `ADR-002`.
- Local environment: Docker Compose.
- CI: GitHub Actions.
- Tests: xUnit, with real PostgreSQL for provider-dependent behavior.
- Architecture: modular monolith with Clean Architecture folders inside each module project.
- One shared database and shared schema; one owning module per table; independent module data contexts and migration ownership.
- No microservices, external brokers, event sourcing, Kubernetes, mandatory Redis, or SQL Server assumptions.

The foundation may include only the technical scaffolding needed to make these constraints operable. It must not pre-empt later product decisions or add business schema.

---

## Document Reconciliation and Conflicts *(optional)*

The following items were checked against the approved documents. They are reported here rather than resolved by assumption.

1. **Migration orchestration is unresolved (`DEF-T13` / `DEF-15`).** The Sprint 0 report requires resolving the orchestration mechanism before creating module migrations. The user request asks for a foundation for independent data contexts and migrations. This specification therefore limits the sprint to data-context and migration-ownership scaffolding and forbids generating or applying module migrations until the decision is made. This was confirmed as the intended sprint deliverable in the clarification session. It remains a blocking dependency for the migration portion, not a reason to invent a mechanism.
2. **The Sprint 0 report recommends more than the user's Sprint 1 list.** The report also recommends authentication and background-job skeletons, broader API conventions, and seed groundwork. Those items are not in the user's explicit scope and are excluded here. The clarification session added only the minimal API baseline (structured logging with correlation identifiers, problem-details errors, versioned route prefix, and API documentation). Adding anything further requires an explicit scope decision.
3. **Git conventions are not defined in the approved documents.** The clarification session confirmed Conventional Commits with GitHub Flow. It is recorded as a repository engineering convention in Assumptions and must appear in repository documentation; it does not amend the approved product or architecture documents.
4. **The MediatR decision is approved with a licence gate.** `ADR-002` permits MediatR only after the applicable licence tier is verified. The specification preserves that gate and does not treat MediatR as an unconditional dependency.
5. **Angular timing was previously optional.** The architecture allowed the Angular workspace in Sprint 1 or the first frontend slice. The user explicitly includes an Angular foundation in this sprint, so the placeholder workspace is in scope, without business screens.
6. **Exact framework versions are intentionally not pinned.** The architecture requires supported stable versions at implementation time. The implementation plan must record the chosen versions and the supported prerequisites.
7. **No ERD/business-model conflict applies.** The sprint introduces no business entities, so the ERD and domain invariants are not implemented here. Future slices remain governed by the ERD and Domain Model.

---

## Scope Boundaries *(optional)*

### In scope

- Backend solution and module project structure.
- API composition root with health endpoints.
- Structured request logging with correlation identifiers, problem-details error responses, a versioned `/api/v1` route prefix, and generated API documentation.
- Angular workspace shell with a unit-test harness.
- PostgreSQL through Docker Compose.
- EF Core and Npgsql configuration.
- Independent module data-context and migration-ownership foundation, without migration files.
- xUnit unit, integration, and architecture test projects.
- Basic liveness/readiness and database-connectivity verification.
- Git conventions (Conventional Commits with GitHub Flow), repository hygiene, and GitHub Actions CI.
- Engineering gates and setup documentation.

### Out of scope

- Business entities, business tables, business endpoints, or seed data.
- Authentication, authorization, user registration, or session management.
- Background jobs and schedulers.
- QR, attendance, payments, subscriptions, reports, platform administration, or any Release 1 vertical slice.
- Real children's, guardian, or student data.
- Production deployment, hosting, monitoring, backup, or disaster recovery.
- Any deferred feature or legal-gated capability.
- A finalized migration orchestration mechanism while `DEF-T13` is unresolved.
- Module migration files, including empty baseline migrations.
- End-to-end browser tests, numeric coverage thresholds, and a dedicated in-pipeline secret-scanning tool.

---

## Assumptions

- The approved stack in `ARCHITECTURE.md` and the Constitution is fixed for this sprint; the specification does not introduce alternative technologies.
- Supported stable versions of .NET, Angular, Node.js, PostgreSQL, and container tooling will be selected during planning and recorded in the setup documentation.
- Docker is available on developer machines, and GitHub Actions hosted runners can run the pipeline and a disposable PostgreSQL instance.
- The Git workflow is confirmed as Conventional Commits with GitHub Flow: short-lived branches named `NNN-short-name`, Conventional Commit messages, pull-request review with a template, squash merge into `main`, and a protected `main` branch with required CI checks. This is recorded as a repository engineering convention; it does not amend the approved product or architecture documents.
- The Angular workspace shell is included in this sprint with a unit-test harness, but it contains no business UI, authentication, or data access.
- Authentication and background-job skeletons, collection pagination and idempotency conventions, and seed groundwork from the Sprint 0 recommendation are not included unless separately approved. The minimal API baseline from the clarification session is included.
- No module migration is generated or applied in this sprint. The migration foundation means per-module data-context and migration-ownership structure, not a selected orchestration mechanism.
- Test coverage is reported for visibility only; no numeric threshold is enforced while the codebase contains almost no logic.
- MediatR is added only after licence-tier verification; if verification is not complete, the foundation proceeds without adding it.
- The local Docker Compose environment provides PostgreSQL only; containerizing the API or frontend is not required by this sprint.
- The API may start while PostgreSQL is unavailable so that liveness and readiness can report different states; a missing or malformed required configuration still fails startup with a clear, non-sensitive error.
- No production secrets, real personal data, or legal-gate evidence are required or permitted in this sprint.

---

## Dependencies and Blocking Decisions *(optional)*

| Item | Type | Effect on this specification |
| :--- | :--- | :--- |
| `DEF-T13` / `DEF-15` migration orchestration | **Blocking decision** | Confirmed in the clarification session: per-module data-context and migration-ownership scaffolding only. No migration file is generated or applied until architecture resolves the mechanism. |
| MediatR licence tier (`ADR-002` / `ARCH-04`) | Gate | MediatR is not added until the applicable licence tier is verified; no licence material is committed. |
| Git conventions | Resolved | Confirmed in the clarification session as Conventional Commits with GitHub Flow; recorded in Assumptions and in repository documentation. |
| Docker and GitHub Actions availability | Environment dependency | Required for local verification and CI acceptance. |
| Sprint 0 report's auth/job/API/seed recommendations | Scope discrepancy | Excluded from this sprint unless the user explicitly expands scope. |
| Pre-pilot legal gates (`LEGAL-01`–`LEGAL-12`) | Not triggered | The sprint uses no real data and implements no gated feature. |
