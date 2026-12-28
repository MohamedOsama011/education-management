# Tasks: Sprint 2 — Teacher Authentication and Account Foundation

**Input**: Design documents from `/specs/002-teacher-auth-foundation/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/auth-api.md`, `contracts/security-controls.md`, `quickstart.md`

**Tests**: Included because `spec.md` requires automated unit, integration, architecture, security, tenant-isolation, and real-PostgreSQL tests (FR-031, SC-009, Automated Test Expectations).

**Task-list status**: Implemented 2026-12-27 under explicit `/speckit.implement` authorization, including Phase 10 Convergence (T074–T081), Phase 11 Convergence (T082), and Phase 12 Convergence (T083). All 83 tasks are marked complete; backend gates pass on real PostgreSQL (122 unit + 18 architecture + 66 integration tests; see `quickstart.md` implementation-evidence section for evidence). Public registration remains **disabled by default** (`Auth:PublicRegistration:Enabled=false`) and must stay unexposed/not launched until the approved manual-recovery SOP and required individually attributable Platform Admin/support operator identity are available (`DEF-08` / `DEF-T06`). Migrations apply only through the dedicated deployment-time runner — never at API startup, with no runtime DDL, EF InMemory, or ad-hoc test DDL.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing. Setup/Foundational tasks are unlabelled; user-story tasks carry `[US1]`–`[US6]`.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependency on incomplete tasks)
- **[Story]**: Maps to user stories US1–US6 from `spec.md`
- Every task includes exact repository paths; field citations use `data-model.md` `Entity.field` identities.

## Path Conventions

- Backend source: `backend/src/`, backend tests: `backend/tests/`
- Feature docs: `specs/002-teacher-auth-foundation/`
- Frontend is untouched; no Angular/SPA tasks are included.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Authorized dependency/configuration/error-envelope preparation shared by all stories. No dependency is added by generating this file.

- [X] T001 Add centrally managed package references in `backend/Directory.Packages.props` and the minimum affected project references in `backend/src/EducationManagement.API/EducationManagement.API.csproj`, `backend/src/EducationManagement.Modules.IdentityAccess/EducationManagement.Modules.IdentityAccess.csproj`, and `backend/src/EducationManagement.BuildingBlocks/EducationManagement.BuildingBlocks.csproj` for JwtBearer, FluentValidation, and ASP.NET Core Identity core/custom-store services only; do not add default Identity EF stores (`AspNet*`), MediatR, Redis, brokers, distributed-transaction packages, a new test framework, or new projects; refresh lock files only during authorized implementation
- [X] T002 [P] Add typed authentication/security configuration and startup validation in `backend/src/EducationManagement.API/Security/AuthSecurityOptions.cs` and `backend/src/EducationManagement.API/StartupConfiguration.cs`: JWT issuer/audience/signing key/access lifetime (plan default 15 minutes), refresh lifetime (plan default 7 days), cookie/antiforgery settings, CORS allow-list, rate-limit settings, and a public-registration launch-gate flag defaulting to disabled; fail startup without echoing secret/value content
- [X] T003 [P] Add stable auth error-code constants and ProblemDetails mapping in `backend/src/EducationManagement.BuildingBlocks/Errors/AuthErrorCodes.cs` and extend `backend/src/EducationManagement.BuildingBlocks/Errors/ProblemDetailsExceptionHandler.cs`: map `VALIDATION_FAILED`, `IDENTIFIER_CONFLICT`, `CURRENT_PASSWORD_INVALID`, `PASSWORD_POLICY_VIOLATION`, `AUTHENTICATION_REQUIRED`, `INVALID_CREDENTIALS`, `REFRESH_TOKEN_INVALID`, `REFRESH_TOKEN_REUSED`, `TENANT_ACCESS_DENIED`, `CSRF_VALIDATION_FAILED`, `RATE_LIMIT_EXCEEDED`, and `RESOURCE_NOT_FOUND`; keep 500 generic, leak no internals, and ensure auth/account responses carry `Cache-Control: no-store`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared persistence mappings, module boundaries/contracts, Identity integration, transaction coordination, audit/security plumbing, and approved migration runner prerequisites. **No user-story implementation may begin until this phase is complete.**

- [X] T004 [P] Implement the approved `DEF-07` / `DEF-T05` identifier policy in `backend/src/EducationManagement.Modules.IdentityAccess/Application/UserIdentifierPolicy.cs` (and its contract in `Contracts/IUserIdentifierPolicy.cs`): validate email syntax/length and trim/uppercase-normalize it; accept Egyptian mobile formats (`0`, `+20`, `0020`, spaces, hyphens), validate format/length, and normalize to digits-only international form with country code `20` and no `+`; require email/phone/both with at least one supplied; classify login input by `@`; preserve `data-model.md` `User.email`, `User.normalized_email`, `User.phone`, `User.normalized_phone` pair rules; map conflict/validation outcomes without revealing which identifier matched
- [X] T005 [P] Create domain entities in `backend/src/EducationManagement.Modules.IdentityAccess/Domain/User.cs`, `backend/src/EducationManagement.Modules.IdentityAccess/Domain/RefreshToken.cs`, and `backend/src/EducationManagement.Modules.IdentityAccess/Domain/TenantMembership.cs`, then configure Identity & Access persistence in `backend/src/EducationManagement.Modules.IdentityAccess/Infrastructure/IdentityAccessDbContext.cs` and `backend/src/EducationManagement.Modules.IdentityAccess/Infrastructure/Configurations/UserConfiguration.cs`, `RefreshTokenConfiguration.cs`, `TenantMembershipConfiguration.cs` mapped only to approved tables without `DbSet<` properties: cover `data-model.md` `User.id`, `User.email`, `User.normalized_email`, `User.phone`, `User.normalized_phone`, `User.password_hash`, `User.is_active`, `User.two_factor_enabled`, `User.last_login_at_utc`, `User.created_at_utc`, `User.updated_at_utc` and `ck_users_contact`/pair/partial-unique constraints plus `xmin`; `RefreshToken.id`, `RefreshToken.user_id`, `RefreshToken.token_hash`, `RefreshToken.family_id`, `RefreshToken.issued_at_utc`, `RefreshToken.expires_at_utc`, `RefreshToken.revoked_at_utc`, `RefreshToken.replaced_by_token_id`, `RefreshToken.revoked_reason`, `RefreshToken.created_by_ip`, `RefreshToken.user_agent` and token constraints/indexes; `TenantMembership.id`, `TenantMembership.tenant_id`, `TenantMembership.user_id`, `TenantMembership.membership_type`, `TenantMembership.status`, `TenantMembership.joined_at_utc`, `TenantMembership.revoked_at_utc`, `TenantMembership.created_at_utc`, `TenantMembership.updated_at_utc` and membership constraints/indexes/`xmin`; do not add `AspNet*`, role/permission, or optional Identity tables/columns
- [X] T006 [P] Create `backend/src/EducationManagement.Modules.TenantWorkspace/Domain/Tenant.cs`, then configure Tenant Workspace persistence in `backend/src/EducationManagement.Modules.TenantWorkspace/Infrastructure/TenantWorkspaceDbContext.cs` and `backend/src/EducationManagement.Modules.TenantWorkspace/Infrastructure/Configurations/TenantConfiguration.cs` mapped only to `tenants` without `DbSet<` properties: cover `data-model.md` `Tenant.id`, `Tenant.owner_user_id`, `Tenant.name`, `Tenant.time_zone_id`, `Tenant.default_late_grace_minutes`, `Tenant.access_state`, `Tenant.access_state_changed_at_utc`, `Tenant.created_at_utc`, `Tenant.updated_at_utc` plus `uq_tenants_owner`, `ck_tenants_grace`, `ck_tenants_access_state`, `ix_tenants_access_state`, and `xmin`; keep cross-module navigation/query access out of this DbContext
- [X] T007 [P] Create domain entities in `backend/src/EducationManagement.Modules.PlatformOperations/Domain/Plan.cs`, `backend/src/EducationManagement.Modules.PlatformOperations/Domain/TenantSubscription.cs`, and `backend/src/EducationManagement.Modules.PlatformOperations/Domain/AuditLog.cs`, then configure Platform Operations persistence in `backend/src/EducationManagement.Modules.PlatformOperations/Infrastructure/PlatformOperationsDbContext.cs` and `backend/src/EducationManagement.Modules.PlatformOperations/Infrastructure/Configurations/PlanConfiguration.cs`, `TenantSubscriptionConfiguration.cs`, `AuditLogConfiguration.cs` mapped only to approved tables without `DbSet<` properties: cover `data-model.md` `Plan.id`, `Plan.code`, `Plan.name`, `Plan.monthly_price`, `Plan.currency`, `Plan.trial_days`, `Plan.grace_days`, `Plan.is_active`, `Plan.created_at_utc`, `Plan.updated_at_utc`; `TenantSubscription.id`, `TenantSubscription.tenant_id`, `TenantSubscription.plan_id`, `TenantSubscription.status`, `TenantSubscription.trial_starts_at_utc`, `TenantSubscription.trial_ends_at_utc`, `TenantSubscription.current_period_starts_at_utc`, `TenantSubscription.current_period_ends_at_utc`, `TenantSubscription.grace_ends_at_utc`, `TenantSubscription.created_at_utc`, `TenantSubscription.updated_at_utc`; `AuditLog.id`, `AuditLog.tenant_id`, `AuditLog.actor_user_id`, `AuditLog.actor_membership_id`, `AuditLog.platform_admin_user_id`, `AuditLog.action`, `AuditLog.entity_type`, `AuditLog.entity_id`, `AuditLog.before_json`, `AuditLog.after_json`, `AuditLog.reason`, `AuditLog.occurred_at_utc`, `AuditLog.correlation_id`, `AuditLog.client_ip`; preserve `Plan` `uq_plans_code`/`ck_plans_price`/`ck_plans_trial`/`ck_plans_grace`, `TenantSubscription` `uq_tenant_subscriptions_tenant`/`uq_tenant_subscriptions_tenant_id`/`ck_tenant_subscriptions_status`/`ck_tenant_subscriptions_trial`/`ck_tenant_subscriptions_period`/`ck_tenant_subscriptions_period_order`/`ck_tenant_subscriptions_grace`/`xmin`, and `AuditLog` `ck_audit_logs_actor`/indexes plus the approved `RESTRICT` cross-module FK behavior; no plan-management endpoints or role tables
- [X] T008 Implement ASP.NET Core Identity integration with a custom user store in `backend/src/EducationManagement.Modules.IdentityAccess/Infrastructure/Identity/ApprovedUserStore.cs`, register Identity services/password policy in `backend/src/EducationManagement.Modules.IdentityAccess/IdentityAccessModule.cs` and `backend/src/EducationManagement.API/StartupConfiguration.cs` using only approved `User.password_hash` and approved columns; use Identity `PasswordHasher`/`UserManager` pipeline without default EF stores, optional absent-table stores, lockout/security-stamp/claims/token columns, or role tables; configure default policy bounds (minimum 12, upper/lower/digit/non-alphanumeric, maximum 128) as deployment-configurable values
- [X] T009 [P] Define Identity & Access public contracts in `backend/src/EducationManagement.Modules.IdentityAccess/Contracts/IUserDirectory.cs`, `IMembershipDirectory.cs`, `IUserProvisioner.cs`, `IMembershipProvisioner.cs`, and related DTO/value records; contracts expose only safe fields and operations needed by signup, login eligibility, Tenant-context resolution, contact/account management, and revocation hooks; no DbContext leak, no cross-module entity model, no client-selectable TenantId parameter
- [X] T010 [P] Define Tenant Workspace public contracts in `backend/src/EducationManagement.Modules.TenantWorkspace/Contracts/ITenantDirectory.cs` and `ITenantProvisioner.cs` with safe Tenant context/access-state/provisioning DTOs; no client-controlled cross-Tenant lookup surface
- [X] T011 [P] Define Platform Operations public contracts in `backend/src/EducationManagement.Modules.PlatformOperations/Contracts/IPlanDirectory.cs`, `ISubscriptionProvisioner.cs`, and `IAuditWriter.cs` with plan lookup, subscription creation/query, and append-only audit write operations; expose no audit update/delete operation
- [X] T012 [P] Add the approved ADR-003 technical transaction coordinator abstraction and implementation in `backend/src/EducationManagement.BuildingBlocks/Persistence/IPostgresTransactionCoordinator.cs` and `PostgresTransactionCoordinator.cs`: open one `NpgsqlConnection`/PostgreSQL transaction from the shared `NpgsqlDataSource`, enlist participating module operations/scopes, and roll back all participating writes on failure; no Outbox, broker, MSMQ/RabbitMQ/Kafka, or distributed transaction
- [X] T013 Implement append-only audit writing and correlation-UUID bridging in `backend/src/EducationManagement.Modules.PlatformOperations/Infrastructure/AuditWriter.cs` and `backend/src/EducationManagement.BuildingBlocks/Observability/AuditCorrelation.cs`: insert with actor/user/membership/platform-admin references, action, entity type/id by value, redacted before/after JSON, optional reason, occurrence instant, UUID correlation (reuse valid UUID request correlation else generate request-scoped audit UUID and log alongside correlation string), optional privacy-reviewed client IP; redact secrets/PII; never update/delete `audit_logs`
- [X] T014 [P] Implement strict CORS policy setup in `backend/src/EducationManagement.API/Security/CorsConfiguration.cs`: exact-origin allow-list from `Cors:AllowedOrigins`, credentials only for exact listed origins, methods `GET`/`POST`/`PATCH`, headers `Authorization`/`Content-Type`/`X-CSRF-TOKEN`/`X-Correlation-ID`, expose `X-Correlation-ID`, bounded preflight max-age; reject wildcard, `null`, malformed, duplicate, or non-HTTPS deployed origins at startup; no reflected arbitrary origins
- [X] T015 [P] Implement ASP.NET Core antiforgery configuration and validation helper in `backend/src/EducationManagement.API/Security/AntiforgeryConfiguration.cs`: `HttpOnly` antiforgery cookie `Secure` outside Development, `SameSite=Strict`, `Path=/api/v1/auth`, no `Domain`; request token in login/refresh JSON and `GET /api/v1/auth/csrf`; validate `X-CSRF-TOKEN` via framework `IAntiforgery` before state changes and map failures to `403 CSRF_VALIDATION_FAILED` with zero state change and no secret logging
- [X] T016 [P] Implement named ASP.NET Core rate-limiting policies in `backend/src/EducationManagement.API/Security/RateLimitingConfiguration.cs` for `register`, `login`, `auth-cookie`, `auth-sensitive`, and `csrf` with configurable defaults from `contracts/security-controls.md`; use the built-in in-process single-instance store partitioned by connection client IP (no untrusted `X-Forwarded-For` bypass, no Redis/`DEF-T23` store), return `429 RATE_LIMIT_EXCEEDED` ProblemDetails plus `Retry-After` where supported, and apply no state change/token issuance on rejection
- [X] T017 [P] Implement structured-log/redaction helpers in `backend/src/EducationManagement.BuildingBlocks/Observability/SensitiveDataRedaction.cs` and extend `CorrelationIdMiddleware.cs`/logging configuration as needed so passwords, hashes, refresh/access tokens, cookies, CSRF secrets, `Authorization` headers, connection strings, request/response bodies, and unnecessary PII are never logged; preserve `X-Correlation-ID`
- [X] T018 Create the Identity & Access module migration history for `users` and `refresh_tokens` in `backend/src/EducationManagement.Modules.IdentityAccess/Migrations/` with the approved table/column types, named constraints, partial unique indexes, `xmin` concurrency, and no `AspNet*` or role tables; module owns its history in shared `public`; no API-startup application or runtime DDL
- [X] T019 Create the Tenant Workspace module migration history for `tenants` in `backend/src/EducationManagement.Modules.TenantWorkspace/Migrations/` with approved columns, `uq_tenants_owner`, checks, indexes, `xmin`, and cross-module FKs per `MODULE-OWNERSHIP-MAP.md`; module-owned history in shared `public`; no API-startup application or runtime DDL
- [X] T020 Create the Identity & Access follow-up migration for `tenant_memberships` in the existing Identity & Access module migration history (`backend/src/EducationManagement.Modules.IdentityAccess/Migrations/`) after `users`/`refresh_tokens` and `tenants` exist: add approved columns, FKs, `uq_tenant_memberships_tenant_user`, partial active-user/active-owner uniques, `uq_tenant_memberships_tenant_id`, checks, indexes, and `xmin`; preserve staged ownership-map order (no code cycle)
- [X] T021 Create the Platform Operations module migration history for `plans`, `tenant_subscriptions`, and `audit_logs` in `backend/src/EducationManagement.Modules.PlatformOperations/Migrations/` with approved columns/checks/indexes, cross-module FKs limited to ownership-map §4, `trg_audit_logs_no_update`/`prevent_audit_log_mutation()` append-only guard, and insert/select-only application role grants; module-owned history in shared `public`; no API-startup application or runtime DDL
- [X] T022 Implement the single approved Release 1 `plans` provisioning step in `backend/tools/EducationManagement.MigrationRunner/Provisioning/PlanProvisioning.cs` through the approved migration/seed approach **only when the exact approved plan code/name is defined**; do not invent a plan code, extra tier, or plan-management feature; preserve the approved single-plan values (`Plan.monthly_price` 99.00, `Plan.currency` EGP, `Plan.trial_days` 14, `Plan.grace_days` 7) and `data-model.md` `Plan.is_active`; fail signup safely if the row is missing/inactive
- [X] T023 Add the dedicated deployment-time migration entry point in `backend/tools/EducationManagement.MigrationRunner/Program.cs` (and its project file) that applies per-module migration histories in the binding order Identity & Access (`users`, `refresh_tokens`) → Tenant Workspace (`tenants`) → Identity & Access (`tenant_memberships`) → Platform Operations (`plans`, `tenant_subscriptions`, `audit_logs`) in shared `public`, serialized by a shared PostgreSQL advisory lock; never reference/run it from API startup and prohibit runtime DDL; add deployment/CI invocation documentation for the runner with no secrets
- [X] T024 Deliberately evolve migration/architecture guards in `backend/tests/EducationManagement.ArchitectureTests/NoMigrationsGuardTests.cs` and `Infrastructure/RepositoryPaths.cs` to validate the approved deployment-time model/runner boundary without weakening API-startup/runtime-DDL prohibitions: continue rejecting `EnsureCreated(`, API `Database.Migrate(`, runtime DDL, unapproved migration locations/order, and `AspNet*` tables; add explicit tests for runner order/advisory lock intent and preserve a reviewable guard change

**Checkpoint**: Foundation ready — schema mappings, module contracts, Identity mapping, transaction coordinator, audit/security plumbing, migrations, and migration runner design are in place; user stories may proceed after explicit implementation authorization.

---

## Phase 3: User Story 1 — Register a Teacher Account and Start the 14-Day Trial (Priority: P1) MVP

**Goal**: A prospective Teacher registers with email, Egyptian mobile number, or both plus password; atomic creation of User, owned Tenant, active Owner membership, and 14-day Trial subscription; immediate usability with no approval/OTP/verification; approved identifier validation/canonicalization and non-enumerating conflicts; public registration remains behind the launch gate.

**Independent Test**: With synthetic data only, register via email, via mobile, and via both; verify canonicalization equivalents, one active `Owner` membership, one `Trial` subscription with `Full` access/default timezone/grace/14-day trial, immediate login usability (login verified in US2), duplicate/conflict and validation failures, injected failure rollback, and plan-missing safe failure. Public-exposure cases remain gated.

### Tests for User Story 1

> **Write these tests first; they must fail before implementation. Schema-dependent tests remain gated until authorized migrations exist and use real PostgreSQL only (no InMemory/`EnsureCreated`/ad-hoc DDL).**

- [X] T025 [P] [US1] Add unit tests in `backend/tests/EducationManagement.UnitTests/Auth/UserIdentifierPolicyTests.cs` and `backend/tests/EducationManagement.UnitTests/Auth/RegistrationValidationTests.cs` covering approved `DEF-07` / `DEF-T05` email trim/uppercase, Egyptian mobile formats (`0`, `+20`, `0020`, spaces, hyphens) normalization to country code `20` without `+`, both/one/neither identifier rules, malformed/empty rejection, login classification by `@`, and non-enumerating conflict/validation outcome mapping
- [X] T026 [P] [US1] Add real-PostgreSQL integration tests in `backend/tests/EducationManagement.IntegrationTests/Auth/RegistrationTests.cs` tagged `Category=Integration` covering email/mobile/both registration, exact atomic rows and 14-day Trial/`Full`/`Africa/Cairo`/grace `0`, duplicate normalized identifiers returning stable `409 IDENTIFIER_CONFLICT`, missing/empty/malformed identifiers `400 VALIDATION_FAILED`, concurrent duplicate registration race, injected failure rollback for every participating module including audit, plan missing/inactive safe failure, and DB uniqueness/invariant constraints; mark public-exposure/launch cases gated per US6

### Implementation for User Story 1

- [X] T027 [P] [US1] Implement Identity & Access user provisioning and lookup in `backend/src/EducationManagement.Modules.IdentityAccess/Application/UserProvisioningService.cs` and `Infrastructure/UserDirectory.cs`: validate/canonicalize identifiers with `IUserIdentifierPolicy`, hash password through Identity, create `users` using approved fields (`data-model.md` `User.email`, `User.normalized_email`, `User.phone`, `User.normalized_phone`, `User.password_hash`, `User.is_active`, `User.two_factor_enabled`, timestamps), map partial unique violations to non-enumerating `409 IDENTIFIER_CONFLICT`, and expose no token/verification fields
- [X] T028 [P] [US1] Implement Tenant Workspace provisioning and directory operations in `backend/src/EducationManagement.Modules.TenantWorkspace/Application/TenantProvisioner.cs` and `Infrastructure/TenantDirectory.cs`: create `tenants` with `data-model.md` `Tenant.owner_user_id`, `Tenant.name`, `Tenant.time_zone_id=Africa/Cairo`, `Tenant.default_late_grace_minutes=0`, `Tenant.access_state=Full`, `Tenant.access_state_changed_at_utc`, timestamps; expose authoritative Tenant access-state reads through `ITenantDirectory` for later contexts
- [X] T029 [P] [US1] Implement Identity & Access membership provisioning/query in `backend/src/EducationManagement.Modules.IdentityAccess/Application/MembershipProvisioner.cs` and `Infrastructure/MembershipDirectory.cs`: create active `Owner` `tenant_memberships` with `data-model.md` `TenantMembership.tenant_id`, `TenantMembership.user_id`, `TenantMembership.membership_type`, `TenantMembership.status`, `TenantMembership.joined_at_utc`, `TenantMembership.revoked_at_utc=null`, timestamps; preserve one active membership per User/one active Owner per Tenant/unique pair invariants and expose safe active-membership queries
- [X] T030 [P] [US1] Implement Platform Operations plan lookup and subscription provisioning in `backend/src/EducationManagement.Modules.PlatformOperations/Application/SubscriptionProvisioner.cs` and `Infrastructure/PlanDirectory.cs`: read the single active approved `plans` row through `IPlanDirectory`, create `tenant_subscriptions` with `data-model.md` `TenantSubscription.tenant_id`, `TenantSubscription.plan_id`, `TenantSubscription.status=Trial`, `TenantSubscription.trial_starts_at_utc`, `TenantSubscription.trial_ends_at_utc` = start + 14 days, null current period/grace timestamps, timestamps; fail safely without partial rows when plan is missing/inactive; no plan-management endpoint
- [X] T031 [US1] Implement the API-layer Teacher signup orchestrator in `backend/src/EducationManagement.API/Auth/TeacherSignupOrchestrator.cs` using `IPostgresTransactionCoordinator` and module public contracts in the approved order User → Tenant → Owner membership → Trial subscription → append `AuthAccountCreated` audit; pass creation instant consistently, map duplicate identifiers to stable non-enumerating `409 IDENTIFIER_CONFLICT`, roll back every participating write including audit on any failure, and never access another module's DbContext/tables
- [X] T032 [US1] Implement `POST /api/v1/auth/register` in `backend/src/EducationManagement.API/Auth/RegistrationEndpoints.cs` with DTOs/validators in `backend/src/EducationManagement.API/Auth/Requests/RegisterRequest.cs`, `backend/src/EducationManagement.API/Auth/Validators/RegisterRequestValidator.cs`, and endpoint registration in `backend/src/EducationManagement.API/Auth/AuthEndpointRegistration.cs`: accept email/phone/both plus password/tenantName, return `201` safe user/tenant/membership/subscription DTO with no tokens/cookies/hash, apply `register` rate-limit policy, map all contract errors, set `Cache-Control: no-store`, and call `PublicRegistrationGate` before creating anything
- [X] T033 [US1] Implement the public-registration launch gate in `backend/src/EducationManagement.API/Auth/PublicRegistrationGate.cs` and wire it into registration endpoint/dependency registration: default to disabled and return safe not-exposed behavior; enable only when the explicit configuration flag is on **and** the approved manual-recovery SOP plus individually attributable Platform Admin/support operator identity are actually available; never guess or auto-enable, and keep launch-gate tests gated until those prerequisites are evidenced

**Checkpoint**: User Story 1 is independently implementable/testable once Foundation and authorized migrations exist; registration remains launch-gated until `DEF-08` / `DEF-T06` operational prerequisites are available.

---

## Phase 4: User Story 2 — Log In with Email or Mobile and Establish a Secure Session (Priority: P1)

**Goal**: Active eligible Users log in with email or Egyptian mobile number plus password, receive a short-lived Bearer access token for in-memory SPA use and a rotating refresh token only in the protected `em_refresh` cookie; failures are uniform/non-enumerating; no secrets leak.

**Independent Test**: With synthetic active accounts, log in with email and mobile (including canonical equivalents), verify deterministic classification, access-token header use/lifetime, protected cookie attributes, absence of refresh token in JSON/URL/logs, updated last-login and audit, uniform failures for wrong password/unknown/malformed/inactive/revoked/suspended cases, and allowed subscription statuses when Tenant is not suspended.

### Tests for User Story 2

> **Write these tests first; they must fail before implementation. Schema-dependent tests remain gated until authorized migrations exist and use real PostgreSQL only.**

- [X] T034 [P] [US2] Add unit tests in `backend/tests/EducationManagement.UnitTests/Auth/TokenPolicyTests.cs` and `backend/tests/EducationManagement.UnitTests/Auth/LoginFailureMappingTests.cs` covering JWT issuer/audience/lifetime/signature configuration, 256-bit refresh token generation/SHA-256 hashing/7-day expiry/new family per login, cookie attributes, identifier login classification, and uniform `401 INVALID_CREDENTIALS` mapping
- [X] T035 [P] [US2] Add real-PostgreSQL integration tests in `backend/tests/EducationManagement.IntegrationTests/Auth/LoginTests.cs` tagged `Category=Integration` covering email/mobile login, formatted-equivalent phone login, `@` classification, short-lived Bearer access token, `em_refresh` cookie flags (`HttpOnly`, `Secure` outside Development, `SameSite=Strict`, `Path=/api/v1/auth`, no `Domain`), no refresh token in JSON/URL/logs, last-login update and `AuthLoginSucceeded` audit, password hash never returned, and uniform non-enumerating failures for unknown/malformed identifier, wrong password, inactive User, missing/revoked membership, and `Suspended` Tenant while allowing `Trial`/`Active`/`GracePeriod`/`ReadOnly` subscriptions with non-suspended Tenant

### Implementation for User Story 2

- [X] T036 [US2] Implement short-lived signed JWT access-token issuance/validation contracts in `backend/src/EducationManagement.Modules.IdentityAccess/Application/AccessTokenService.cs` and `backend/src/EducationManagement.Modules.IdentityAccess/Contracts/IAccessTokenService.cs`: validate issuer/audience/signature/lifetime, use `sub` = User id, plan default 15-minute configurable lifetime, never include authoritative Tenant authorization, never persist/return in cookies/URLs/browser storage, and never log tokens
- [X] T037 [US2] Implement refresh-token generation/hash issuance in `backend/src/EducationManagement.Modules.IdentityAccess/Application/RefreshTokenService.cs` and `Contracts/IRefreshTokenService.cs`: generate 256-bit cryptographic base64url raw token, store only SHA-256 hash in `data-model.md` `RefreshToken.token_hash`, create new `RefreshToken.family_id` per login, set `RefreshToken.issued_at_utc`/`RefreshToken.expires_at_utc` (plan default 7 days), and keep raw token only for response-cookie transport with no logging it
- [X] T038 [US2] Implement the login use case in `backend/src/EducationManagement.Modules.IdentityAccess/Application/LoginService.cs` and its endpoint-facing DTO contract: classify/canonicalize identifier, look up via `User.normalized_email`/`User.normalized_phone` using approved unique indexes, verify password through Identity with dummy-hash verification when no User exists, enforce active `User.is_active`, active `TenantMembership.status`, and Tenant not `Suspended` through module contracts, allow all approved subscription statuses when Tenant is not suspended, update `User.last_login_at_utc`/`User.updated_at_utc`, issue access token plus new refresh token/family, and append `AuthLoginSucceeded` audit in one shared transaction; return uniform `401 INVALID_CREDENTIALS` with no tokens/cookies on all credential/eligibility failures
- [X] T039 [US2] Configure JWT Bearer authentication middleware and failure mapping in `backend/src/EducationManagement.API/Security/JwtBearerConfiguration.cs` and `backend/src/EducationManagement.API/Program.cs` (plus `StartupConfiguration.cs` wiring): validate issuer/audience/signature/lifetime, accept only `Authorization: Bearer`, map absent/invalid/expired/tampered token to `401 AUTHENTICATION_REQUIRED` ProblemDetails with no data, never accept token from cookie/query/storage, no token logging, and keep Tenant authorization server-resolved
- [X] T040 [US2] Implement `POST /api/v1/auth/login` in `backend/src/EducationManagement.API/Auth/LoginEndpoints.cs` with `Auth/Requests/LoginRequest.cs` and `Auth/Responses/AuthSessionResponse.cs`: return access token/expiry, CSRF request token, and safe user/tenant/membership summary only; set `em_refresh` cookie with contract attributes and antiforgery cookie via configured helper; no refresh token in body; no `Set-Cookie` on failures; apply `login` rate-limit policy and `Cache-Control: no-store`

**Checkpoint**: User Story 2 login/token issuance works independently once Foundation and US1 synthetic data/migrations are available; US3 adds protected Tenant context/session.

---

## Phase 5: User Story 3 — Resolve Tenant Context Server-Side and Enforce Isolation (Priority: P1)

**Goal**: Every protected request resolves Tenant context only from the authenticated User's single active `TenantMembership` plus authoritative User/membership/Tenant state; client-supplied `TenantId` never selects a Tenant; ineligible Users/memberships/Tenants are denied before data is read; cross-Tenant access is rejected; protected session endpoint returns only own safe context.

**Independent Test**: With two synthetic Tenants/Users, authenticate as Tenant A and call `GET /api/v1/auth/session` and protected middleware paths while injecting Tenant B ids in headers/query/route/body; verify no switch/cross-Tenant data, immediate denial after deactivation/revocation/suspension, database invariants reject duplicate active membership/owner, and every protected path introduced gets isolation coverage.

### Tests for User Story 3

> **Write these tests first; they must fail before implementation. Schema-dependent tests remain gated until authorized migrations exist and use real PostgreSQL only.**

- [X] T041 [P] [US3] Add unit tests in `backend/tests/EducationManagement.UnitTests/Auth/TenantContextResolverTests.cs` covering authoritative membership/access-state eligibility matrix, active User/membership/Tenant rules, ignoring client `TenantId`, and deterministic `401` vs `403 TENANT_ACCESS_DENIED` mapping
- [X] T042 [P] [US3] Add real-PostgreSQL integration tests in `backend/tests/EducationManagement.IntegrationTests/Auth/SessionTests.cs` and `backend/tests/EducationManagement.IntegrationTests/Security/TenantIsolationTests.cs` tagged `Category=Integration` covering protected `GET /api/v1/auth/session` safe context, two-Tenant forged `TenantId` in header/query/route/body, cross-Tenant direct-object attempts, inactive User/revoked membership/`Suspended` Tenant denial, immediate revocation effect without cache, no Tenant B metadata, and DB rejection of second active membership/owner/Tenant

### Implementation for User Story 3

- [X] T043 [US3] Implement server-side Tenant context types/resolver in `backend/src/EducationManagement.API/Security/TenantContext.cs` and `TenantContextResolver.cs` using only `IMembershipDirectory`/`ITenantDirectory` public contracts to resolve the authenticated User's single active membership and Tenant access state on every request; reject inactive User, missing/revoked membership, or `Suspended` Tenant; attach context only server-side with no authorization cache and never trust client `TenantId`
- [X] T044 [US3] Implement Tenant-context middleware and authorization policy wiring in `backend/src/EducationManagement.API/Security/TenantContextMiddleware.cs`, `TenantAuthorizationPolicy.cs`, and `Program.cs`: require active Tenant context for protected routes, map missing/invalid access token to `401 AUTHENTICATION_REQUIRED` and authenticated-but-ineligible to `403 TENANT_ACCESS_DENIED`, ensure no handler runs before denial, and leave future Tenant-scoped queries contract-ready without adding business endpoints
- [X] T045 [US3] Implement `GET /api/v1/auth/session` in `backend/src/EducationManagement.API/Auth/SessionEndpoints.cs` with `Auth/Responses/SessionResponse.cs`: protected by valid access token plus resolved active Tenant context, return only safe user/tenant/membership fields from server context, never return tokens/cookies/secrets or accept client TenantId, and set `Cache-Control: no-store`
- [X] T046 [US3] Add endpoint authorization integration in `backend/src/EducationManagement.API/Auth/AuthEndpointRegistration.cs` and protected-route test fixture support in `backend/src/EducationManagement.Modules.IdentityAccess/Application/AccountEligibilityService.cs`: expose server-side active User/membership/Tenant checks for login/refresh/session reuse without duplicating rules, and document/verify that any future protected route uses the same Tenant-context authorization policy

**Checkpoint**: User Story 3 protects all introduced endpoints and enforces cross-Tenant isolation with no client-selected Tenant.

---

## Phase 6: User Story 4 — Rotate Refresh Tokens, Detect Reuse, and Revoke Sessions (Priority: P1)

**Goal**: Refresh rotates every valid refresh token under a row lock in the same family, links the replaced token, issues new short-lived access token and updated cookie; reuse of rotated/revoked tokens revokes the whole family with `ReuseDetected`; logout, password change, deactivation, and membership revocation revoke tokens using only approved reasons; CSRF is required before cookie-authenticated mutations.

**Independent Test**: Start synthetic sessions and verify rotation/linkage/hash-only storage, replay family revocation leaving unrelated families working, expired/malformed/revoked rejection, concurrent refresh serialization, logout revocation/idempotency, password-change/deactivation/membership-revocation reasons, and CSRF failure zero state change with real PostgreSQL.

### Tests for User Story 4

> **Write these tests first; they must fail before implementation. Schema-dependent tests remain gated until authorized migrations exist and use real PostgreSQL only.**

- [X] T047 [P] [US4] Add unit tests in `backend/tests/EducationManagement.UnitTests/Auth/RefreshTokenRotationTests.cs` covering issued/usable/replaced/revoked/expired state transitions, SHA-256 matching, approved revocation reason set (`Logout`, `PasswordChanged`, `ReuseDetected`, `MembershipRevoked`, `AdminRevoked`), reuse detection/family revocation rules, and no new reason for contact changes
- [X] T048 [P] [US4] Add real-PostgreSQL integration tests in `backend/tests/EducationManagement.IntegrationTests/Auth/RefreshTokenTests.cs` tagged `Category=Integration` covering rotation in same family with `replaced_by_token_id` linkage and hash-only storage, reuse of rotated/revoked token yielding `401 REFRESH_TOKEN_REUSED` with whole-family `ReuseDetected` revocation/audit/cookie clear and unrelated family unaffected, expired/malformed/unknown/revoked token `401 REFRESH_TOKEN_INVALID`, concurrent refresh row-lock outcome, and post-token eligibility denial for inactive User/revoked membership/suspended Tenant
- [X] T049 [P] [US4] Add real-PostgreSQL integration tests in `backend/tests/EducationManagement.IntegrationTests/Auth/LogoutAndRevocationTests.cs` tagged `Category=Integration` covering logout with valid cookie+CSRF revoking presented family `Logout`, cookie clear, safe idempotent 204 for missing/invalid/revoked cookie, no token validity leak; membership revocation `MembershipRevoked`, User deactivation `AdminRevoked`, and all-user password-change token revocation `PasswordChanged`; only approved reasons and audit rows without secrets

### Implementation for User Story 4

- [X] T050 [US4] Implement row-locked refresh-token rotation and persistence in `backend/src/EducationManagement.Modules.IdentityAccess/Application/RefreshTokenRotationService.cs` and `Infrastructure/RefreshTokenRepository.cs`: lock the presented token by `data-model.md` `RefreshToken.token_hash`, validate `RefreshToken.expires_at_utc` and `RefreshToken.revoked_at_utc`/`revoked_reason`, insert new token in same `RefreshToken.family_id`, set old `RefreshToken.replaced_by_token_id` and unusable representation satisfying `ck_refresh_tokens_revoked`, return only new raw token/access token for cookie/body transport, detect reuse and revoke entire family with `ReuseDetected`, clear cookie, audit `AuthRefreshTokenReuseDetected` without token values, and issue nothing on failure
- [X] T051 [US4] Implement refresh-token revocation and account-state hooks in `backend/src/EducationManagement.Modules.IdentityAccess/Application/RefreshTokenRevocationService.cs`, `MembershipRevocationService.cs`, and `UserDeactivationService.cs`: revoke presented family with `Logout`, all active User tokens with `PasswordChanged`, affected tokens with `MembershipRevoked` on membership revocation, and affected tokens with `AdminRevoked` on administrative User deactivation; update `TenantMembership.status`, `TenantMembership.revoked_at_utc`, `TenantMembership.updated_at_utc`, `User.is_active`, `User.updated_at_utc`, and refresh-token revocation fields transactionally; append `AuthLogout`/`AuthRefreshTokenRevoked` through `IAuditWriter`; expose no HTTP admin endpoint
- [X] T052 [US4] Implement safe refresh-cookie writing/clearing helper in `backend/src/EducationManagement.API/Security/AuthCookieWriter.cs` using configured `em_refresh` settings: `HttpOnly`, `Secure` outside explicit local Development, `SameSite=Strict` default/configurable only through approved deployment security config, `Path=/api/v1/auth`, no `Domain`, configured max-age; never place raw token in URL/body/logs; clear with expired cookie on logout, refresh invalid/reuse, and password change
- [X] T053 [US4] Implement `GET /api/v1/auth/csrf` in `backend/src/EducationManagement.API/Auth/CsrfEndpoints.cs`: issue/refresh only antiforgery cookie and request token through configured `IAntiforgery` helper, no access/refresh token or authentication, `Cache-Control: no-store`, no secret in URL/logs, apply `csrf` rate-limit policy
- [X] T054 [US4] Implement `POST /api/v1/auth/refresh` in `backend/src/EducationManagement.API/Auth/RefreshEndpoints.cs` and `Auth/Requests`/`Responses` DTOs as needed: require valid `em_refresh` cookie plus valid `X-CSRF-TOKEN` validated **before** any rotation/revocation; call rotation service, re-check User/membership/Tenant eligibility via `AccountEligibilityService` (uniform `401 INVALID_CREDENTIALS` for post-token eligibility failures with cookie clear and no new tokens), return only accessToken/accessTokenExpiresAtUtc/csrfToken, update `em_refresh` cookie, map `CSRF_VALIDATION_FAILED`/`REFRESH_TOKEN_INVALID`/`REFRESH_TOKEN_REUSED`/`RATE_LIMIT_EXCEEDED`, and set `Cache-Control: no-store`
- [X] T055 [US4] Implement `POST /api/v1/auth/logout` in `backend/src/EducationManagement.API/Auth/LogoutEndpoints.cs`: require valid `X-CSRF-TOKEN` before state change; read optional `em_refresh` cookie; if valid active token/family revoke with `Logout`, clear cookie, append logout audit; if absent/invalid/already revoked return safe idempotent `204 No Content` without revealing validity or creating a session; never log token/cookie; apply `auth-cookie` rate-limit policy

**Checkpoint**: User Story 4 delivers secure token rotation/reuse revocation/logout/CSRF-gated cookie flows; US5 extends password/contact changes using the same revocation service.

---

## Phase 7: User Story 5 — Change Password and Manage Account Contact Details Safely (Priority: P2)

**Goal**: An authenticated active-context User changes password only with correct current password (revoking all prior refresh tokens with `PasswordChanged`), and adds/changes email/mobile only with current password and approved canonicalization/uniqueness rules, non-enumerating `409 IDENTIFIER_CONFLICT`, no OTP/verification, and no new refresh-token revocation reason.

**Independent Test**: With active synthetic Users and contexts, test correct/wrong/missing current password and policy failures for password change; test contact add/change with current password, canonical equivalents, invalid/missing/allowed identifier combinations, conflicts, no OTP/verification side effect, and no token revocation/new reason; verify old/new password behavior and audit redaction on real PostgreSQL.

### Tests for User Story 5

> **Write these tests first; they must fail before implementation. Schema-dependent tests remain gated until authorized migrations exist and use real PostgreSQL only.**

- [X] T056 [P] [US5] Add unit tests in `backend/tests/EducationManagement.UnitTests/Auth/PasswordPolicyTests.cs` and `backend/tests/EducationManagement.UnitTests/Auth/ContactChangeValidationTests.cs` covering configured password policy bounds/error mapping, current-password verification failure distinction, contact identifier canonicalization/at-least-one-remaining rule, and non-enumerating conflict mapping
- [X] T057 [P] [US5] Add real-PostgreSQL integration tests in `backend/tests/EducationManagement.IntegrationTests/Auth/PasswordChangeTests.cs` tagged `Category=Integration` covering correct current password plus policy-compliant new password updating `User.password_hash`/`updated_at_utc`, all active refresh tokens revoked only with `PasswordChanged`, old password failing/new succeeding, audit `AuthPasswordChanged` with no secrets, wrong/missing current password `400 CURRENT_PASSWORD_INVALID` and policy failure `400 PASSWORD_POLICY_VIOLATION` with zero change/revocation, and cross-Tenant denial
- [X] T058 [P] [US5] Add real-PostgreSQL integration tests in `backend/tests/EducationManagement.IntegrationTests/Auth/ContactDetailsTests.cs` tagged `Category=Integration` covering current-password requirement, approved `DEF-07` / `DEF-T05` canonicalization/validation and at-least-one-identifier invariant, equivalent identifier conflict `409 IDENTIFIER_CONFLICT` non-enumerating with unchanged account, no OTP/email/SMS/WhatsApp side effect or verified flag, no new refresh-token revocation reason and no token revocation merely because of contact change, redacted `AuthContactChanged` audit, and cross-Tenant denial

### Implementation for User Story 5

- [X] T059 [P] [US5] Implement password change through Identity in `backend/src/EducationManagement.Modules.IdentityAccess/Application/PasswordChangeService.cs`: require current-password verification against stored `User.password_hash`, enforce configured Identity password policy server-side, update `User.password_hash`/`User.updated_at_utc`, revoke all active User refresh tokens with `PasswordChanged` in the same transaction using `RefreshTokenRevocationService`, append `AuthPasswordChanged` audit without passwords/hashes, map wrong/missing current password to `CURRENT_PASSWORD_INVALID` and policy failure to `PASSWORD_POLICY_VIOLATION`; failed attempts change nothing and revoke nothing
- [X] T060 [P] [US5] Implement contact-details change in `backend/src/EducationManagement.Modules.IdentityAccess/Application/ContactDetailsService.cs`: require current-password verification, apply `IUserIdentifierPolicy` validation/canonicalization, enforce at least one identifier remains and omitted fields unchanged, update `User.email`, `User.normalized_email`, `User.phone`, `User.normalized_phone`, `User.updated_at_utc`, map normalized uniqueness conflicts to stable non-enumerating `409 IDENTIFIER_CONFLICT` with full rollback, send no OTP/messaging, never mark verified, add no new refresh-token revocation reason and no token revocation merely for contact change, append redacted `AuthContactChanged` audit
- [X] T061 [US5] Implement `POST /api/v1/auth/password/change` in `backend/src/EducationManagement.API/Auth/PasswordEndpoints.cs` with `Auth/Requests/ChangePasswordRequest.cs` and validator: require valid Bearer access token plus active Tenant context; no CSRF required for Bearer endpoint; success `204 No Content`, clear `em_refresh` cookie if present; map `CURRENT_PASSWORD_INVALID`/`PASSWORD_POLICY_VIOLATION`/`VALIDATION_FAILED`/`AUTHENTICATION_REQUIRED`/`TENANT_ACCESS_DENIED`; apply `auth-sensitive` rate-limit policy; `Cache-Control: no-store`
- [X] T062 [US5] Implement `PATCH /api/v1/account/contact-details` in `backend/src/EducationManagement.API/Account/ContactDetailsEndpoints.cs` with `backend/src/EducationManagement.API/Account/Requests/UpdateContactDetailsRequest.cs`, response DTO, and `AccountEndpointRegistration.cs`: require valid Bearer access token plus active Tenant context; return safe email/phone summary only; never set verified flag or send OTP/messaging; map conflict `409 IDENTIFIER_CONFLICT` and validation errors; no new refresh-token reason; apply `auth-sensitive` rate-limit policy; `Cache-Control: no-store`; register endpoint in `Program.cs`

**Checkpoint**: User Story 5 delivers safe credential/contact maintenance; US6 verifies all cross-cutting controls and absence/launch invariants.

---

## Phase 8: User Story 6 — Rely on Security Controls and Automated Verification (Priority: P2)

**Goal**: A reviewer/maintainer can rely on server-side CSRF, strict CORS, HTTPS/Secure transport outside Development, configurable rate limiting/anti-brute-force, secret redaction, append-only audit, real-PostgreSQL/security/architecture suites, and explicit absence/launch-gate checks for manual recovery and public registration.

**Independent Test**: Run the security/unit/integration/architecture suites against real PostgreSQL and captured logs/responses/errors/audit rows: invalid CSRF causes zero state change; disallowed origins receive no credentialed access; bursts return stable 429 with no state change; no secret leaks outside intended transport; audit update/delete fails via trigger; no recovery endpoints/tooling exist; public registration remains disabled until prerequisites are available.

### Tests for User Story 6

> **Write these tests first; they must fail before implementation/hardening. Schema-dependent tests remain gated until authorized migrations exist and use real PostgreSQL only.**

- [X] T063 [P] [US6] Add unit tests in `backend/tests/EducationManagement.UnitTests/Auth/AuthSecurityConfigurationTests.cs` and `backend/tests/EducationManagement.UnitTests/Observability/SensitiveDataRedactionTests.cs` covering startup validation for missing/short JWT key, invalid lifetimes, invalid cookie settings outside Development, malformed/duplicate/wildcard/`null` CORS origins, missing connection string without value leakage, CORS exact-origin matching, cookie attribute calculation, audit UUID correlation bridge, and redaction of all secret classes
- [X] T064 [P] [US6] Add real-PostgreSQL integration/security tests in `backend/tests/EducationManagement.IntegrationTests/Security/CsrfCorsRateLimitTests.cs` tagged `Category=Integration` covering missing/mismatched/malformed/replayed CSRF on refresh/logout with zero rotation/revocation/cookie-clear, valid CSRF success, allowed-origin credentialed CORS and unlisted/lookalike/`null` denial, wildcard-with-credentials startup rejection, HTTPS/`Secure` behavior outside Development, bursts above each configurable rate-limit policy returning stable `429 RATE_LIMIT_EXCEEDED` + `Retry-After` with no account/token/state change, spoofed `X-Forwarded-For` not resetting partition, concurrent limit races, and no Redis dependency
- [X] T065 [P] [US6] Add real-PostgreSQL security tests in `backend/tests/EducationManagement.IntegrationTests/Security/SecretLeakageAndAuditTests.cs` tagged `Category=Integration`: capture Serilog output, response headers/bodies, error ProblemDetails, URLs, and `audit_logs` rows across all auth/account flows and injected failures; assert zero password/hash/raw refresh token/cookie/CSRF/Authorization/connection-string occurrences outside the single intended token-body/cookie transport, refresh token absent from all JSON/URLs, correlation IDs present, attributable audit events appended with redacted payloads, audit update/delete fails through `trg_audit_logs_no_update`, and failed signup rolls back its audit row
- [X] T066 [P] [US6] Add absence/launch-gate tests in `backend/tests/EducationManagement.IntegrationTests/Security/RecoveryAndLaunchGateTests.cs` tagged `Category=Integration`: assert no self-service forgot-password/reset/OTP/email/SMS/WhatsApp/public recovery endpoint, contact restoration, automated recovery, or new internal recovery tooling exists; registration route is not exposed/enabled/launched while the launch gate is disabled; keep public-exposure cases gated/red-marked until the approved manual-recovery SOP and individually attributable Platform Admin/support operator identity are available; verify the approved SOP audit contract requires `data-model.md` `AuditLog.platform_admin_user_id` (and no anonymous/shared actor) without implementing recovery tooling

### Implementation for User Story 6

- [X] T067 [US6] Wire and harden transport/security middleware in `backend/src/EducationManagement.API/Security/TransportSecurityConfiguration.cs`, `backend/src/EducationManagement.API/Program.cs`, and `backend/src/EducationManagement.API/StartupConfiguration.cs`: apply strict CORS policy, HTTPS requirement outside Development, `Secure` cookie policy outside Development, `Cache-Control: no-store` on auth/account paths, safe error handling, configured antiforgery/rate-limit middleware order, and startup validation from `contracts/security-controls.md`; no secrets/bodies/headers logged and no wildcard/credentials weakness
- [X] T068 [US6] Add/extend architecture tests in `backend/tests/EducationManagement.ArchitectureTests/AuthSchemaAndBoundaryTests.cs` and existing architecture test files to enforce approved table ownership (`users`, `refresh_tokens`, `tenant_memberships`, `tenants`, `plans`, `tenant_subscriptions`, `audit_logs`), no `AspNet*`/renamed approved tables, no cross-module DbContext/Domain/Infrastructure references, cross-module FK allow-list, custom Identity store mapping, no API-startup migration/runtime DDL, and deliberate migration/migration-runner guard behavior; keep existing Sprint 1 architecture/guard tests passing without unauthorized weakening

**Checkpoint**: User Story 6 closes the security verification gates and records remaining operational/launch holds explicitly.

---

## Phase 9: Polish & Cross-Cutting Concerns

**Purpose**: Cross-story documentation, edge-case/concurrency coverage, and final authorized verification evidence.

- [X] T069 [P] Add/maintain OpenAPI metadata for all auth/account endpoints, DTOs, error codes, and security schemes in `backend/src/EducationManagement.API/OpenApi/AuthOpenApi.cs` and `backend/src/EducationManagement.API/Program.cs`; expose no persistence entity/secret and keep routes under `/api/v1`
- [X] T070 [P] Add edge-case/concurrency integration tests in `backend/tests/EducationManagement.IntegrationTests/Auth/AuthConcurrencyAndEdgeCaseTests.cs` tagged `Category=Integration` covering concurrent duplicate registration, clock/day-boundary trial exactly +14 days, concurrent refresh strict-rotation/reuse handling, malformed/expired/wrongly signed tokens, forged `TenantId` across every introduced endpoint, all approved subscription statuses with non-suspended Tenant, and cross-Tenant authorization on each protected endpoint; synthetic data only
- [X] T071 Run the authorized backend verification gates and record actual observed evidence in `specs/002-teacher-auth-foundation/quickstart.md` (update only after explicit implementation authorization and approved migrations exist): restore locked, build `-warnaserror`, `dotnet format --verify-no-changes`, non-integration tests, `ConnectionStrings__Test` real-PostgreSQL integration tests, V1–V8 scenarios applicable after launch prerequisites; never claim results before commands run and never use test DDL/InMemory
- [X] T072 [P] During authorized implementation, update stale migration-related XML comments in `backend/src/EducationManagement.BuildingBlocks/Persistence/ModuleDbContext.cs` and module DbContext files to reference the approved `DEF-15` / `DEF-T13` deployment-time runner instead of "deferred by DEF-T13"; do not weaken guards or alter runtime behavior as part of comment cleanup
- [X] T073 Perform final scope/governance hygiene audit in `backend/` and `specs/002-teacher-auth-foundation/`: confirm no Angular/SPA, Platform Admin/MFA, RBAC matrix beyond auth, recovery/OTP/messaging, payments/attendance/QR/scheduling/reports, MediatR/Redis/broker/Outbox, `AspNet*` tables, real student/children/guardian data, or API-startup migrations/runtime DDL were introduced; confirm public registration remains disabled until the approved manual-recovery SOP and individual operator identity exist; review `git status`/diff and CI results against the approved gates

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies — can start after explicit implementation authorization.
- **Foundational (Phase 2)**: Depends on Setup completion — **BLOCKS all user stories**. Includes the approved migration runner/migrations and security plumbing required before story work.
- **User Stories (Phases 3–8)**: All depend on Foundational completion. Logical delivery order is US1 → US2 → US3 → US4 → US5 → US6 (all P1 stories US1–US4 first, then P2 stories US5–US6), with parallel test/component work where files are independent.
- **Polish (Phase 9)**: Depends on all desired user stories and US6 controls/tests being complete.
- **Operational launch gate**: Public registration exposure/launch additionally depends on approved `DEF-08` / `DEF-T06` manual-recovery SOP and an individually attributable Platform Admin/support operator identity being actually available; this is not satisfied by implementation tasks alone.

### User Story Dependencies

- **US1 (P1)**: Can start after Phase 2; independently testable for signup/trial atomicity and validation using synthetic data. No dependency on US2–US6.
- **US2 (P1)**: Can start after Phase 2; login/token tests can seed synthetic approved-schema User/membership/Tenant data, but practical delivery follows US1. Uses shared Identity/token/eligibility contracts.
- **US3 (P1)**: Can start after Phase 2; depends on US2 JWT issuance for realistic Bearer-token integration tests; independently verifies Tenant context/isolation and session endpoint.
- **US4 (P1)**: Depends on Phase 2 + US2 cookie/antiforgery/eligibility flow (and US3 context/eligibility where protected flows are exercised); independently verifies rotation/reuse/logout/revocation.
- **US5 (P2)**: Depends on US2 access token, US3 active Tenant context, and US4 revocation service (`PasswordChanged`) for full integration; independently verifies password/contact rules.
- **US6 (P2)**: Depends on US1–US5 implementation and shared security plumbing; verifies/controls all cross-cutting gates and absence/launch invariants.

### Within Each User Story

- Tests (if included) MUST be written and FAIL before implementation; schema-dependent integration tests must remain gated until authorized migrations provision the approved tables.
- Shared models/configurations/contracts are in Phase 2; story services follow module contract boundaries, then endpoints, then integration/hardening.
- Each module owns only its DbContext/tables; no cross-module DbContext or Domain/Infrastructure reference; use public contracts and the approved transaction coordinator.
- Story complete and independent checkpoint passed before moving to the next priority.

### Parallel Opportunities

- **Setup**: after T001, T002 and T003 (`[P]`) can run in parallel (different files/configuration/error infrastructure).
- **Foundational**: T004, T005, T006, T007, T009, T010, T011, T012, T014, T015, T016, and T017 (`[P]`) can run in parallel where files/projects are distinct (identifier policy, per-module entities/configs, contracts, coordinator, API security plumbing, redaction). T008 depends on T005; T013 depends on T007/T011; T018 depends on T005; T019 depends on T006; T020–T024 have order dependencies (IdentityAccess history follow-up, Platform Operations history, plan provisioning, runner, guard evolution).
- **US1**: T025 ∥ T026; T027 ∥ T028 ∥ T029 ∥ T030 (`[P]`) once Foundation contracts/entities exist; then T031 orchestrator, T032 endpoint, T033 launch gate.
- **US2**: T034 ∥ T035; shared token services/endpoint wiring should follow the contract order T036→T037→T038→T039→T040.
- **US3**: T041 ∥ T042; implementation T043→T044→T045→T046.
- **US4**: T047 ∥ T048 ∥ T049; implementation T050→T051→T052→T053→T054→T055.
- **US5**: T056 ∥ T057 ∥ T058; T059 ∥ T060 (`[P]`) after shared auth/revocation contracts exist, then T061/T062 endpoints.
- **US6**: T063 ∥ T064 ∥ T065 ∥ T066; T067/T068 can run in parallel after T063–T066 are defined.
- **Polish**: T069 ∥ T070 ∥ T072; T071/T073 after all desired stories/tests complete.

---

## Parallel Example: User Story 1

```text
Task: "Add identifier/validation unit tests in backend/tests/EducationManagement.UnitTests/Auth/UserIdentifierPolicyTests.cs and RegistrationValidationTests.cs"
Task: "Add real-PostgreSQL registration/rollback tests in backend/tests/EducationManagement.IntegrationTests/Auth/RegistrationTests.cs"
```

## Parallel Example: User Story 2

```text
Task: "Add token/login mapping unit tests in UnitTests/Auth/TokenPolicyTests.cs and LoginFailureMappingTests.cs"
Task: "Add real-PostgreSQL login/cookie/audit tests in IntegrationTests/Auth/LoginTests.cs"
```

## Parallel Example: User Story 3

```text
Task: "Add Tenant context resolver unit tests in UnitTests/Auth/TenantContextResolverTests.cs"
Task: "Add session and cross-Tenant isolation integration tests in IntegrationTests/Auth/SessionTests.cs and IntegrationTests/Security/TenantIsolationTests.cs"
```

## Parallel Example: User Story 4

```text
Task: "Add refresh rotation unit tests in UnitTests/Auth/RefreshTokenRotationTests.cs"
Task: "Add refresh/rotation integration tests in IntegrationTests/Auth/RefreshTokenTests.cs"
Task: "Add logout/revocation integration tests in IntegrationTests/Auth/LogoutAndRevocationTests.cs"
```

## Parallel Example: User Story 5

```text
Task: "Add password/contact validation unit tests in UnitTests/Auth/PasswordPolicyTests.cs and ContactChangeValidationTests.cs"
Task: "Add password change integration tests in IntegrationTests/Auth/PasswordChangeTests.cs"
Task: "Add contact details integration tests in IntegrationTests/Auth/ContactDetailsTests.cs"
```

## Parallel Example: User Story 6

```text
Task: "Add security config/redaction unit tests in UnitTests/Auth/AuthSecurityConfigurationTests.cs and UnitTests/Observability/SensitiveDataRedactionTests.cs"
Task: "Add CSRF/CORS/rate-limit integration tests in IntegrationTests/Security/CsrfCorsRateLimitTests.cs"
Task: "Add secret-leakage/audit integrity integration tests in IntegrationTests/Security/SecretLeakageAndAuditTests.cs"
Task: "Add absence/launch-gate tests in IntegrationTests/Security/RecoveryAndLaunchGateTests.cs"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1 Setup after explicit implementation authorization.
2. Complete Phase 2 Foundational (including approved migrations/runner prerequisites; no API startup migration).
3. Complete Phase 3 User Story 1 registration/trial slice.
4. **STOP and VALIDATE**: Test US1 independently with synthetic data; keep public registration launch gate disabled.
5. Do not claim public launch readiness until `DEF-08` / `DEF-T06` prerequisites and operator identity are available.

### Incremental Delivery

1. Setup + Foundational → foundation and approved schema/migration runner design.
2. US1 → test signup/14-day Trial atomically.
3. US2 → test login/token/cookie issuance and non-enumeration.
4. US3 → test server-side Tenant context/isolation/session.
5. US4 → test rotation/reuse/logout/revocation/CSRF.
6. US5 → test password change/contact management.
7. US6 → complete security/architecture/secret-leakage/audit/absence/launch-gate verification.
8. Polish: OpenAPI, edge/concurrency coverage, actual command evidence, scope audit.

### Parallel Team Strategy

1. Team completes Setup + Foundational together; split independent module persistence/config/contract/plumbing tasks.
2. After Foundational, developers can split by module/contract surface with integration checkpoints; test authors write story tests in parallel per file.
3. Keep US1–US4 in priority order for integration dependencies (login/context/refresh/revocation); US5/US6 follow or harden in parallel where contracts allow.
4. Re-run locked restore/build/format/unit/architecture/real-PostgreSQL integration suites and architecture guards after merging any work.

---

## Notes

- `[P]` tasks use different files or modules and have no dependency on incomplete tasks; tasks with explicit dependency order are unmarked.
- `[USn]` labels map every story-phase task to its spec user story for traceability.
- Shared model/config tasks explicitly cite every constrained field in `data-model.md` using `Entity.field`; implementation must preserve all named checks, indexes, FKs, `xmin`, enum values, and append-only constraints.
- Schema-dependent tests are intentionally gated/red-marked until authorized implementation and approved module migrations exist; never substitute EF InMemory, SQLite, `EnsureCreated`, temporary schema DDL, or API-startup migration.
- No implementation, migration, seed, dependency, `tasks.md` execution, or public registration launch is authorized by this task list; only generation of this planning artifact is complete.

## Phase 10: Convergence

**Status**: Complete (2026-12-27). All eight convergence findings are implemented and covered by integration tests passing on a fresh real-PostgreSQL database (part of the 66 integration tests).

- [X] T074 CRITICAL: Add insert/select-only application-role grants for `audit_logs` in the Platform Operations migration (and verify update/delete remain denied) per Constitution VIII.3 / FR-028 / security-controls §7 / T021 (missing)
- [X] T075 CRITICAL: Make administrative User deactivation revoke all associated active refresh tokens with `AdminRevoked` transactionally and update the integration test to exercise the deactivation hook without calling `RevokeAllForUserAsync` separately per Constitution VII.4 / FR-015 / security-controls §5 / T051 (partial)
- [X] T076 Treat presentation of any already-replaced or revoked refresh token as reuse: revoke the whole family with `ReuseDetected`, return `REFRESH_TOKEN_REUSED` while keeping unknown/malformed/expired as `REFRESH_TOKEN_INVALID`, clear the cookie, write `AuthRefreshTokenReuseDetected` audit, and add integration coverage per FR-013 / security-controls §5 / T050 (contradicts)
- [X] T077 Restructure `POST /api/v1/auth/refresh` post-token eligibility failure handling so the response clears the `em_refresh` cookie while issuing no tokens and preserving transactional rollback, and add integration coverage per auth-api §4 / T054 (partial)
- [X] T078 Append `AuthRefreshTokenRevoked` audit entries in the same transaction for proactive membership revocation, User deactivation, and administrative revocation with canonical reasons and no token material, and add audit assertions per FR-028 / security-controls §7 / T051 (missing)
- [X] T079 Complete OpenAPI metadata for all auth/account endpoints: serialize the Bearer security scheme and apply security requirements to protected operations only, document response DTO schemas and stable error codes, and add an OpenAPI metadata test per Constitution IX.7 / T069 (partial)
- [X] T080 Normalize protected-route path matching in `TenantContextMiddleware` (including trailing-slash variants) so unauthenticated protected requests consistently return `401 AUTHENTICATION_REQUIRED` instead of falling through to `403 TENANT_ACCESS_DENIED`, and add integration coverage per FR-016 / auth-api error contract / T044 (contradicts)
- [X] T081 Remove the unrequested nullable `membership.joinedAtUtc` field from the login response so login matches the auth-api §2 membership schema while session continues returning `joinedAtUtc` per auth-api §6 (unrequested)

## Phase 11: Convergence

- [X] T082 Remove the unrequested `tenant.defaultLateGraceMinutes` field from the login response so login matches the auth-api §2 tenant schema (`{id, name, accessState, timeZoneId}`) while register (§1) and session (§6) continue returning it, and assert the login tenant shape in tests per auth-api §2 / T081 precedent (unrequested)

**Status**: Complete (2026-12-28). Login tenant shape verified by integration tests on a fresh real-PostgreSQL database (part of the 66 integration tests).

## Phase 12: Convergence

- [X] T083 Remove the unrequested `membership.status` field from the session response so `GET /api/v1/auth/session` matches the auth-api §6 membership schema (`{id, membershipType, joinedAtUtc}`) while register (§1) continues returning `status`, and assert the session membership shape in tests per auth-api §6 / T081-T082 precedent (unrequested)

**Status**: Complete (2026-12-28). Session membership shape verified by integration tests on a fresh real-PostgreSQL database (part of the 66 integration tests).

