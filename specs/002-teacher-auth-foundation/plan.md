# Implementation Plan: Sprint 2 — Teacher Authentication and Account Foundation

**Branch**: `main` (feature directory `002-teacher-auth-foundation`; no feature-branch hook is installed) | **Date**: 2026-12-25 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/002-teacher-auth-foundation/spec.md`

**Note**: This plan is produced by `/speckit.plan`. It defines design and test expectations only; `tasks.md`, migrations, and application code are not created here.

## Summary

Deliver the backend Teacher authentication and account foundation for Release 1 inside the existing .NET 10 modular monolith: registration that atomically creates the `User`, owned `Tenant`, active `Owner` `TenantMembership`, and 14-day `Trial` `TenantSubscription` via the approved ADR-003 transaction coordinator; login with an email address or mobile number plus password using the approved identifier canonicalization and classification; ADR-001 hybrid authentication with a short-lived in-memory access token and a rotating hashed refresh token delivered only in an `HttpOnly`/`Secure`/`SameSite` cookie; server-side Tenant context resolution from the authenticated User's single active membership; logout, authenticated password change, current-password-confirmed contact changes, CSRF, strict CORS, rate limiting/anti-brute-force controls, append-only security audit events, and unit/integration/architecture/security tests against real PostgreSQL.

ASP.NET Core Identity supplies password hashing and Identity user management through custom stores mapped to the approved `users` table; no default `AspNet*` tables, optional Identity stores for absent tables, or approved table renames are permitted.

**This plan is design-only and remains under an implementation and launch hold.** The three Sprint 2 policy blockers are resolved and propagated (`DEF-07` / `DEF-T05`, `DEF-08` / `DEF-T06`, `DEF-15` / `DEF-T13`), so the design is no longer blocked by unresolved migration orchestration or identifier policy. Implementation, `tasks.md`, migrations, seeds, dependencies, and code still require explicit user authorization. Public registration must not be exposed or launched until the approved manual-recovery SOP and the required individually attributable Platform Admin/support operator identity are actually available. No application code, schema change, migration, seed, or Angular screen is produced by this plan.

## Technical Context

**Language/Version**: C# 14 on .NET 10 (`net10.0`), with the existing SDK pin (`backend/global.json`, `10.0.100`, `rollForward: latestMajor`) and PostgreSQL 18 via Npgsql; Angular 22 is intentionally untouched in this slice.

**Primary Dependencies**: Existing approved stack — ASP.NET Core 10 (minimal/named endpoints, authorization policies, ProblemDetails, OpenAPI), EF Core 10 + Npgsql + `EFCore.NamingConventions`, Serilog, xUnit v3, `Microsoft.AspNetCore.Mvc.Testing`, ArchUnitNET. Planned additions once implementation is authorized: ASP.NET Core Identity core services (`PasswordHasher` / `UserManager` with a custom user store) hosted in Identity & Access without the default EF store, `Microsoft.AspNetCore.Authentication.JwtBearer` for short-lived signed access tokens, ASP.NET Core built-in antiforgery and rate limiting, and FluentValidation for request validation. No MediatR (ADR-002 licence gate remains open and this slice does not require it), no Redis, no message broker, no distributed-transaction or Outbox dependency, and no additional test framework.

**Storage**: One PostgreSQL 18 database with a shared `public` schema and one DbContext per module. Planned persistence uses only approved ERD tables owned per `MODULE-OWNERSHIP-MAP.md`: Identity & Access (`users`, `refresh_tokens`, `tenant_memberships`), Tenant Workspace (`tenants`), Platform Operations (`plans` reference, `tenant_subscriptions`, `audit_logs`). No `AspNet*` tables, no renamed approved tables, no role/permission tables in this slice, and **no migration files, migrations history, `EnsureCreated`, or schema-creation fallback are created in this planning step**. Under approved `DEF-15` / `DEF-T13`, a dedicated deployment-time migration runner will apply per-module migration histories in the shared `public` schema in ownership-map order under a shared PostgreSQL advisory lock; migrations never run on API startup and runtime DDL is prohibited. The single approved Release 1 `plans` row is a data prerequisite provisioned through the approved migration/seed step once defined; no plan code or tier is invented here.

**Testing**: Existing xUnit v3 projects only — `EducationManagement.UnitTests`, `EducationManagement.IntegrationTests`, `EducationManagement.ArchitectureTests`. Unit + architecture tests use `Category!=Integration`. Integration and security tests run against real PostgreSQL selected by `ConnectionStrings__Test` and never fall back to the application database or use EF InMemory. Schema-dependent auth persistence tests are designed now but cannot execute until implementation is authorized and the approved migrations provision the approved tables; tests must not create tables with ad-hoc DDL or `EnsureCreated` as a workaround. Coverage stays reported without a numeric threshold.

**Target Platform**: Same as Sprint 1 — Linux containers for PostgreSQL/CI (`ubuntu-latest`), developer workstations on Windows/macOS/Linux with .NET 10 SDK and Docker Compose. API listens on `http://localhost:5080` in local development; deployed environments require HTTPS.

**Project Type**: Backend web API inside the existing modular monolith; no Angular screens, routes, guards, interceptors, or SPA token-store implementation in this slice.

**Performance Goals**: No throughput/latency target is added. Auth lookups use the approved unique/indexed columns (`normalized_email`, `normalized_phone`, `token_hash`, `user_id`/`family_id`); refresh rotation uses a single row lock/transaction to reject concurrent double rotation. Rate-limit defaults are configurable per deployment.

**Constraints**: Server-side Tenant resolution only from the authenticated User's single active `TenantMembership`; client-supplied `TenantId` never selects a Tenant. No multi-tenant switching. No tokens in `localStorage`/`sessionStorage`; refresh token only in `HttpOnly`, `Secure` outside local dev, appropriately configured `SameSite` cookie, never in a response body or URL; access token in memory and sent in `Authorization`; CSRF on cookie-authenticated mutations; explicit CORS allow-list; no secrets/tokens/cookies/CSRF values in logs, errors, or audit payloads; append-only `audit_logs`. Identifier canonicalization, uniqueness, deterministic login classification, and non-enumerating conflict responses follow approved `DEF-07` / `DEF-T05`. Manual account recovery remains a support SOP only with attribution in `audit_logs.platform_admin_user_id`; public registration exposure remains gated. Remaining deferred/legal gates are not bypassed. Baseline governance and source-of-truth documents were updated only for the approved 25 December 2026 resolutions. No migrations, code, seeds, or dependencies are added in this planning step.

**Scale/Scope**: Single-instance Release 1 rate limiter (multi-instance store deferred under `DEF-T23`; Redis is not mandated). Scope covers the auth/account API, middleware, module contracts/persistence mappings for the seven approved tables above, security controls, audit events, and automated test expectations. Out of scope: Angular/SPA auth integration (later-slice dependency), assistant invitations, RBAC/roles/permissions matrix beyond auth needs, Platform Admin/MFA, automated recovery/OTP/messaging, student/parent accounts, payments/accounting, attendance/QR, scheduling, reports, and other business features.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| # | Gate (constitution) | Result | Evidence / notes |
| :--- | :--- | :--- | :--- |
| 1 | I. Tenant isolation (NON-NEGOTIABLE) | PASS for design | Tenant context is resolved per authenticated request from the single active membership and validated against authoritative User/membership/Tenant access state; client `TenantId` is ignored; missing/revoked membership, inactive User, or `Suspended` Tenant is denied server-side; cross-Tenant tests cover every protected path; constraints preserve one active membership, one owner per Tenant, one Tenant per owner. |
| 2 | II. Approved decisions and precedence | PASS for design; implementation gated | ADR-001, ADR-003, ERD, ownership map, the Identity clarification, and the approved 25 December 2026 resolutions (`DEF-15`, `DEF-07`, `DEF-08`) are followed. Baseline documents were updated under explicit authorization to propagate those resolutions; other baseline boundaries remain intact. Implementation and public registration launch still require explicit authorization/preconditions. |
| 3 | III. Modular monolith and Clean Architecture | PASS for design | Single solution, existing seven module projects, one DbContext per module, BuildingBlocks technical abstractions only. Cross-module signup uses public contracts plus an explicit transaction coordinator; no module references another module's Domain/Infrastructure/DbContext or calls HTTP between modules. |
| 4 | IV. Module and data ownership | PASS for design | Each approved table remains with its owner (`Identity & Access`: `users`, `refresh_tokens`, `tenant_memberships`; `Tenant Workspace`: `tenants`; `Platform Operations`: `plans` reference, `tenant_subscriptions`, `audit_logs`). Cross-module FK list is limited to map §4 entries; no migration is created or applied by this plan. |
| 5 | V. PostgreSQL and migration discipline | PASS for design; implementation gated | Approved types/naming/constraints/partial unique indexes/`xmin` concurrency are preserved. No SQL Server types. The plan records the approved deployment-time migration runner, per-module histories in shared `public`, staged ownership-map order, shared advisory lock, and prohibition on API-startup migrations/runtime DDL. No migration is generated in this planning step. |
| 6 | VI. Data integrity, concurrency, idempotency | PASS for design | Signup atomicity, owner/tenant agreement, unique active membership/owner, refresh rotation with row locking, reuse-family revocation, approved identifier uniqueness/non-enumeration, and append-only audit are designed with DB constraints plus transaction/application enforcement and explicit tests. No out-of-scope idempotency or pending-workflow invention. |
| 7 | VII. Security, authentication, secrets | PASS for design | ADR-001 model, server-side password hashing via Identity, approved identifier canonicalization and non-enumerating conflicts, CSRF/antiforgery, strict CORS, HTTPS/`Secure` outside local development, rate limiting, no secrets in logs/errors/audit, and no token persistence in browser storage; SPA client behavior is deferred. |
| 8 | VIII. Auditability, privacy, data minimization | PASS for design; legal gates remain | Security events append to `audit_logs` with redacted payloads and no unnecessary PII; manual-recovery SOP attribution requires an individual via `platform_admin_user_id`; synthetic data only in tests; no ConsentRecord/retention/deletion behavior invented; legal gates remain mandatory before real children's data. |
| 9 | IX. API contracts and quality | PASS for design | Routes under `/api/v1`, separate request/response DTOs, FluentValidation, ProblemDetails with stable `code` (including `409 IDENTIFIER_CONFLICT`), camelCase/ISO-8601, OpenAPI maintained, persistence entities never serialized. |
| 10 | X. Testing and verification | PASS for design; execution gated | Test expectations cover unit, integration against real PostgreSQL, architecture, security, tenant-isolation, concurrency, audit, identifier canonicalization/non-enumeration, and secret-leakage checks. Schema-dependent persistence tests await implementation authorization; no InMemory or ad-hoc DDL fallback is planned. No commands are claimed as run. |
| 11 | XI. Code quality and review | PASS for design | Nullable/analyzers/warnings-as-errors/`dotnet format`/async suffix rules remain binding for the later implementation; no code is added by planning. |
| 12 | XII. Observability and operations | PASS for design | Serilog/correlation IDs reused; redaction requirements explicit; no Redis/mandatory external infrastructure; health probes unchanged. Audit correlation-UUID bridging is documented without altering baseline schema. |
| 13 | XIII. Documentation, ADRs, governance | PASS for design | No new significant architecture decision is invented: token model, transaction mechanism, ownership, schema, migration runner, identifier policy, and recovery SOP are approved. Governance registers and affected baseline documents were updated for the 25 December 2026 resolutions; remaining gates are recorded rather than promoted to assumptions. |

**Pre-design gate result: PASS for planning.** Implementation remains held pending explicit authorization, and public registration launch remains gated until the approved manual-recovery SOP and required operator identity are available; this gate does not authorize migrations, seeds, dependencies, code, or public launch.

## Project Structure

### Documentation (this feature)

```text
specs/002-teacher-auth-foundation/
├── spec.md              # Feature specification (/speckit.specify output)
├── checklists/
│   └── requirements.md  # Specification checklist
├── plan.md              # This file (/speckit.plan command output)
├── research.md          # Phase 0 output (/speckit.plan command)
├── data-model.md        # Phase 1 output (/speckit.plan command)
├── quickstart.md        # Phase 1 output (/speckit.plan command)
├── contracts/
│   ├── auth-api.md      # Endpoint/auth/error/cookie contract
│   └── security-controls.md # CSRF/CORS/rate-limit/audit/redaction contract
└── tasks.md             # Phase 2 output (/speckit.tasks — NOT created)
```

### Source Code (repository root)

Planned code locations are listed for the later authorized implementation; **no files below are created by this plan**. No new project, no Angular file, no migration folder.

```text
backend/
  EducationManagement.sln
  Directory.Packages.props          # add future approved packages centrally (after authorization)
  src/
    EducationManagement.API/        # composition root; endpoints, security wiring, signup coordinator call
      Auth/                         # auth/account endpoints, request/response DTOs, policies
      Security/                     # CORS, CSRF, rate-limit, HTTPS/cookie configuration, middleware
      (existing Health/, Program.cs, StartupConfiguration.cs extended)
    EducationManagement.BuildingBlocks/
      Persistence/                  # ModuleDbContext + shared technical transaction/connection abstraction
      Errors/                       # ApiProblemDetailsFactory + stable auth error codes
      Observability/                # correlation and redaction helpers
    EducationManagement.Modules.IdentityAccess/
      Domain/                       # User, RefreshToken, TenantMembership entities/value rules (authorized later)
      Application/                  # auth use cases/services, validators, public contracts
      Contracts/                    # IUserDirectory, IMembershipDirectory, credential/token service contracts
      Infrastructure/               # IdentityAccessDbContext, EF configs, custom Identity user store, query impls
    EducationManagement.Modules.TenantWorkspace/
      Domain/
      Application/ + Contracts/     # ITenantDirectory, ITenantProvisioner (signup creation/access-state checks)
      Infrastructure/               # TenantWorkspaceDbContext, EF configs
    EducationManagement.Modules.PlatformOperations/
      Domain/
      Application/ + Contracts/     # IPlanDirectory/ISubscriptionProvisioner, IAuditWriter
      Infrastructure/               # PlatformOperationsDbContext, EF configs, audit writer, plan/subscription stores
    (AcademicManagement, Scheduling, Attendance, StudentPayments: untouched by this slice)
  tests/
    EducationManagement.UnitTests/
      Auth/                         # token/cookie/CSRF/validation/policy/identifier/tenant-context unit tests
    EducationManagement.IntegrationTests/
      Auth/                         # registration/login/refresh/logout/password/contact tests (real PostgreSQL)
      Security/                     # CSRF/CORS/rate-limit/secret-leakage/audit/tenant-isolation tests
    EducationManagement.ArchitectureTests/
      # extend existing boundary/ownership/NoMigrations guards for approved tables and Identity mapping
frontend/                           # untouched; SPA auth integration is a later-slice dependency
docs/                               # updated only for approved 25 Dec 2026 resolutions
```

**Structure Decision**: Reuse the repository layout fixed by `ARCHITECTURE.md` §4 and the ownership map. Keep Clean Architecture layers as folders inside existing module projects (Constitution III.2–III.3), with one DbContext per owning module. The generic transaction coordinator abstraction lives in `BuildingBlocks.Persistence` as technical infrastructure; the teacher-signup orchestration is an API-layer composition/orchestration service that calls public contracts in Identity & Access, Tenant Workspace, and Platform Operations (ownership map §5/§8). No extra module, shared DbContext, or cross-module implementation reference is introduced. Every endpoint is under `/api/v1`. The migration runner is a deployment-time step (not project runtime code and not API startup); exact runner packaging is part of the later implementation once authorized, and existing `NoMigrationsGuardTests`/architecture guards remain in force.

## Design Approach

1. **Identity and persistence mapping**: Use ASP.NET Core Identity password hashing/verification and user services with custom stores mapped to `users`; register no default Identity EF store, no optional store for absent tables, and create no `AspNet*` tables. `IdentityAccessDbContext` owns `users`, `refresh_tokens`, and `tenant_memberships`; `TenantWorkspaceDbContext` owns `tenants`; `PlatformOperationsDbContext` owns `plans`, `tenant_subscriptions`, and `audit_logs`. The single approved plan row is read through the Platform Operations contract; signup fails safely if it is missing/inactive. No role/permission tables or role-management APIs are added (RBAC out of scope); future role persistence must use a custom store mapped to approved tables. Per approved `DEF-15` / `DEF-T13`, migrations are module-owned with per-module histories in the shared `public` schema and applied by a dedicated deployment-time runner in ownership-map order under a shared PostgreSQL advisory lock; no migration runs on API startup and no runtime DDL is permitted.
2. **Atomic signup**: The API signup orchestrator opens one PostgreSQL connection/transaction through the shared technical coordinator and invokes the module public contracts in the approved order: create User (Identity & Access) → create Tenant with `owner_user_id`, `Full`, `Africa/Cairo`, grace 0 (Tenant Workspace) → create active `Owner` `TenantMembership` (Identity & Access) → create `Trial` `TenantSubscription` anchored at the account-creation instant and ending exactly 14 days later (Platform Operations) → append audit event (Platform Operations). Each participating DbContext uses the same connection/transaction (`UseTransaction` where appropriate) and never opens a second connection; any failure rolls back every write including audit. No Outbox, broker, or distributed transaction.
3. **Authentication and tokens**: Login verifies the password through Identity and checks active User, active membership, and non-`Suspended` Tenant. Identifier policy follows approved `DEF-07` / `DEF-T05`: trim and uppercase email in `normalized_email`; accept common Egyptian mobile formats, validate Egyptian mobile format/length, and normalize to digits-only international form with country code `20` and no `+` in `normalized_phone`; both identifiers may be supplied with at least one required; login input containing `@` is classified as email, otherwise as a phone number. Duplicate/conflict responses are stable and non-enumerating and do not reveal whether email or phone matched. The single approved `plans` row is provisioned through the approved migration/seed step once defined. Login issues a signed short-lived JWT access token (plan default 15 minutes, configuration-bound) returned only in the JSON response for the SPA's in-memory `Authorization` header use, and a 256-bit random refresh token delivered only in the `em_refresh` cookie (`HttpOnly`, `Secure` outside local dev, `SameSite=Strict` default, `Path=/api/v1/auth`, no `Domain`), storing only its SHA-256 hash in `refresh_tokens` with a new `family_id` per login. Refresh rotates under a row lock: validate hash/expiry/revocation, link `replaced_by_token_id`, insert the new hash, update cookie; reuse of a rotated/revoked token revokes the whole family with `ReuseDetected`, clears the cookie, issues nothing, audits. Logout revokes the presented family with `Logout`. Password change verifies the current password, updates the Identity hash, revokes all User refresh tokens with `PasswordChanged`, and clears the refresh cookie. Contact changes require the current password, apply the approved canonicalization/validation/uniqueness rules, return `409 IDENTIFIER_CONFLICT` non-enumerating on conflict, send no OTP/verification, and add no new refresh-token revocation reason. Refresh always re-checks User/membership/Tenant eligibility; deactivation/membership revocation/membership removal invalidates access immediately.
4. **Tenant context and authorization**: Authentication middleware validates the access token and populates the authenticated User identity without trusting tenant claims from the client. A server-side Tenant-context resolver loads the User's single active membership and the Tenant access state through module public contracts on every request (no authorization cache in this slice; if one is ever introduced, maximum lifetime 60 seconds and invalidation on revocation). A global authorization policy requires an active Tenant context for protected routes; any client-supplied `TenantId` in header/route/query/body is ignored and never selects data. Missing/invalid token → `401 AUTHENTICATION_REQUIRED`; authenticated-but-ineligible User/membership/Tenant → `403 TENANT_ACCESS_DENIED`. All future Tenant-owned queries must use the resolved context and tenant-scoped filters; no other business endpoints are added.
5. **CSRF, CORS, transport, and abuse controls**: ASP.NET Core antiforgery (`HttpOnly` antiforgery cookie plus request token returned in memory and via `GET /api/v1/auth/csrf`) protects every cookie-authenticated mutation (`refresh`, `logout`) via `X-CSRF-TOKEN`; missing/invalid token returns `403 CSRF_VALIDATION_FAILED` with no state change. Refresh cookie is scoped to `/api/v1/auth`; CSRF/refresh secrets are never logged. CORS uses an explicit configured origin allow-list with credentials, no wildcard, no `null`, and limited methods/headers. HTTPS is required and cookies are `Secure` outside local development. Built-in ASP.NET Core rate limiting applies fixed/sliding-window policies to register/login/refresh/logout/csrf/password-change/contact-change partitioned by connection IP (and optional keyed identifier hash), returns `429 RATE_LIMIT_EXCEEDED` with `Retry-After`, rejects untrusted forwarded headers from bypassing limits, and uses an in-process single-instance store (no Redis; `DEF-T23` defers multi-instance). Login failures use a uniform non-enumerating response and dummy-hash verification path.
6. **Audit and observability**: Security events append to `audit_logs` via `IAuditWriter` in the same transaction as the security mutation where feasible (signup, login `last_login` + audit, logout, reuse detection, password change, contact change, revocations), with actor attribution, action, entity type/id by value, redacted before/after JSON, occurrence instant, and correlation UUID. Database trigger blocks update/delete; application roles have insert/select only. Any manual-recovery password reset performed under the approved support SOP (`DEF-08` / `DEF-T06`) must attribute an individually attributable Platform Admin/support operator via `audit_logs.platform_admin_user_id`; no anonymous/shared actor is permitted. No recovery endpoint, contact restoration, OTP, automated reset, messaging automation, or new internal recovery tooling is designed in this slice. Logs retain correlation IDs and structured events but never passwords, hashes, tokens, cookies, CSRF secrets, `Authorization` headers, or unnecessary PII. Audit `correlation_id` is `uuid`; when the request `X-Correlation-ID` is a valid UUID it is reused, otherwise a per-request UUID is generated for audit and included in structured logs so both the Sprint 1 header contract and ERD type remain valid.
7. **Validation and errors**: Server-side FluentValidation on request DTOs; stable RFC 9457 ProblemDetails with extension `code`; all auth responses `Cache-Control: no-store`; no stack traces/SQL; login failures non-enumerating. Error codes include `VALIDATION_FAILED`, `IDENTIFIER_CONFLICT`, `INVALID_CREDENTIALS`, `AUTHENTICATION_REQUIRED`, `TENANT_ACCESS_DENIED`, `CSRF_VALIDATION_FAILED`, `CURRENT_PASSWORD_INVALID`, `PASSWORD_POLICY_VIOLATION`, `REFRESH_TOKEN_INVALID`, `REFRESH_TOKEN_REUSED`, `RATE_LIMIT_EXCEEDED`. `409 IDENTIFIER_CONFLICT` is the stable non-enumerating response for duplicate/matching normalized identifiers on registration or contact change and does not reveal whether email or phone matched. Password policy defaults are configuration-bound (minimum 12 characters, at least upper/lower/digit/non-alphanumeric, maximum 128); passwords are never echoed or logged.

## Blocker and Gate Handling

| Gate | Status | Handling in this plan |
| :--- | :--- | :--- |
| `DEF-T13` / `DEF-15` — migration orchestration across module-owned DbContexts | **Resolved decision (2026-12-25)** | Dedicated deployment-time migration runner; per-module migration histories in the shared `public` schema; ownership-map order (Sprint 2: Identity & Access `users`/`refresh_tokens` → Tenant Workspace `tenants` → Identity & Access `tenant_memberships` → Platform Operations `plans`/`tenant_subscriptions`/`audit_logs`); shared PostgreSQL advisory lock serializing deployments; never on API startup; no runtime DDL; single approved `plans` row provisioned via approved migration/seed step once defined. This planning step creates/applies no migration, folder, or schema; implementation remains unauthorized. |
| `DEF-T05` / `DEF-07` — email/phone canonicalization, uniqueness, and login classification | **Resolved decision (2026-12-25)** | Trim/uppercase email in `normalized_email`; validate Egyptian mobile numbers and normalize common formats (leading `0`, `+20`, `0020`, spaces, hyphens) to digits-only international form with country code `20` and no `+` (e.g. `201012345678`) in `normalized_phone`; both identifiers may be supplied with at least one required; login containing `@` is email, otherwise phone; uniqueness via approved partial unique indexes; duplicate/conflict responses are stable and non-enumerating (`409 IDENTIFIER_CONFLICT`); contact changes require current password and add no new refresh-token revocation reason. |
| `DEF-T06` / `DEF-08` — manual account-recovery verification SOP | **Resolved policy (2026-12-25); public-launch gate remains** | Manual recovery is a support SOP only: ownership verification, password reset only, revoke all active refresh tokens after reset, individual attribution via `audit_logs.platform_admin_user_id` (no anonymous/shared actor); no contact restoration, OTP, automated reset, messaging automation, public recovery endpoint, or new internal recovery tooling in this slice. Public registration must not be exposed or launched until the approved SOP and required individually attributable Platform Admin/support operator identity are actually available. |
| `DEF-T23` — multi-instance rate-limit store | Deferred (not blocking single-instance) | In-process single-instance limiter only; no Redis or shared store. Documented configuration boundary; tests cover single-instance limits. |
| `DEF-T02` / `DEF-03` — per-reason suspension restriction matrix | Deferred / out of scope | Only the approved default denial of login/access for a `Suspended` Tenant is enforced; no per-reason matrix. |
| `DEF-01`/`DEF-04`, `LEGAL-01`–`LEGAL-12` | Pre-pilot legal gates | Synthetic/anonymized test data only; no real children's/student/guardian data; no consent/retention/deletion/DPIA invention. |
| SPA auth integration | Later-slice dependency | Backend contract supports in-memory access token, refresh cookie, CSRF header, and session-expiry behavior; no Angular code in this slice. |
| MediatR `ADR-002` | Open licence gate | Not used by this design; no package added. FluentValidation/JwtBearer additions await implementation authorization and central package management review. |

**Implementation and launch holds**: The three named Sprint 2 policy blockers are resolved, but no implementation, `tasks.md` generation, migration generation/application, seed/dependency addition, or code may proceed without explicit user authorization. Public registration must not be exposed or launched until the approved manual-recovery SOP and the required individually attributable Platform Admin/support operator identity are available. This planning step does not generate migrations, add dependencies, create seeds, or implement application behavior.

## Complexity Tracking

No Constitution violations or unjustified complexity are introduced. No new project, shared DbContext, broker, cache dependency, or data store is added; the existing project and test structure carries the design. The only cross-module write workflow uses the already approved ADR-003 coordinator.

## Phase Outputs

- Phase 0: `research.md` — resolves plan-level technical choices within approved decisions (Identity mapping, signup coordinator usage, token/cookie lifetimes and defaults, rotation concurrency, identifier canonicalization, CSRF/CORS/rate-limiting, tenant context, migration runner, audit/logging, testing and gates) and records alternatives/remaining gates.
- Phase 1: `data-model.md` — approved-table mappings, constraints/invariants, ownership/migration order/runners, state transitions, transaction/audit rules, and identifier/recovery policy gates.
- Phase 1: `contracts/auth-api.md` — endpoint, cookie, CSRF, response, status, identifier and error-code contracts.
- Phase 1: `contracts/security-controls.md` — CORS, rate limits, transport, CSRF, redaction, audit events, and security test contract.
- Phase 1: `quickstart.md` — prerequisites, current runnable checks, implementation-gated validation scenarios, and explicit launch/remaining gates (no migrations/code).
- Phase 2: `tasks.md` — **not generated** (`/speckit.tasks` requires explicit implementation authorization).

## Post-Design Constitution Re-evaluation

*Re-check after Phase 1 design.*

| Gate | Result after design | Notes |
| :--- | :--- | :--- |
| I. Tenant isolation | PASS | Tenant context comes only from the authenticated User's single active membership checked against authoritative User/membership/Tenant state; client `TenantId` is ignored; protected paths require active context and tests cover cross-Tenant attempts. |
| II. Approved decisions / precedence | PASS (planning); implementation gated | ADR-001 and ADR-003 are applied; ERD/ownership map preserved; approved 25 Dec 2026 resolutions for `DEF-T15`/`DEF-T13`, `DEF-07`/`DEF-T05`, and `DEF-08`/`DEF-T06` are reflected consistently. Baseline documents were updated only for those resolutions; implementation still requires explicit authorization. |
| III. Modular monolith / Clean Architecture | PASS | Existing projects/layers only; module public contracts + API orchestrator + BuildingBlocks technical coordinator abstraction; no cross-module DbContext or Domain/Infrastructure reference. |
| IV. Module and data ownership | PASS | Planned tables match owners; cross-module FKs limited to map §4; no migration/ownership edits by planning; no `AspNet*` or renamed tables. |
| V. PostgreSQL / migrations | PASS (design); implementation gated | Approved types/constraints/index/partial unique/`xmin` preserved; approved deployment-time runner with per-module histories in shared `public`, staged ownership-map order, shared advisory lock, no API-startup migrations/runtime DDL; no migration files or schema creation in this step. |
| VI. Data integrity / idempotency | PASS | Atomic signup rollback, DB constraints for one active membership/owner/Tenant, approved identifier uniqueness/non-enumeration, refresh row-lock rotation/reuse family revocation, append-only audit, deterministic concurrency tests. |
| VII. Security / secrets | PASS | Token transport/cookie/CSRF/CORS/rate limiting/HTTPS/redaction design matches ADR-001; approved identifier policy; no tokens in browser storage; no secrets in logs/errors/audit; SPA deferred. |
| VIII. Privacy / legal | PASS | Synthetic test data only; redacted audit payloads; manual-recovery attribution policy; no legal model invented; legal gates remain pre-pilot. |
| IX. API quality | PASS | `/api/v1`, DTOs, validation, stable ProblemDetails codes including `IDENTIFIER_CONFLICT`, camelCase/ISO-8601, OpenAPI, no entity exposure. |
| X. Testing | PASS (design); execution gated | Automated expectations cover unit/integration/architecture/security/tenant-isolation/concurrency/audit/identifier-policy/secret leakage on real PostgreSQL; schema-dependent tests await implementation authorization; no test DDL workaround. |
| XI. Code quality | PASS (planning) | Existing nullable/analyzer/warnings-as-errors/format gates remain binding for authorized implementation. |
| XII. Observability | PASS | Correlation ID logging preserved; redaction rules and audit correlation-UUID bridge documented; no new infra. |
| XIII. Governance | PASS | No new ADR needed beyond approved decisions; resolutions propagated to governance registers and affected baseline documents; remaining gates reported, not resolved by assumption; artifacts remain design-only. |

**Post-design gate result: PASS for planning artifacts.** No implementation, tasks generation, migration generation/application, seed/dependency addition, or public registration launch is authorized by this plan. Implementation requires explicit authorization; public launch remains gated until the approved manual-recovery SOP and required individually attributable Platform Admin/support operator identity are available.
