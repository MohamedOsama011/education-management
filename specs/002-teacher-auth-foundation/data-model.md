# Phase 1 Data Model — Sprint 2 Teacher Authentication and Account Foundation

**Feature**: `specs/002-teacher-auth-foundation/spec.md` | **Date**: 2026-12-25

**Design status**: Planned logical mapping only. **No entity code, EF configuration, table, migration, seed, or schema is created by this plan.** The approved ERD (`docs/product/ERD.md`) and `docs/architecture/MODULE-OWNERSHIP-MAP.md` remain authoritative.

## 1. Scope and governing rules

This slice uses only these approved ERD tables:

| Table | Owning module (binding) | Role in this slice |
| :--- | :--- | :--- |
| `users` | Identity & Access | Authentication identity, credentials, identifier fields, active flag, last login. |
| `refresh_tokens` | Identity & Access | Hashed rotating refresh credentials, families, revocation. |
| `tenant_memberships` | Identity & Access | Active membership granting a User access to one Tenant. |
| `tenants` | Tenant Workspace | Teacher workspace identity/boundary, owner, access state, time zone/grace defaults. |
| `plans` | Platform Operations | Single approved Release 1 plan referenced by subscriptions. |
| `tenant_subscriptions` | Platform Operations | Tenant's single subscription; signup writes 14-day `Trial`. |
| `audit_logs` | Platform Operations | Append-only security audit events. |

Rules preserved from the baseline:

1. Every table has exactly one owning module; one DbContext per module. No module reads/writes another module's tables through its own DbContext.
2. No `AspNet*` tables, no enabling Identity optional stores for absent tables, and no renaming approved tables (FR-029). Identity maps through custom stores to approved tables.
3. Role/permission tables (`roles`, `permissions`, `role_permissions`, `membership_roles`, `membership_permissions`) and assistant/platform-admin tables are **not** created in this slice (out of scope). A future RBAC slice must map any Identity role store through custom stores to approved `roles`/related tables.
4. PostgreSQL types/conventions follow ERD/Constitution V: `uuid` PKs with `gen_random_uuid()`, `timestamptz` with `_utc` suffix, `text`+named `CHECK` for enum-like values, explicit named constraints/indexes, partial unique indexes, `xmin` concurrency where specified, `RESTRICT` deletes unless owned child, no SQL Server types.
5. **Approved migration runner (`DEF-15` / `DEF-T13`)**: no migration folder/file, schema, seed, `EnsureCreated`, or `Database.Migrate` is generated or applied by this planning step. Under the approved design, a dedicated deployment-time migration runner keeps per-module migration histories in the shared `public` schema and applies them in the binding order: Identity & Access (`users`, `refresh_tokens`) → Tenant Workspace (`tenants`) → Identity & Access (`tenant_memberships`) → Platform Operations (`plans`, `tenant_subscriptions`, `audit_logs`). A shared PostgreSQL advisory lock serializes concurrent deployments. Migrations do not run on API startup and runtime DDL is prohibited. The `tenants.owner_user_id ↔ users.id` and `tenant_memberships.tenant_id → tenants.id` FK pair is resolved by staged migration order, never by a code cycle.

## 2. Entity definitions and mappings

### 2.1 `users` (Identity & Access)

Planned entity: `User` backed by `IdentityAccessDbContext`.

| Column | Type | Null | Default | Slice usage / invariant |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK; subject of access token; actor reference. |
| `email` | `varchar(320)` | Yes | — | Login/contact identifier when supplied; trimmed, syntax/length validated. |
| `normalized_email` | `varchar(320)` | Yes | — | Paired uppercase/trimmed lookup value (approved `DEF-07` / `DEF-T05`). |
| `phone` | `varchar(32)` | Yes | — | Login/contact identifier when supplied; accepts common Egyptian mobile formats and is validation-checked. |
| `normalized_phone` | `varchar(32)` | Yes | — | Paired digits-only international canonical value with country code `20` and no `+` (e.g. `201012345678`) (approved `DEF-07` / `DEF-T05`). |
| `password_hash` | `text` | No | — | ASP.NET Core Identity hash; never plaintext, never returned/logged/audited. |
| `is_active` | `boolean` | No | `true` | Inactive User is denied login, refresh, and protected access; revocation of associated refresh tokens. |
| `two_factor_enabled` | `boolean` | No | `false` | Present per ERD; MFA/Platform Admin flows are out of scope and no 2FA setup is implemented. |
| `last_login_at_utc` | `timestamptz` | Yes | — | Set on successful login only; not set on failed attempt. |
| `created_at_utc` | `timestamptz` | No | `now()` | Account/trial creation reference instant. |
| `updated_at_utc` | `timestamptz` | No | `now()` | Updated on account mutations. |

Constraints preserved:
- `ck_users_contact`: `email IS NOT NULL OR phone IS NOT NULL`.
- `ck_users_email_pair`: `(email IS NULL) = (normalized_email IS NULL)`.
- `ck_users_phone_pair`: `(phone IS NULL) = (normalized_phone IS NULL)`.
- `uq_users_normalized_email`: partial unique `normalized_email` where not null.
- `uq_users_normalized_phone`: partial unique `normalized_phone` where not null.
- Concurrency: `xmin` mapped by EF Core.
- Approved identifier policy (`DEF-07` / `DEF-T05`): both `email` and `phone` may be supplied, but at least one is required. Trim and uppercase-normalize email; validate Egyptian mobile numbers and length and normalize common Egyptian formats (leading `0`, `+20`, `0020`, spaces, hyphens) to digits-only international form with country code `20` and no `+` in `normalized_phone`. Login input containing `@` is classified as email, otherwise normalized as phone. Duplicate/conflict handling uses the approved partial unique indexes above and returns a stable, non-enumerating `409 IDENTIFIER_CONFLICT` that does not reveal whether email or phone matched. Contact changes require current-password confirmation and add no new refresh-token revocation reason.

Identity mapping notes: custom user store uses only approved columns; no security-stamp/lockout/2FA/claims/login/token store tables or columns are added. Password verification uses Identity `PasswordHasher` against `password_hash`. User deactivation is not exposed by this slice's endpoints (no admin flow); the eligibility checks and revocation hook remain ready for the module operation that sets `is_active = false`.

### 2.2 `refresh_tokens` (Identity & Access)

Planned entity: `RefreshToken` backed by `IdentityAccessDbContext`.

| Column | Type | Null | Default | Slice usage / invariant |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK; referenced by `replaced_by_token_id`. |
| `user_id` | `uuid` | No | — | FK `users.id`; owner of the token. |
| `token_hash` | `text` | No | — | Unique non-reversible hash (SHA-256) of the raw 256-bit refresh token; raw value never stored. |
| `family_id` | `uuid` | No | — | Groups all rotations descending from one login; new UUID on each login. |
| `issued_at_utc` | `timestamptz` | No | `now()` | Issue instant. |
| `expires_at_utc` | `timestamptz` | No | — | Must satisfy `expires_at_utc > issued_at_utc`; plan default 7 days from issue. |
| `revoked_at_utc` | `timestamptz` | Yes | — | Set when token/revoked family member is invalidated. |
| `replaced_by_token_id` | `uuid` | Yes | — | Self-FK to the successor token on rotation. |
| `revoked_reason` | `text` | Yes | — | Only `Logout`, `PasswordChanged`, `ReuseDetected`, `MembershipRevoked`, `AdminRevoked`. |
| `created_by_ip` | `inet` | Yes | — | Optional; privacy-reviewed and redacted in logs. |
| `user_agent` | `text` | Yes | — | Optional; redacted in logs. |

Constraints preserved:
- `uq_refresh_tokens_hash`: `UNIQUE (token_hash)`.
- `ck_refresh_tokens_expiry`: `expires_at_utc > issued_at_utc`.
- `ck_refresh_tokens_revoked`: `revoked_at_utc IS NULL OR revoked_reason IS NOT NULL`.
- Index `ix_refresh_tokens_user_family` on `(user_id, family_id)`.
- Index `ix_refresh_tokens_expiry` on `(expires_at_utc)`.

Slice behavior:
- Login inserts one token row in a new family.
- Refresh locks the presented token row, validates hash/expiry/revocation, inserts a new row in the same family, sets old `replaced_by_token_id`, and sets old token unusable (revoked/replaced semantics constrained by `ck_refresh_tokens_revoked`; exact representation of replacement vs revocation uses approved columns only and must satisfy the check).
- Reuse detection: presenting a token that is already replaced/revoked revokes every active token in the family with `ReuseDetected` and audits.
- Logout revokes presented family with `Logout`.
- Password change revokes all active tokens for the User with `PasswordChanged`.
- Membership revocation marks affected tokens with `MembershipRevoked`; administrative User deactivation/platform revocation uses `AdminRevoked`. No new reason value.
- Expired/malformed/unknown/revoked tokens are rejected with no new tokens.

### 2.3 `tenant_memberships` (Identity & Access)

Planned entity: `TenantMembership` backed by `IdentityAccessDbContext`.

| Column | Type | Null | Default | Slice usage / invariant |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK; membership context/audit actor. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`; cross-module FK (approved map §4). |
| `user_id` | `uuid` | No | — | FK `users.id`. |
| `membership_type` | `text` | No | — | `Owner`, `Assistant`; signup creates `Owner`. |
| `status` | `text` | No | `Active` | `Active`, `Revoked`; signup creates `Active`. |
| `joined_at_utc` | `timestamptz` | No | `now()` | Set at signup. |
| `revoked_at_utc` | `timestamptz` | Yes | — | Required when `Revoked`; null when `Active`. |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints preserved:
- `uq_tenant_memberships_tenant_user`: `UNIQUE (tenant_id, user_id)`.
- `uq_tenant_memberships_active_user`: partial unique `UNIQUE (user_id) WHERE status = 'Active'` — one active membership per User.
- `uq_tenant_memberships_active_owner`: partial unique `UNIQUE (tenant_id) WHERE membership_type = 'Owner' AND status = 'Active'` — one active owner per Tenant.
- `uq_tenant_memberships_tenant_id`: `UNIQUE (tenant_id, id)` for composite FKs.
- `ck_tenant_memberships_revoked`: `(status = 'Active' AND revoked_at_utc IS NULL) OR (status = 'Revoked' AND revoked_at_utc IS NOT NULL)`.
- Indexes `ix_tenant_memberships_tenant_status` `(tenant_id, status)` and `ix_tenant_memberships_user_status` `(user_id, status)`.
- Enum-like `membership_type`/`status` must also be constrained in model/DDL per ERD/Glossary (`Owner`/`Assistant`, `Active`/`Revoked`).
- Concurrency: `xmin`.

Invariant: active `Owner` membership must agree with `tenants.owner_user_id`; enforced by the signup coordinator transaction and verified by an integration test (ERD note), alongside the unique constraints.

### 2.4 `tenants` (Tenant Workspace)

Planned entity: `Tenant` backed by `TenantWorkspaceDbContext`.

| Column | Type | Null | Default | Slice usage / invariant |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK; Tenant boundary. |
| `owner_user_id` | `uuid` | No | — | FK `users.id`; unique; signup sets to new User. |
| `name` | `text` | No | — | Required workspace name supplied at signup. |
| `time_zone_id` | `text` | No | `Africa/Cairo` | Signup uses default; IANA zone. |
| `default_late_grace_minutes` | `integer` | No | `0` | Signup uses default 0. |
| `access_state` | `text` | No | `Full` | `Full`, `ReadOnly`, `Suspended`; signup creates `Full`; `Suspended` denies login/access. |
| `access_state_changed_at_utc` | `timestamptz` | No | `now()` | Updated when access state changes (future admin flows; not exposed here). |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints preserved:
- `uq_tenants_owner`: `UNIQUE (owner_user_id)` — one Tenant per owner.
- `ck_tenants_grace`: `default_late_grace_minutes >= 0`.
- `ck_tenants_access_state`: `access_state IN ('Full','ReadOnly','Suspended')`.
- Index `ix_tenants_access_state` on `(access_state)`.
- Concurrency: `xmin`.

### 2.5 `plans` (Platform Operations)

Planned entity: `Plan` backed by `PlatformOperationsDbContext` (reference data read by signup; no plan management endpoint in this slice).

| Column | Type | Null | Default | Slice usage |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK referenced by `tenant_subscriptions.plan_id`. |
| `code` | `varchar(50)` | No | — | Unique; single approved plan row (exact code/name from approved provisioning, not invented here). |
| `name` | `text` | No | — | Single approved plan name. |
| `monthly_price` | `numeric(12,2)` | No | — | `>= 0`; approved plan 99.00 EGP. |
| `currency` | `char(3)` | No | `EGP` | `EGP`. |
| `trial_days` | `integer` | No | `14` | `>= 0`; approved 14. |
| `grace_days` | `integer` | No | `7` | `>= 0`; approved 7. |
| `is_active` | `boolean` | No | `true` | Signup requires active plan; missing/inactive fails safely. |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints preserved: `uq_plans_code`, `ck_plans_price`, `ck_plans_trial`, `ck_plans_grace`.

Provisioning note: the single approved Release 1 plan row is a prerequisite provisioned through the approved migration/seed step once defined (approved `DEF-15` / `DEF-T13`; no seed generated here). No plan selection/tier is introduced.

### 2.6 `tenant_subscriptions` (Platform Operations)

Planned entity: `TenantSubscription` backed by `PlatformOperationsDbContext`.

| Column | Type | Null | Default | Slice usage / invariant |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`; unique — one subscription per Tenant. |
| `plan_id` | `uuid` | No | — | FK `plans.id`; single approved plan. |
| `status` | `text` | No | `Trial` | `Trial`, `Active`, `GracePeriod`, `ReadOnly`; no `Cancelled`. Signup creates `Trial`. |
| `trial_starts_at_utc` | `timestamptz` | No | — | Signup sets equal to account/signup creation instant. |
| `trial_ends_at_utc` | `timestamptz` | No | — | Must be exactly 14 days after trial start (application/coordinator ensures exact duration; DB check ensures order). |
| `current_period_starts_at_utc` | `timestamptz` | Yes | — | Null at signup (Trial has no paid period). |
| `current_period_ends_at_utc` | `timestamptz` | Yes | — | Null at signup. |
| `grace_ends_at_utc` | `timestamptz` | Yes | — | Null at signup. |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints preserved:
- `uq_tenant_subscriptions_tenant`: `UNIQUE (tenant_id)`.
- `uq_tenant_subscriptions_tenant_id`: `UNIQUE (tenant_id, id)` for composite FKs.
- `ck_tenant_subscriptions_status`: `status IN ('Trial','Active','GracePeriod','ReadOnly')`.
- `ck_tenant_subscriptions_trial`: `trial_ends_at_utc > trial_starts_at_utc`.
- `ck_tenant_subscriptions_period`: `(current_period_starts_at_utc IS NULL) = (current_period_ends_at_utc IS NULL)`.
- `ck_tenant_subscriptions_period_order`: `current_period_starts_at_utc IS NULL OR current_period_ends_at_utc > current_period_starts_at_utc`.
- `ck_tenant_subscriptions_grace`: `grace_ends_at_utc IS NULL OR current_period_ends_at_utc IS NULL OR grace_ends_at_utc > current_period_ends_at_utc`.
- Concurrency: `xmin`.

Out of scope: lifecycle transitions, automatic Trial/Grace/ReadOnly processing, renewal, payment records, and admin extensions. Login eligibility allows all four statuses when Tenant access is not `Suspended`.

### 2.7 `audit_logs` (Platform Operations)

Planned entity: `AuditLog` appended through `IAuditWriter`; owned by `PlatformOperationsDbContext`.

| Column | Type | Null | Default | Slice usage / invariant |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | Yes | — | FK `tenants.id`; set for Tenant-scoped events such as signup/login/logout/password/contact. |
| `actor_user_id` | `uuid` | Yes | — | FK `users.id`; actor attribution when identifiable. |
| `actor_membership_id` | `uuid` | Yes | — | FK `tenant_memberships.id`. |
| `platform_admin_user_id` | `uuid` | Yes | — | FK `platform_admins.user_id`; Platform Admin/MFA/tooling is not implemented in this slice, but any manual-recovery password reset performed under the approved support SOP (`DEF-08` / `DEF-T06`) must record an individually attributable operator here; no anonymous/shared actor. |
| `action` | `text` | No | — | Stable action name, e.g. `AuthAccountCreated`, `AuthLoginSucceeded`, `AuthLogout`, `AuthRefreshTokenReuseDetected`, `AuthPasswordChanged`, `AuthContactChanged`, `AuthRefreshTokenRevoked`. |
| `entity_type` | `text` | No | — | e.g. `User`, `Tenant`, `TenantMembership`, `TenantSubscription`, `RefreshToken`. |
| `entity_id` | `uuid` | Yes | — | By value, not a FK. |
| `before_json` | `jsonb` | Yes | — | Redacted; no secrets/PII beyond needed audit. |
| `after_json` | `jsonb` | Yes | — | Redacted; no passwords/hashes/tokens/cookies/CSRF. |
| `reason` | `text` | Yes | — | Required for sensitive actions where applicable (e.g. revocation reason/change reason). |
| `occurred_at_utc` | `timestamptz` | No | `now()` | Event instant. |
| `correlation_id` | `uuid` | Yes | — | Request/operation trace UUID (bridge from Sprint 1 string header documented in research R9). |
| `client_ip` | `inet` | Yes | — | Optional/privacy-reviewed. |

Constraints preserved:
- `ck_audit_logs_actor`: at least one of `actor_user_id`, `actor_membership_id`, `platform_admin_user_id` is not null. Events without an identifiable actor (e.g. unknown-identifier login failure) are logged as structured security logs without PII, not inserted with null actor; reuse detection of a known token has a user actor.
- Indexes `ix_audit_logs_tenant_occurred`, `ix_audit_logs_entity`, `ix_audit_logs_correlation`.
- Append-only: `trg_audit_logs_no_update` BEFORE UPDATE OR DELETE calls `prevent_audit_log_mutation()` raising an exception; application DB role has insert/select only.

## 3. Relationships and cross-module foreign keys

Only ownership-map §4 FKs for these tables are allowed:

| Foreign key | From → To | Module pair | Purpose |
| :--- | :--- | :--- | :--- |
| `tenants.owner_user_id` → `users.id` | Tenant Workspace → Identity & Access | Cross-module | One owner per Tenant. |
| `tenant_memberships.tenant_id` → `tenants.id` | Identity & Access → Tenant Workspace | Cross-module | Membership belongs to Tenant. |
| `tenant_memberships.user_id` → `users.id` | Identity & Access → Identity & Access | Same-module | Membership belongs to User. |
| `refresh_tokens.user_id` → `users.id` | Identity & Access → Identity & Access | Same-module | Token belongs to User. |
| `refresh_tokens.replaced_by_token_id` → `refresh_tokens.id` | Identity & Access → Identity & Access | Same-module (self) | Rotation chain. |
| `tenant_subscriptions.tenant_id` → `tenants.id` | Platform Operations → Tenant Workspace | Cross-module | Subscription belongs to Tenant. |
| `tenant_subscriptions.plan_id` → `plans.id` | Platform Operations → Platform Operations | Same-module | Plan reference. |
| `audit_logs.tenant_id` → `tenants.id` | Platform Operations → Tenant Workspace | Cross-module | Tenant attribution. |
| `audit_logs.actor_user_id` → `users.id` | Platform Operations → Identity & Access | Cross-module | Actor attribution. |
| `audit_logs.actor_membership_id` → `tenant_memberships.id` | Platform Operations → Identity & Access | Cross-module | Membership attribution. |
| `audit_logs.platform_admin_user_id` → `platform_admins.user_id` | Platform Operations → Identity & Access | Cross-module (not used in slice) | Platform actor. |

Delete behavior is `RESTRICT` by default; no cascade across module boundaries. Cross-module FKs do not create module project references or navigation properties across modules; all cross-module reads/writes use public contracts and the coordinator where immediate consistency is needed.

## 4. Workflow and state rules

### 4.1 Atomic Teacher signup
One immediate-consistency transaction via the approved coordinator creates:

1. `users`: active User with supplied identifier(s) meeting at least-one-required, canonicalized per approved `DEF-07` / `DEF-T05`, `password_hash` from Identity, `is_active = true`, `two_factor_enabled = false`, `last_login_at_utc = null`, creation timestamps. Duplicate matching normalized identifiers fail with stable non-enumerating `409 IDENTIFIER_CONFLICT` and roll back every write.
2. `tenants`: `owner_user_id` = new User id, required name from signup, `time_zone_id = 'Africa/Cairo'`, `default_late_grace_minutes = 0`, `access_state = 'Full'`, `access_state_changed_at_utc` = creation instant.
3. `tenant_memberships`: `tenant_id`, `user_id`, `membership_type = 'Owner'`, `status = 'Active'`, `joined_at_utc` = creation instant, `revoked_at_utc = null`.
4. `tenant_subscriptions`: `tenant_id`, `plan_id` = single active approved plan, `status = 'Trial'`, `trial_starts_at_utc` = creation instant, `trial_ends_at_utc` = creation instant + 14 days, `current_period_starts_at_utc`/`current_period_ends_at_utc`/`grace_ends_at_utc` null.
5. `audit_logs`: `AuthAccountCreated` with actor User, membership/tenant references, redacted data.

Failure in any participant rolls back all writes (including audit), with no partial User/Tenant/membership/subscription. Missing/inactive plan fails safely; no plan is invented. Public registration exposure/launch remains gated until the approved manual-recovery SOP and required individually attributable Platform Admin/support operator identity are available.

### 4.2 Login
- Accepts a single `identifier` (email address or mobile number) plus password. Classification follows approved `DEF-07` / `DEF-T05`: input containing `@` is trimmed/uppercase-normalized as email; otherwise it is normalized as an Egyptian mobile number to digits-only international form with country code `20` and no `+`. Lookup uses `normalized_email`/`normalized_phone` and their approved partial unique indexes; malformed/unknown input returns the uniform non-enumerating credential failure.
- Eligible only if User `is_active = true`, active `TenantMembership` exists, and Tenant `access_state <> 'Suspended'`. Subscription statuses `Trial`, `Active`, `GracePeriod`, `ReadOnly` are all allowed unless Tenant is suspended.
- On success: update `last_login_at_utc`, issue access token + new refresh token/family and cookie, append `AuthLoginSucceeded` audit (in shared transaction/coordinator).
- Failure: uniform `401 INVALID_CREDENTIALS`; no tokens, no enumeration; failed login not inserted into `audit_logs` (no actor), may be structured-logged without identifier/PII; rate-limited.

### 4.3 Refresh and revocation states
- Refresh token state transitions: issued → active (usable) → replaced by successor (no longer usable) → family revocation/expiry.
- Reuse of replaced/revoked token → family revocation with `ReuseDetected`.
- Logout → presented family revoked with `Logout`.
- Password change → all active User tokens revoked with `PasswordChanged`.
- Membership revocation → affected tokens revoked with `MembershipRevoked`; administrative User deactivation/platform revocation → `AdminRevoked`.
- Refresh rejects if User inactive, membership missing/inactive, or Tenant `Suspended`; checks are server-side against authoritative state, immediate, cache-free in this slice.

### 4.4 Password and contact details
- Password change requires authenticated active Tenant context and correct `currentPassword`; verifies via Identity; new password must satisfy policy and differ as required by Identity policy; updates `password_hash`, revokes all User tokens `PasswordChanged`, clears refresh cookie, audits; failed attempt changes nothing/revokes nothing.
- Contact-detail change requires authenticated active Tenant context and correct `currentPassword`; no OTP/verification is sent and no verified flag exists. It applies the approved `DEF-07` / `DEF-T05` canonicalization/validation/uniqueness rules with at least one identifier remaining required, returns stable non-enumerating `409 IDENTIFIER_CONFLICT` on conflict without modifying the account, and adds no new refresh-token revocation reason. Manual account recovery is not a workflow endpoint in this slice; the approved `DEF-08` / `DEF-T06` SOP requires ownership verification, password reset only, revocation of all active refresh tokens after reset, and individual attribution via `audit_logs.platform_admin_user_id` (no anonymous/shared actor); no contact restoration, OTP, automated reset, messaging automation, or new internal tooling.

## 5. Validation invariants summary

| Invariant | Enforcement | Test expectation |
| :--- | :--- | :--- |
| At least one contact identifier; paired normalized columns | DB `ck_users_contact`, `ck_users_email_pair`, `ck_users_phone_pair`; application validation/canonicalization per approved `DEF-07` / `DEF-T05` | Constraint failure tests; missing/empty/malformed identifier rejected; no partial signup |
| Unique normalized email/phone per User | Partial unique indexes `uq_users_normalized_email`/`uq_users_normalized_phone` | Duplicate attempts returning stable non-enumerating `409 IDENTIFIER_CONFLICT`; canonicalization-equivalent inputs collide; no partial/mutated records |
| One active membership per User | Partial unique `uq_tenant_memberships_active_user` | Concurrent signup/second active membership rejected |
| One active owner per Tenant | Partial unique `uq_tenant_memberships_active_owner` | Second owner row rejected |
| One Tenant per owner | Unique `uq_tenants_owner` | Second Tenant for same owner rejected |
| Tenant owner agrees with active Owner membership | Signup transaction + integration test | Both rows agree; rollback leaves neither |
| One subscription per Tenant; 14-day trial | Unique `uq_tenant_subscriptions_tenant`; check expiry/order; application sets exactly +14 days; no `Cancelled` | Trial row correct; duplicate subscription rejected; status check rejects invalid |
| Refresh token hash unique/non-reversible; expiry after issue; revoked reason requires revoked timestamp | `uq_refresh_tokens_hash`, `ck_refresh_tokens_expiry`, `ck_refresh_tokens_revoked` | Raw token absent from DB/logs; rotation/reuse/expiry tests |
| Audit actor required; append-only | `ck_audit_logs_actor`; trigger blocks update/delete; role grants | Insert succeeds for attributable events; update/delete fail; no secrets |
| No cross-module table/dbcontext access; no `AspNet*`/renamed tables; no migrations/code/seed generated in planning | Architecture/source guards (including existing `NoMigrationsGuardTests`) + model ownership tests; approved runner governs later authorized migrations | Architecture tests fail on regression; implementation remains unauthorized |

## 6. Resolved rules, remaining gates, and explicit non-artifacts

**Resolved by `DEF-07` / `DEF-T05`**: email is trimmed/uppercase-normalized; Egyptian mobile numbers supplied in common formats are validated and normalized to digits-only international form with country code `20` and no `+` (e.g. `201012345678`); both identifiers may be supplied with at least one required; login containing `@` is email otherwise phone; conflicts use approved partial unique indexes with stable non-enumerating `409 IDENTIFIER_CONFLICT`; contact changes require the current password and add no new refresh-token revocation reason.

**Resolved policy with remaining launch gate — `DEF-08` / `DEF-T06`**: no automated recovery/forgot-password/reset/OTP/messaging endpoints or tables exist in this slice. Manual recovery is a support SOP only (ownership verification, password reset only, all active refresh tokens revoked after reset, individually attributable Platform Admin/support operator in `audit_logs.platform_admin_user_id`; no anonymous/shared actor, contact restoration, or new internal tooling). Public registration must not be exposed or launched until the approved SOP and required operator identity are available.

**Resolved design with remaining implementation hold — `DEF-15` / `DEF-T13`**: approved dedicated deployment-time migration runner with per-module histories in the shared `public` schema, ownership-map order, shared PostgreSQL advisory lock, no API-startup migrations, and no runtime DDL; the single approved `plans` row is provisioned via the approved migration/seed step once defined. No migration file/folder, model snapshot, seed script, schema-creation call, or schema-dependent integration test execution is created by this planning step; implementation requires explicit authorization.

**Explicit non-artifacts of this plan**: no C# entity/configuration/code, no SQL/migration, no seed rows, no database changes, no Angular files, no `AspNet*` or role/permission tables, and no unreviewed edits beyond the user-approved governance propagation of the three resolutions to the affected baseline documents.
