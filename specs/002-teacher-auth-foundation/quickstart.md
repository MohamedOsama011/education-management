# Quickstart Validation Guide — Sprint 2 Teacher Authentication and Account Foundation

**Feature**: `specs/002-teacher-auth-foundation/spec.md` | **Date**: 2026-12-25

> **Implemented status (2026-12-29)**: Sprint 2 was implemented under explicit `/speckit.implement` authorization (83/83 tasks, including convergence Phases 10–12) and the final `/speckit.converge` pass found no remaining gaps. Observed gate evidence is recorded in [Implementation evidence](#implementation-evidence-2026-12-29) below. Migrations are applied only by the dedicated deployment-time runner, and **public registration remains disabled by default** (`Auth:PublicRegistration:Enabled=false`, returns `404`) until the `DEF-08` / `DEF-T06` manual-recovery SOP and individually attributable operator identity are actually available. The sections below are kept as the validation record; planning-only passages were updated to the implemented baseline.

## 1. Prerequisites and current baseline

| Item | Requirement | Notes |
| :--- | :--- | :--- |
| .NET SDK | 10.0.x (existing `backend/global.json` pin `10.0.100`, `rollForward: latestMajor`) | Run backend commands from `backend/` |
| PostgreSQL | 18 via Docker Compose (`postgres:18-alpine`) | Applications use `education_management`; tests use `education_management_test` selected by `ConnectionStrings__Test`; no real children's/student/guardian data |
| Docker Compose | current stable | `Copy-Item .env.example .env`; set `POSTGRES_PORT` if 5432 is occupied |
| Node/Angular | not required for this backend slice | No `frontend/` changes or commands are part of Sprint 2 |
| Approved packages | JwtBearer, FluentValidation, Identity Core/Stores (custom store), EF Core Design, Scalar.AspNetCore (Development-only UI) | Added centrally in `backend/Directory.Packages.props`; lock files updated; no MediatR/Redis/broker packages |

**Resolved Sprint 2 decisions (2026-12-25, binding):**

| Decision | Status | Effect |
| :--- | :--- | :--- |
| `DEF-15` / `DEF-T13` | **Resolved and implemented** | Dedicated deployment-time migration runner: per-module migration histories in shared `public`; ownership-map order (Identity & Access `users`/`refresh_tokens` → Tenant Workspace `tenants` → Identity & Access `tenant_memberships` → Platform Operations `plans`/`tenant_subscriptions`/`audit_logs`); shared PostgreSQL advisory lock; never on API startup; no runtime DDL; single approved `plans` row provisioned by the runner only from deployment-supplied `MIGRATION_PLAN_CODE`/`MIGRATION_PLAN_NAME` (no code/name invented). |
| `DEF-07` / `DEF-T05` | **Resolved** | Trim/uppercase email in `normalized_email`; validate Egyptian mobile format/length and normalize common Egyptian formats (leading `0`, `+20`, `0020`, spaces, hyphens) to digits-only international form with country code `20` and no `+` (e.g. `201012345678`) in `normalized_phone`; both identifiers may be supplied with at least one required; login input containing `@` is email otherwise phone; uniqueness via approved partial unique indexes; duplicate/conflict responses are stable, non-enumerating `409 IDENTIFIER_CONFLICT`; contact changes require current password and add no new refresh-token revocation reason. |
| `DEF-08` / `DEF-T06` | **Resolved policy; launch gate remains** | Manual recovery is a support SOP only: ownership verification, password reset only, revoke all active refresh tokens after reset, attribution to an individually attributable Platform Admin/support operator via `audit_logs.platform_admin_user_id` (no anonymous/shared actor). No contact restoration, OTP, automated reset, messaging automation, public recovery endpoint, or new internal tooling in this slice. Public registration must not be exposed or launched until the approved SOP and required operator identity are actually available. |

**Remaining gates (must resolve or be satisfied before corresponding work):**

| Gate | Blocks |
| :--- | :--- |
| Implementation authorization | **Resolved**: Sprint 2 was implemented under explicit `/speckit.implement` authorization, including migrations, the runner, dependencies, and schema-dependent tests. New work beyond this slice still needs its own authorization. |
| Public-registration launch gate (`DEF-08` / `DEF-T06`) | Exposing or launching public registration; requires the approved manual-recovery SOP and required individually attributable Platform Admin/support operator identity to be available. |
| `DEF-T23` | Multi-instance rate-limit store; single-instance limiter is acceptable now, no Redis. |
| `DEF-T02`/`DEF-03`, `DEF-01`/`DEF-04`, `DEF-T01`/`DEF-02`, `DEF-24`/`DEF-T25` | Out-of-scope/deferred features only (per-reason suspension matrix, consent/retention, QR storage, automatic system-actor attribution); not triggered by this slice. |
| Legal gates (`LEGAL-01`–`LEGAL-12`) | Any real children's/student/guardian data; synthetic data only. |
| SPA integration dependency | Angular screens/token handling; not in this slice. |
| `ADR-002` MediatR licence gate | MediatR is not needed or added. |

## 2. Current runnable checks (implemented Sprint 2 baseline)

The same commands exercise the Sprint 1 baseline plus the Sprint 2 unit, architecture, integration, and security suites. They were re-run for Sprint 2 close-out on 2026-12-29; see the evidence table below.

```powershell
# Repository state: governance/baseline docs updated for the approved resolutions; specs/002-teacher-auth-foundation untracked design artifacts; no code/migration changes
git status --short

# Local database (if running existing integration checks)
Copy-Item .env.example .env
docker compose up -d postgres

cd backend
dotnet restore EducationManagement.sln --locked-mode
dotnet build EducationManagement.sln --no-restore -warnaserror
dotnet format EducationManagement.sln --verify-no-changes --no-restore
dotnet test EducationManagement.sln --filter "Category!=Integration"

$env:ConnectionStrings__Test = "Host=localhost;Port=<POSTGRES_PORT>;Database=education_management_test;Username=<user>;Password=<password>"
dotnet test EducationManagement.sln --filter "Category=Integration"
```

**Expected after implementation**: locked restore, warnings-as-errors build, and format verification pass; unit/architecture tests pass without a database; integration tests pass against real PostgreSQL (`education_management_test`) with the approved schema provisioned by the module migrations. Do not run `dotnet ef migrations add` ad hoc, API-startup `Database.Migrate`, `EnsureCreated`, or schema-creating SQL; schema changes go through new per-module migrations applied by the deployment-time runner. The evolved `NoMigrationsGuardTests` enforce exactly that boundary. Frontend is untouched by this slice.

## 3. Implemented commands

The same solution commands run the Sprint 2 unit/architecture/integration/security tests. Local API runs read `ConnectionStrings:Default`, `Auth:Jwt:*`, and `Cors:AllowedOrigins:*` from user secrets in Development (or environment variables anywhere); startup validation fails fast without echoing values. The migration runner reads `ConnectionStrings__Default` (or `MIGRATION_CONNECTION_STRING`) and optional `MIGRATION_PLAN_CODE`/`MIGRATION_PLAN_NAME`:

```powershell
cd backend
dotnet restore EducationManagement.sln --locked-mode
dotnet build EducationManagement.sln --no-restore -warnaserror
dotnet format EducationManagement.sln --verify-no-changes --no-restore
dotnet test EducationManagement.sln --filter "Category!=Integration"

$env:ConnectionStrings__Test = "Host=localhost;Port=<POSTGRES_PORT>;Database=education_management_test;Username=<user>;Password=<password>"
dotnet test EducationManagement.sln --filter "Category=Integration"

$env:ConnectionStrings__Default = "Host=localhost;Port=<POSTGRES_PORT>;Database=education_management;Username=<user>;Password=<password>"
dotnet run --project tools/EducationManagement.MigrationRunner
dotnet run --project src/EducationManagement.API
# Development-only Scalar API reference: http://localhost:5080/scalar/v1
```

Future test categories/folders (per plan): `UnitTests/Auth`, `IntegrationTests/Auth`, `IntegrationTests/Security`, extended `ArchitectureTests`. When implementation is authorized, migrations must be module-owned with histories in the shared `public` schema and applied only by the approved dedicated deployment-time runner in ownership-map order under a shared PostgreSQL advisory lock, never at API startup and with no runtime DDL; any migration guard evolution must be deliberate and reviewable. Schema-dependent tests remain gated/red-marked with authorization reference until implementation and approved migration provisioning occur rather than using ad-hoc test DDL, `EnsureCreated`, or InMemory. CI gains no Redis/broker/new service; existing PostgreSQL service container and lock files are reused.

## 4. Gated validation scenarios

Each scenario below is covered by the automated suites with observed evidence in [Implementation evidence](#implementation-evidence-2026-12-29). Public-exposure cases remain gated by `DEF-08` / `DEF-T06` and are asserted as disabled, not as passing launch behavior.

### V1 — Atomic Teacher signup and 14-day Trial (`P1`; gated by implementation/schema authorization; public exposure gated by `DEF-08`/`DEF-T06`)

1. Register via synthetic email + password and confirm one `users`, `tenants`, active `Owner` `tenant_memberships`, and `Trial` `tenant_subscriptions` row; `owner_user_id` matches User; `access_state = Full`, `time_zone_id = Africa/Cairo`, `default_late_grace_minutes = 0`; `trial_ends_at_utc = trial_starts_at_utc + 14 days`; no paid period/grace; plan reference is single approved plan; account immediately usable (login works, no Pending/OTP/verification; registration issues no tokens).
2. Register with synthetic mobile number; same outcome. Register with both email and mobile; both are accepted and normalized. Verify common Egyptian mobile inputs (`010...`, `+20...`, `0020...`, spaces/hyphens) normalize to digits-only international form with country code `20` and no `+`, and email case/whitespace canonicalizes equivalently.
3. Duplicate/conflicting normalized identifiers and missing/empty/malformed identifiers: `409 IDENTIFIER_CONFLICT` is stable and non-enumerating without revealing whether email or phone matched, or `400 VALIDATION_FAILED`; zero partial rows.
4. Inject failure in each participating module (User/Tenant/membership/subscription/audit) and verify transaction rollback leaves zero rows in all tables and safe ProblemDetails.
5. Missing/inactive plan row fails safely with no partial rows.
6. Public registration route is not exposed/launched while the approved manual-recovery SOP and required attributable Platform Admin/support operator identity are unavailable.

### V2 — Login, token issuance, and non-enumeration (gated by implementation/schema authorization)

1. Login with valid synthetic email and valid mobile number (including accepted formatted equivalents) + password: `200`, short-lived access token (plan default 15 min) accepted via `Authorization: Bearer`; `em_refresh` cookie `HttpOnly`, `Secure` outside Development, `SameSite=Strict`, `Path=/api/v1/auth`, no `Domain`; refresh token absent from JSON/URL/logs; antiforgery cookie/token present; `last_login_at_utc` updated; login audit row appended; password hash not returned/logged.
2. Deterministic classification (`@` = email otherwise phone) is tested, including an identifier that could be ambiguous across accounts.
3. Wrong password, unknown/malformed identifier, inactive User, missing/revoked membership, `Suspended` Tenant: uniform `401 INVALID_CREDENTIALS`, no tokens/cookies, no existence leak; `Trial`/`Active`/`GracePeriod`/`ReadOnly` subscriptions allowed if Tenant not suspended.
4. Expired/tampered access token -> `401 AUTHENTICATION_REQUIRED` on protected route; not silently accepted.

### V3 — Server-side Tenant context and isolation (gated by implementation/schema authorization)

1. Two synthetic Tenants/Users; authenticated Tenant A User calls `GET /api/v1/auth/session` and protected routes with Tenant B's id in header/query/route/body: server ignores client value, returns only own context/data or denies; no Tenant B data/metadata.
2. Revoke membership, deactivate User, or suspend Tenant: next request rejected immediately (`403 TENANT_ACCESS_DENIED` or documented auth failure); refresh rejected; no cache beyond 60 s (design has no auth cache).
3. Direct-object-reference/cross-Tenant attempts denied for every protected path introduced (`session`, `password/change`, `contact-details`, cookie-auth `refresh`/`logout` eligibility).
4. DB constraints reject second active membership for same User, second active Owner for same Tenant, second Tenant for same owner.

### V4 — Refresh rotation, reuse detection, logout, revocation (gated by implementation/schema authorization)

1. Refresh rotates: new access token, new rotated refresh cookie/token in same family, old token linked `replaced_by_token_id` and unusable, only hash stored.
2. Replay previously rotated refresh token: `401 REFRESH_TOKEN_REUSED`, whole family revoked with `ReuseDetected`, cookie cleared, no new tokens, audit row without secrets; unrelated family still works.
3. Expired/malformed/unknown/revoked refresh token: `401 REFRESH_TOKEN_INVALID`, no new tokens.
4. Concurrent refresh with same token: row-lock serialization; deterministic strict-rotation outcome (one success, replay handled as reuse/family revocation per contract).
5. Logout with valid cookie+CSRF revokes presented family `Logout`, clears cookie, subsequent refresh fails; logout with missing/invalid cookie safe/idempotent; no token validity leak.
6. Password change revokes all User tokens `PasswordChanged`; membership revocation `MembershipRevoked`; admin deactivation `AdminRevoked`; only approved reasons. Contact change does not add a new reason or revoke tokens solely for changing contact.

### V5 — Password and contact management (gated by implementation/schema authorization)

1. Password change with correct current password and policy-compliant new password updates hash, revokes all refresh tokens, old password fails/new succeeds, audit has no secrets; wrong/missing current password or policy failure changes nothing and revokes nothing.
2. Contact-detail change requires current password, canonicalizes/validates identifiers under approved `DEF-07` / `DEF-T05`, enforces at-least-one-identifier and uniqueness, returns stable non-enumerating `409 IDENTIFIER_CONFLICT` on conflict without modifying the account, sends no OTP/email/SMS/WhatsApp, never marks contact verified, and introduces no new refresh-token revocation reason.

### V6 — CSRF, CORS, rate limiting, secret leakage, audit integrity (gated by implementation/schema authorization)

1. `refresh`/`logout` without/invalid `X-CSRF-TOKEN`: `403 CSRF_VALIDATION_FAILED`, zero rotation/revocation/cookie clear; valid token succeeds; CSRF secret absent from logs.
2. Unlisted/`null`/lookalike origin receives no credentialed CORS access; allow-listed origin succeeds; wildcard-with-credentials config rejected at startup; `Secure` cookie + HTTPS behavior outside Development.
3. Bursts above configured limits -> `429 RATE_LIMIT_EXCEEDED` with no account/token issued; spoofed `X-Forwarded-For` does not bypass; no Redis dependency.
4. Capture Serilog output, responses, errors, and audit rows across all flows/injected failures: zero password/hash/refresh token/cookie/CSRF/Authorization/connection string occurrences outside intended token body/cookie; correlation IDs present; refresh token absent from bodies/URLs.
5. Audit append succeeds for attributable events; direct UPDATE/DELETE fails through `trg_audit_logs_no_update`; audit rows roll back with failed signup transaction; no secrets/unnecessary PII. No manual-recovery endpoint/tooling exists; manual-recovery SOP audit attribution policy requires individual `platform_admin_user_id` (no anonymous/shared actor).

### V7 — Schema, Identity mapping, architecture, and migration guard (baseline runnable now; feature checks after authorization)

```powershell
# Current baseline: expect no migration folder and no DbSet/EnsureCreated/Database.Migrate in backend/src
Get-ChildItem -Recurse -Force backend\src | Where-Object { $_.PSIsContainer -and $_.Name -eq 'Migrations' }
Select-String -Path (Get-ChildItem -Recurse -Filter *.cs backend\src).FullName -Pattern 'DbSet<|EnsureCreated\(|Database\.Migrate\('
```

**Expected**:
- Now: no `Migrations/` folder, no forbidden persistence/schema-creation calls; existing `NoMigrationsGuardTests` pass; no `AspNet*` tables/tables created; database still has zero application tables; no Application code/migrations/seeds added by planning.
- After authorized implementation: model/table ownership tests match approved tables only (`users`, `refresh_tokens`, `tenant_memberships`, `tenants`, `plans`, `tenant_subscriptions`, `audit_logs`); no `AspNet*` or renamed approved tables; Identity custom stores; cross-module FK allow-list and boundaries pass. Migrations are per-module in the shared `public` schema and applied only by the approved dedicated deployment-time runner in ownership-map order under a shared PostgreSQL advisory lock, never on API startup, with no runtime DDL; the single approved `plans` row is provisioned via the approved migration/seed step once defined.

### V8 — Manual recovery and public registration launch gate (`DEF-08` / `DEF-T06`)

- No forgot-password/reset/OTP/messaging/public recovery endpoint, contact restoration, automated reset, or new internal recovery tooling exists in this slice.
- **Public registration must remain not exposed/not enabled/not launched** until the approved manual-recovery SOP and the required individually attributable Platform Admin/support operator identity are available. Tests/checks mark registration-exposure cases as gated, not passing by guessed behavior.
- Any manual-recovery password reset performed under the approved SOP must reset the password only, revoke all active refresh tokens after reset, and record an individual Platform Admin/support operator in `audit_logs.platform_admin_user_id`; anonymous/shared actors are prohibited.

## 5. Definition of done for later implementation

- All V1–V8 scenarios applicable after implementation authorization (and, for public exposure, after the launch gate is satisfied) have recorded evidence (result + command/CI run), including injected-failure rollback, real PostgreSQL persistence, concurrency, security, identifier canonicalization/non-enumeration, tenant isolation, audit integrity, secret leakage, architecture, and CI gates.
- No remaining gate or scope boundary bypassed; no real children's/student/guardian data used; baseline documents edited only for the approved resolutions.
- Commands and test categories updated here if they change during authorized implementation; no verification claimed before commands actually run.

## Implementation evidence (2026-12-29)

Implemented under explicit `/speckit.implement` authorization (all 83 tasks in `tasks.md` complete, including convergence Phases 10–12), and re-verified for Sprint 2 close-out against the PostgreSQL 18 instance from Docker Compose (the same major version as CI; real PostgreSQL only, no InMemory/`EnsureCreated`/ad-hoc DDL):

| Gate | Command (from `backend/`) | Observed result |
| :--- | :--- | :--- |
| Locked restore | `dotnet restore EducationManagement.sln --locked-mode` | Success (all projects incl. migration runner) |
| Build | `dotnet build EducationManagement.sln --no-restore -warnaserror` | Success, 0 warnings, 0 errors |
| Format | `dotnet format EducationManagement.sln --verify-no-changes --no-restore` | Clean (exit 0) |
| Unit + architecture | `dotnet test EducationManagement.sln --filter "Category!=Integration"` | 122 unit + 18 architecture passed |
| Integration (fresh DB) | `ConnectionStrings__Test` → `education_management_test` on PostgreSQL 18; `dotnet test --filter "Category=Integration"` | 66 integration passed (incl. Sprint 1 health/persistence suites evolved for the approved schema and the OpenAPI metadata tests) |
| Scalar API reference (Development only) | `GET /scalar/v1` against the locally running API | `200` HTML; mapped only inside `IsDevelopment()` alongside `/openapi/{documentName}.json` |
| Migration runner | `dotnet run --project tools/EducationManagement.MigrationRunner` (×2) | Staged order applied on empty DB; second run idempotent (advisory lock, no downgrade) |
| DTO constraint check | Schema probe on provisioned DB | Exactly `users`, `refresh_tokens`, `tenant_memberships`, `tenants`, `plans`, `tenant_subscriptions`, `audit_logs` (+ EF history); all named checks/FKs incl. `fk_tenants_owner_user`, audit trigger present |

Scenarios V1–V8 are covered by the automated suites (registration atomicity incl. plan-missing rollback, login/cookie attributes, tenant isolation, rotation/reuse/logout/revocation reasons, password/contact flows, CSRF/CORS/rate-limit/secret-leakage/audit-trigger, schema/boundary guards, recovery absence + disabled launch gate). Public registration remains disabled by default (`Auth:PublicRegistration:Enabled=false`, returns `404 RESOURCE_NOT_FOUND`) until `DEF-08`/`DEF-T06` prerequisites are evidenced; the single approved `plans` row is provisioned by the runner only from deployment-supplied `MIGRATION_PLAN_CODE`/`MIGRATION_PLAN_NAME`. Phase 10 convergence (T074-T081) additionally verified audit-log app-role grants, revoked-token reuse, refresh eligibility cookie-clear, trailing-slash auth mapping, OpenAPI Bearer-on-protected-only metadata, and the login DTO trim; Phases 11–12 (T082/T083) trimmed the remaining unrequested login/session response fields. The final `/speckit.converge` pass reported no remaining gaps. Frontend untouched.

## 6. Troubleshooting and references

| Symptom | Resolution |
| :--- | :--- |
| Port 5432 in use | Set `POSTGRES_PORT` in `.env`, restart compose, use same port in both connection strings |
| API fails startup configuration | Message names missing/invalid setting without echoing secrets; set `ConnectionStrings__Default` or user secrets |
| Integration tests fail connecting | Ensure `ConnectionStrings__Test` points to dedicated `education_management_test`; never the application database |
| Registration route absent / gated tests skipped | Expected while the `DEF-08` / `DEF-T06` manual-recovery SOP and required attributable operator identity are unavailable; do not enable public registration or bypass the launch gate |
| Migration generation attempted | Only through new per-module EF migrations applied by the approved `DEF-15` / `DEF-T13` deployment-time runner; never apply migrations at API startup or add runtime DDL |
| Identifier policy question | Follow approved `DEF-07` / `DEF-T05` rules in `contracts/auth-api.md` and `data-model.md`; do not invent extra normalization or conflict disclosure |
| Identity/schema check fails on `AspNet*` | Use custom stores mapped to approved ERD tables; no default Identity EF store/optional stores; do not rename approved tables |
| Formatting/SDK/CI issues | Follow Sprint 1 `specs/001-solution-foundation/quickstart.md` troubleshooting; run backend commands from `backend/` |

**References**: `spec.md`, `plan.md`, `research.md`, `data-model.md`, `contracts/auth-api.md`, `contracts/security-controls.md`, approved baseline documents (including Decision Register §8.1 and Deferred and Legal Register §3.1), and `specs/001-solution-foundation/quickstart.md`.
