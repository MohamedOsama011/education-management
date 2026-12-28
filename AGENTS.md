# AGENTS.md

## Repository state

- Sprint 0 (documentation reconciliation) is complete. The repository contains
  approved product/architecture governance documents.
- Sprint 1 (solution foundation) is implemented: a .NET 10 modular-monolith
  backend, an Angular 22 shell, PostgreSQL via Docker Compose, health probes,
  architecture and integration tests, and a CI workflow.
- Sprint 2 (`specs/002-teacher-auth-foundation/`, teacher authentication and
  account foundation) is implemented backend-only: the 7 approved tables with
  per-module migrations applied only by the dedicated deployment-time runner,
  auth/account endpoints (public registration launch-gated and disabled by
  default), and a Development-only Scalar API reference at `/scalar/v1`.
  The frontend remains the Sprint 1 shell; no Angular auth screens exist yet.
- Do not invent commands or scaffold applications unless explicitly asked.
- Do not begin Sprint 3 or any new product feature automatically.
- Git is initialized on branch `main` tracking `origin/main`. The reconciled
  Sprint 0 baseline is committed (`first commit`). Check `git status` for the
  current working-tree state before editing; do not assume a clean tree.
- Spec Kit is initialized with Specify CLI 1.5.0 using the `opencode` integration
  and PowerShell scripts:
  - `.specify/` contains the ratified constitution, templates, PowerShell
    scripts, integration metadata, and the bundled `speckit` SDD workflow.
  - `.opencode/commands/speckit.*.md` exposes the Spec Kit slash commands.
  - `.ignore` re-includes `.specify/` for OpenCode file discovery and excludes
    machine-local Spec Kit state.
  - The first feature is `specs/001-solution-foundation/` (Sprint 1 solution
    foundation): `spec.md`, `checklists/requirements.md`, `plan.md`,
    `research.md`, `data-model.md`, `contracts/`, `quickstart.md`, and
    `tasks.md`. All 53 tasks are complete, including the CI runs from pull
    request #1.
  - The second feature is `specs/002-teacher-auth-foundation/` (Sprint 2 teacher
    authentication and account foundation): `spec.md`,
    `checklists/requirements.md`, `plan.md`, `research.md`, `data-model.md`,
    `contracts/`, `quickstart.md`, and `tasks.md`. All 83 tasks are complete and
    the last `/speckit.converge` pass found no remaining gaps; observed gate
    evidence is recorded in its `quickstart.md`.

## Read first

Read in this order before proposing or changing anything:

1. `docs/product/PRD.md` — product scope and requirements.
2. `docs/product/DOMAIN-MODEL.md` — terminology, entities, and business invariants.
3. `docs/product/ERD.md` — PostgreSQL logical data model.
4. `docs/architecture/ARCHITECTURE.md` — technical baseline and approved ADRs.
5. `docs/governance/DECISION-REGISTER.md` — approved and deferred decisions.
6. `docs/governance/GLOSSARY.md` — canonical entity names and status values.
7. `docs/governance/DEFERRED-AND-LEGAL.md` — deferred features, unresolved items,
   and mandatory pre-pilot legal gates.
8. `docs/architecture/MODULE-OWNERSHIP-MAP.md` — module-to-table ownership,
   cross-module FK policy, migration order.
9. `.specify/memory/constitution.md` — engineering rules and quality gates.

## Precedence and conflict handling

- **PRD** governs product scope and requirements.
- **Domain Model** governs vocabulary, entities, and invariants.
- **ERD** governs the logical data model within the approved product/domain.
- **Architecture** governs technical implementation within those constraints.
- An approved decision is binding only after it is propagated to every affected
  document. A document that still contradicts an approved decision is a defect.
- No document silently overrides another. If documents conflict, stop and report
  the conflict; do not resolve it by guessing.
- Do not edit source-of-truth documents without explicit approval.

## Spec Kit workflow

- Spec Kit provides the feature-level Spec-Driven Development process; it does
  not replace the Release 1 baseline documents or their precedence.
- Use `/speckit.specify` to create a feature spec, then `/speckit.clarify`,
  `/speckit.plan`, `/speckit.tasks`, `/speckit.analyze`, and
  `/speckit.implement` as appropriate. `/speckit.converge` compares
  implementation against the artifacts and appends remaining work.
- The ratified constitution lives at `.specify/memory/constitution.md`. Do not
  overwrite it. Use `/speckit.constitution` only for an approved amendment.
- Feature specs, plans, tasks, and generated code must honor approved decisions,
  module ownership, and deferred/legal gates. If a Spec Kit artifact conflicts
  with the PRD, Domain Model, ERD, Architecture, Decision Register, or
  Constitution, stop and report the conflict; a generated artifact must not
  silently override the baseline.
- Never implement a deferred or legally blocked feature because a spec or plan
  requests it. Surface the blocker in the artifact and wait for a decision.
- `.opencode/commands/` is managed by Spec Kit. Do not edit generated command
  files by hand; use presets or project-local overrides if customization is
  needed.
- Specify CLI 1.5.0 is installed with `uv tool`. If
  `%USERPROFILE%\.local\bin` is not on `PATH`, invoke
  `"$env:USERPROFILE\.local\bin\specify.exe"` or add that directory to `PATH`.
  `specify version` and `specify integration status` are safe diagnostics.

## Current status and blockers

- No blocker to documentation work.
- Sprint 1 foundation and the Sprint 2 backend slice are implemented and
  verified locally (see the Sprint 2 `quickstart.md` evidence). Beginning the
  next sprint or feature still requires an explicit user instruction.
- Approved 25 December 2026 resolutions (binding; recorded in Decision Register
  §8.1 and Deferred and Legal Register §3.1):
  - **Migration orchestration** (`DEF-15` / `DEF-T13`): dedicated deployment-time
    migration runner; per-module migration histories in the shared `public`
    schema; ownership-map order (Sprint 2: Identity & Access `users`/`refresh_tokens`
    → Tenant Workspace `tenants` → Identity & Access `tenant_memberships` →
    Platform Operations `plans`/`tenant_subscriptions`/`audit_logs`); shared
    PostgreSQL advisory lock; no migrations on API startup or runtime DDL; single
    `plans` row through the approved migration/seed step once defined.
  - **Email/phone canonicalization and uniqueness** (`DEF-07` / `DEF-T05`): trim
    and uppercase-normalize email; validate and normalize common Egyptian mobile
    formats to digits-only international form with country code `20` and no `+`
    (e.g. `201012345678`); both identifiers may be supplied, at least one required;
    login input containing `@` is email, otherwise phone; uniqueness via approved
    partial unique indexes; duplicate/conflict responses are stable and
    non-enumerating; contact changes require the current password and add no new
    refresh-token revocation reason.
  - **Manual account recovery** (`DEF-08` / `DEF-T06`): support SOP only;
    ownership verification, password reset only, all active refresh tokens revoked;
    audit attribution to an individually attributable Platform Admin/support
    operator in `audit_logs.platform_admin_user_id` (no anonymous or shared actor);
    no contact restoration, OTP, automated reset, messaging automation, public
    recovery endpoint, or new internal tooling in the Sprint 2 slice.
- The following items block only the feature that depends on them; they are not
  permission to invent behavior:
  - **Public registration launch** - remains gated until the approved manual
    account-recovery SOP and the required individually attributable Platform
    Admin/support operator identity are available (`DEF-08` / `DEF-T06`).
  - **QR token storage** (hash-only vs encrypted/reprint) - security design `DEF-02`.
  - **ConsentRecord and children's-data consent** - legal/privacy review `DEF-01`,
    `LEGAL-01`-`LEGAL-12`.
  - **Retention/deletion/DPIA/data residency** - legal/privacy review.
  - **Per-reason suspension feature restrictions** - `DEF-03`.
  - **Schedule conflict rules** - `DEF-05`.
  - **Session generation horizon/holidays/DST** - `DEF-06`.
  - **System actor attribution** for automatically generated Sessions and Monthly
    payment statuses - `DEF-24` / `DEF-T25`.
- Do not process real children's data, import real student lists, or issue real QR
  cards until the pre-pilot legal gates are complete. Use synthetic/anonymized data.

## Non-obvious invariants

- Tenant isolation is server-side on every read, write, export, background job,
  report, read model, and QR lookup. Resolve Tenant context from the authenticated
  User's single active `TenantMembership`. Never trust a client-supplied `TenantId`.
- A User has at most one active membership and owns at most one Tenant. No
  multi-tenant switching. Assistants belong to one Teacher/Tenant.
- Registration and login identifiers follow the approved canonicalization: trimmed
  uppercase email; Egyptian mobile numbers normalized to digits-only international
  form with country code `20` and no `+`; at least one identifier required; login
  input containing `@` is email, otherwise phone; conflicts are non-enumerating.
  Contact changes require the current password and add no new refresh-token
  revocation reason. Manual account recovery is an ownership-verified support SOP
  only and must be attributed via `audit_logs.platform_admin_user_id`.
- Attendance is unique per student per session at the database level. QR is accepted
  only while attendance is open; duplicate scans return a safe "already recorded"
  result. Closing attendance is idempotent and concurrency-protected.
- QR tokens are random, revocable, and never stored plaintext. QR is not identity
  proof. Hash-only vs encrypted/reprint is unresolved until security design.
- A Student is a long-lived profile per Tenant. Status is `Active`/`Inactive`; there
  is no Student `Archived`. Each Group participation is a separate `Enrollment`;
  transfers end the old Enrollment. `StudentCode` is stable and never reused.
- Student payment tracking is `Paid`/`Unpaid` only: no amounts, balances,
  installments, arrears, receipts, accounting, payment gateway, or student/parent
  portal. `PaymentCycle` is `Monthly` or `PerSession`; no `None`.
- Payment status must never gate attendance, academic access, reports, or promotion.
  Cross-group makeup payment rules are outside Release 1.
- Subscription lifecycle (`Trial`, `Active`, `GracePeriod`, `ReadOnly`), Tenant
  access state (`Full`, `ReadOnly`, `Suspended`), and suspension records (`Admin`,
  `OwnerPause`) are separate. There is no `Cancelled` subscription status.
- ReadOnly is enforced server-side per the approved matrix. Automatic Session and
  payment-status generation pause during ReadOnly and reconcile only current/future
  periods after renewal, without duplicates.
- Makeup attendance requires the same Tenant and same Subject. It references the
  original Enrollment and host Session; `AttendanceType` is `Regular`/`Makeup`.
  No unrestricted cross-subject or cross-tenant attendance.
- Platform Admin is a separate platform-level principal with MFA, never a Tenant
  role. Support access is purpose-bound, time-limited, explicitly authorized by the
  Teacher, and audited. Support Operator is outside Release 1.
- Audit records are append-only; secrets and unnecessary PII are redacted.
- Release 1 excludes microservices, external brokers, event sourcing, Kubernetes,
  and mandatory Redis. Use the modular-monolith direction in the constitution.

## Document map

| Area | Canonical document |
| :--- | :--- |
| Product scope and requirements | `docs/product/PRD.md` |
| Domain vocabulary and invariants | `docs/product/DOMAIN-MODEL.md` |
| PostgreSQL logical data model | `docs/product/ERD.md` |
| Technical architecture | `docs/architecture/ARCHITECTURE.md` |
| Approved/deferred decisions | `docs/governance/DECISION-REGISTER.md` |
| Canonical terms and statuses | `docs/governance/GLOSSARY.md` |
| Deferred/legal gates | `docs/governance/DEFERRED-AND-LEGAL.md` |
| Module/table ownership | `docs/architecture/MODULE-OWNERSHIP-MAP.md` |
| Architecture decisions | `docs/architecture/decisions/ADR-*.md` |
| Sprint 0 completion record | `docs/governance/SPRINT-0-VERIFICATION-REPORT.md` |
| Engineering constitution | `.specify/memory/constitution.md` |
| Spec Kit feature workflow | `.opencode/commands/speckit.*.md`, `.specify/workflows/speckit/workflow.yml` |
| Spec Kit templates and scripts | `.specify/templates/`, `.specify/scripts/powershell/` |
| Feature specifications | `specs/` |

## Working rules

- For docs-only work, propose changes separately with rationale/impact; do not apply
  them to source-of-truth files without approval.
- For implementation requests, first check the deferred/legal gates and approved
  decisions. If a gate affects the request, stop and report it instead of guessing.
- Sprint 1/2 implementation was explicitly authorized and is complete; do not
  start the next sprint, feature, migration, or dependency without a new
  explicit user instruction and the deferred/legal gate check.
- Do not add dependencies, MCP servers, plugins, or OpenCode config without approval.
  Spec Kit 1.5.0 and its `opencode` integration are approved project tooling.
- Do not run destructive commands.
- Once scaffolding exists, add exact build/test commands and package boundaries here.

## Build/test status

All commands run from the repository root unless noted. Backend commands must run
from `backend/` so `backend/global.json` pins the SDK (`10.0.100`,
`rollForward: latestMajor`); every project targets `net10.0`.

```powershell
# Local database (creates education_management and education_management_test)
Copy-Item .env.example .env
docker compose up -d postgres

# Backend gates
cd backend
dotnet restore EducationManagement.sln --locked-mode
dotnet build EducationManagement.sln --no-restore -warnaserror
dotnet format EducationManagement.sln --verify-no-changes --no-restore
dotnet test EducationManagement.sln --filter "Category!=Integration"

$env:ConnectionStrings__Test = "Host=localhost;Port=<POSTGRES_PORT>;Database=education_management_test;Username=<user>;Password=<password>"
dotnet test EducationManagement.sln --filter "Category=Integration"

# Apply approved migrations and (optionally) provision the single plan row.
# Deployment-time runner only - never at API startup; plan code/name come from
# MIGRATION_PLAN_CODE / MIGRATION_PLAN_NAME and are never invented.
$env:ConnectionStrings__Default = "Host=localhost;Port=<POSTGRES_PORT>;Database=education_management;Username=<user>;Password=<password>"
dotnet run --project tools/EducationManagement.MigrationRunner

# Run the API (http://localhost:5080). In Development the API also reads
# ConnectionStrings:Default, Auth:Jwt:* and Cors:AllowedOrigins:* from user
# secrets (dotnet user-secrets set ...); see README.md. Settings are validated
# at startup and failures never echo values.
dotnet run --project src/EducationManagement.API
# Development-only API reference: http://localhost:5080/scalar/v1

# Frontend gates and dev server (http://localhost:4200)
cd ../frontend
npm ci
npm run build
npm test -- --watch=false
npm start
```

Package boundaries:

- `EducationManagement.API` is the only composition root; it references the
  seven module projects and BuildingBlocks, and composes modules through
  `IModuleRegistration`.
- Each `EducationManagement.Modules.*` project references BuildingBlocks only and
  owns exactly one DbContext; a module never references another module's
  `Domain` or `Infrastructure` types.
- `EducationManagement.BuildingBlocks` depends on no module and not on the API.
- `EducationManagement.MigrationRunner` (under `backend/tools/`) is the
  deployment-time-only composition for applying the approved per-module
  migrations in ownership-map order under the shared advisory lock; the API
  never references or runs it.
- `EducationManagement.ArchitectureTests` references every backend project;
  `EducationManagement.IntegrationTests` and `EducationManagement.UnitTests`
  reference the API. Architecture tests fail on a forbidden reference, and a
  guard test fails if `EnsureCreated(`, API-startup `Database.Migrate(`, runtime
  DDL, `AspNet*` tables, or unapproved migration locations/orders appear under
  `backend/src` (approved per-module `Migrations/` and the runner are allowed).

CI (`.github/workflows/ci.yml`) runs a backend job (PostgreSQL 18 service
container, locked restore, warnings-as-errors build, format verification, tests
with coverage) and a frontend job (Node 24, `npm ci`, build, headless unit tests)
on every pull request and push to `main`. Integration tests need
`ConnectionStrings__Test`; they never fall back to the application database and
never contain a credential.
