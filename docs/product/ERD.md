# Education Business Management SaaS

**Complete ERD v2.0 — PostgreSQL Logical Database Design**

*PostgreSQL 16+ / EF Core / Npgsql | Release 1 Core MVP | 14 December 2026*

**Status:** Approved — Release 1 baseline  
**Supersedes:** ERD v1.0 (SQL Server, 13 December 2026)  
**Companions:** `docs/governance/DECISION-REGISTER.md`, `docs/governance/GLOSSARY.md`, `docs/architecture/MODULE-OWNERSHIP-MAP.md`

---

## 1. Design principles

1. **Tenant isolation is a database and application invariant.** Tenant-owned records carry `tenant_id`; composite tenant-aware foreign keys prevent cross-Tenant links.
2. **Identity is separate from membership.** A `User` authenticates; a `TenantMembership` grants access to one Tenant. A User has at most one active membership and owns at most one Tenant.
3. **History is preserved.** Enrollments, Sessions, Attendance, payment statuses, subscription events, and audit records are not casually deleted or overwritten.
4. **Recurring intent is separate from an occurrence.** `GroupSchedule` describes the plan; `Session` is one dated lesson.
5. **Attendance is unique per Student per Session.** A database unique constraint protects concurrent devices.
6. **Makeup attendance is bounded.** It requires the same Tenant and same Subject; it references the original Enrollment and the host Session.
7. **Student payment tracking is status-only.** `Paid`/`Unpaid` only; no amounts, balances, installments, receipts, or accounting.
8. **Billing, access, and suspension are separate.** Subscription status, Tenant access state, and suspension records are distinct.
9. **PostgreSQL is the database.** UUID keys, `timestamptz`, `date`, `time`, `text`, `numeric`, `jsonb`, and explicit constraints. No SQL Server types.
10. **Deletes are restricted by default.** `CASCADE` is used only for owned link/child tables where the domain explicitly allows parent deletion.

---

## 2. PostgreSQL conventions

### 2.1 Naming

- Tables: plural `snake_case`.
- Columns: singular `snake_case`.
- Primary key: `id uuid`.
- Foreign keys: `<referenced_entity>_id`.
- Instants: suffix `_at_utc`, type `timestamptz`.
- Date-only: `date`, names such as `start_date`, `period_start`.
- Local schedule time: `time` without time zone.
- Booleans: `is_`/`has_` prefix.
- Constraints: `pk_`, `fk_`, `uq_`, `ck_`, `ix_` prefixes.
- Enum-like values: `text` + named `CHECK` constraints using canonical PascalCase values.

### 2.2 Types

| Concern | Type | Notes |
| :--- | :--- | :--- |
| Keys | `uuid` | `DEFAULT gen_random_uuid()` (built-in on PostgreSQL 13+). |
| Instants | `timestamptz` | Store UTC; display in `Africa/Cairo`. |
| Date-only | `date` | Enrollments, periods, effective dates. |
| Local time | `time` | `group_schedules.local_start_time`. |
| Durations | `integer` | Minutes. |
| Money (platform only) | `numeric(12,2)` | EGP; never used for student payment amounts. |
| Strings | `text` or bounded `varchar(n)` | Use `text` unless a bound is meaningful. |
| Booleans | `boolean` | No `bit`. |
| JSON | `jsonb` | Audit before/after; redacted. |
| Token hashes | `text` | Never plaintext. |
| Optional encrypted token | `bytea` | Only if encrypted reprint is approved. |
| Network address | `inet` | Optional audit/client address. |
| Concurrency | `xmin` system column | EF Core `UseXminAsConcurrencyToken()` on concurrency-sensitive aggregates. |

### 2.3 Required PostgreSQL extensions

```sql
CREATE EXTENSION IF NOT EXISTS btree_gist;
```

`btree_gist` supports exclusion constraints for date-range overlap. No other extension is required for the logical model. `pg_trgm` is optional and deferred.

### 2.4 Tenant-aware composite keys

Every tenant-owned table that is the target of a composite tenant-aware foreign key exposes:

```sql
UNIQUE (tenant_id, id)
```

This is redundant with the `id` primary key but is required for composite foreign keys such as `(tenant_id, student_id) -> students(tenant_id, id)`.

### 2.5 Composite tenant-aware foreign keys

A tenant-owned reference to another tenant-owned row MUST use a composite foreign key so the database cannot link rows from different Tenants. The principal composite foreign keys are:

| Child table | Foreign key | Parent |
| :--- | :--- | :--- |
| `assistant_invitations` | `(tenant_id, created_by_membership_id)` | `tenant_memberships(tenant_id, id)` |
| `assistant_group_assignments` | `(tenant_id, tenant_membership_id)` | `tenant_memberships(tenant_id, id)` |
| `assistant_group_assignments` | `(tenant_id, group_id)` | `groups(tenant_id, id)` |
| `assistant_group_assignments` | `(tenant_id, assigned_by_membership_id)` | `tenant_memberships(tenant_id, id)` |
| `student_guardians` | `(tenant_id, student_id)` | `students(tenant_id, id)` |
| `groups` | `(tenant_id, academic_year_id)` | `academic_years(tenant_id, id)` |
| `groups` | `(tenant_id, tenant_subject_id)` | `tenant_subjects(tenant_id, id)` |
| `enrollments` | `(tenant_id, student_id)` | `students(tenant_id, id)` |
| `enrollments` | `(tenant_id, group_id)` | `groups(tenant_id, id)` |
| `group_schedules` | `(tenant_id, group_id)` | `groups(tenant_id, id)` |
| `sessions` | `(tenant_id, group_id)` | `groups(tenant_id, id)` |
| `sessions` | `(tenant_id, group_schedule_id)` | `group_schedules(tenant_id, id)` |
| `session_time_changes` | `(tenant_id, session_id)` | `sessions(tenant_id, id)` |
| `student_qr_tokens` | `(tenant_id, student_id)` | `students(tenant_id, id)` |
| `attendances` | `(tenant_id, session_id)` | `sessions(tenant_id, id)` |
| `attendances` | `(tenant_id, student_id)` | `students(tenant_id, id)` |
| `attendances` | `(tenant_id, enrollment_id)` | `enrollments(tenant_id, id)` |
| `attendances` | `(tenant_id, original_session_id)` | `sessions(tenant_id, id)` |
| `attendance_audit_logs` | `(tenant_id, attendance_id)` | `attendances(tenant_id, id)` |
| `student_payment_statuses` | `(tenant_id, student_id)` | `students(tenant_id, id)` |
| `student_payment_statuses` | `(tenant_id, group_id)` | `groups(tenant_id, id)` |
| `student_payment_statuses` | `(tenant_id, session_id)` | `sessions(tenant_id, id)` |
| `student_payment_status_history` | `(tenant_id, student_payment_status_id)` | `student_payment_statuses(tenant_id, id)` |
| `platform_payment_records` | `(tenant_id, tenant_subscription_id)` | `tenant_subscriptions(tenant_id, id)` |

Actor references to `tenant_memberships` use `(tenant_id, <actor>_membership_id)` in the same way where the row is Tenant-scoped: `students.deactivated_by_membership_id`, `enrollments.created_by_membership_id`, `enrollments.ended_by_membership_id`, `sessions.created_by_membership_id`, `sessions.updated_by_membership_id`, `session_time_changes.changed_by_membership_id`, `student_qr_tokens.created_by_membership_id`, `attendances.recorded_by_membership_id`, `attendances.updated_by_membership_id`, `attendance_audit_logs.actor_membership_id`, `student_payment_statuses.created_by_membership_id`, `student_payment_statuses.updated_by_membership_id`, and `student_payment_status_history.actor_membership_id`. `assistant_invitations.created_by_membership_id` and the `assistant_group_assignments` actor columns are listed in the table above. `audit_logs.tenant_id` and `audit_logs.actor_membership_id` are both nullable because the same table also stores platform-level actions; its composite FK is enforced only when both values are present, so application code must keep the Tenant and membership aligned.

The list is a baseline, not an exemption: any new tenant-owned column that points to another tenant-owned row must follow the same composite-FK rule or be documented as an approved exception in `docs/architecture/MODULE-OWNERSHIP-MAP.md`.

---

## 3. Entity inventory and ownership

| Module | Tables |
| :--- | :--- |
| **Identity & Access** | `users`, `refresh_tokens`, `tenant_memberships`, `roles`, `permissions`, `role_permissions`, `membership_roles`, `membership_permissions`, `assistant_invitations`, `assistant_group_assignments`, `platform_admins` |
| **Tenant Workspace** | `tenants`, `tenant_sequences` |
| **Academic Management** | `subject_catalog`, `tenant_subjects`, `academic_years`, `students`, `student_guardians`, `groups`, `enrollments` |
| **Scheduling** | `group_schedules`, `sessions`, `session_time_changes` |
| **Attendance** | `student_qr_tokens`, `attendances`, `attendance_audit_logs` |
| **Student Payments** | `student_payment_statuses`, `student_payment_status_history` |
| **Platform Operations** | `plans`, `tenant_subscriptions`, `platform_payment_records`, `tenant_suspensions`, `support_access_grants`, `audit_logs`, `background_jobs`, `background_job_runs`, `idempotency_keys` |

`ConsentRecord` is **not** a Release 1 table. See section 11.

---

## 4. Entity definitions

### 4.1 Identity & Access

#### 4.1.1 `users`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `email` | `varchar(320)` | Yes | - | Login/contact identifier; trimmed; syntax and length validated. |
| `normalized_email` | `varchar(320)` | Yes | - | Trimmed, uppercase unique lookup value. |
| `phone` | `varchar(32)` | Yes | - | Login/contact identifier; accepts common Egyptian mobile formats. |
| `normalized_phone` | `varchar(32)` | Yes | - | Digits-only international canonical value with country code `20` and no `+` (e.g. `201012345678`); unique lookup value. |
| `password_hash` | `text` | No | — | ASP.NET Core Identity hash. Never plaintext. |
| `is_active` | `boolean` | No | `true` | Account enabled. |
| `two_factor_enabled` | `boolean` | No | `false` | Required for Platform Admin. |
| `last_login_at_utc` | `timestamptz` | Yes | — | Last successful login. |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `ck_users_contact`: `email IS NOT NULL OR phone IS NOT NULL`.
- `ck_users_email_pair`: `(email IS NULL) = (normalized_email IS NULL)`.
- `ck_users_phone_pair`: `(phone IS NULL) = (normalized_phone IS NULL)`.
- `uq_users_normalized_email`: `UNIQUE (normalized_email) WHERE normalized_email IS NOT NULL`.
- `uq_users_normalized_phone`: `UNIQUE (normalized_phone) WHERE normalized_phone IS NOT NULL`.
- Concurrency: `xmin`.
- Identifier policy (approved `DEF-07` / `DEF-T05`): both `email` and `phone` may be supplied, but at least one is required. Email is trimmed and uppercase-normalized; Egyptian mobile numbers supplied in common formats (leading `0`, `+20`, `0020`, spaces, hyphens) are validated for Egyptian mobile format and length and normalized to digits-only international form with country code `20` and no `+`. Login input containing `@` is classified as email; otherwise it is normalized as a phone number. Duplicate/conflict responses are stable and non-enumerating and must not reveal whether email or phone matched. Contact changes require current-password confirmation and do not add a new refresh-token revocation reason.

#### 4.1.2 `refresh_tokens`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `user_id` | `uuid` | No | — | FK `users.id`. |
| `token_hash` | `text` | No | — | Unique hash; never plaintext. |
| `family_id` | `uuid` | No | — | Rotation family. |
| `issued_at_utc` | `timestamptz` | No | `now()` | — |
| `expires_at_utc` | `timestamptz` | No | — | — |
| `revoked_at_utc` | `timestamptz` | Yes | — | — |
| `replaced_by_token_id` | `uuid` | Yes | — | Self-FK. |
| `revoked_reason` | `text` | Yes | — | `Logout`, `PasswordChanged`, `ReuseDetected`, `MembershipRevoked`, `AdminRevoked`. |
| `created_by_ip` | `inet` | Yes | — | Optional. |
| `user_agent` | `text` | Yes | — | Optional; redact in logs. |

Constraints:

- `uq_refresh_tokens_hash`: `UNIQUE (token_hash)`.
- `ck_refresh_tokens_expiry`: `expires_at_utc > issued_at_utc`.
- `ck_refresh_tokens_revoked`: `revoked_at_utc IS NULL OR revoked_reason IS NOT NULL`.
- Index `ix_refresh_tokens_user_family` on `(user_id, family_id)`.
- Index `ix_refresh_tokens_expiry` on `(expires_at_utc)`.

#### 4.1.3 `tenant_memberships`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `user_id` | `uuid` | No | — | FK `users.id`. |
| `membership_type` | `text` | No | — | `Owner`, `Assistant`. |
| `status` | `text` | No | `Active` | `Active`, `Revoked`. |
| `joined_at_utc` | `timestamptz` | No | `now()` | — |
| `revoked_at_utc` | `timestamptz` | Yes | — | — |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `uq_tenant_memberships_tenant_user`: `UNIQUE (tenant_id, user_id)`.
- `uq_tenant_memberships_active_user`: `UNIQUE (user_id) WHERE status = 'Active'` — one active membership per User.
- `uq_tenant_memberships_active_owner`: `UNIQUE (tenant_id) WHERE membership_type = 'Owner' AND status = 'Active'` — one owner per Tenant.
- `uq_tenant_memberships_tenant_id`: `UNIQUE (tenant_id, id)` for composite FKs.
- `ck_tenant_memberships_revoked`: `(status = 'Active' AND revoked_at_utc IS NULL) OR (status = 'Revoked' AND revoked_at_utc IS NOT NULL)`.
- Index `ix_tenant_memberships_tenant_status` on `(tenant_id, status)`.
- Index `ix_tenant_memberships_user_status` on `(user_id, status)`.
- Concurrency: `xmin`.

> Re-inviting a previously revoked Assistant reuses the membership row (reactivates it). Membership history is captured by `audit_logs`.

#### 4.1.4 `roles`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | Yes | — | `NULL` for system roles. |
| `code` | `varchar(100)` | No | — | Stable code. |
| `name` | `text` | No | — | Display name. |
| `is_system` | `boolean` | No | `false` | System roles are global. |
| `is_active` | `boolean` | No | `true` | — |
| `created_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `uq_roles_system_code`: `UNIQUE (code) WHERE tenant_id IS NULL`.
- `uq_roles_tenant_code`: `UNIQUE (tenant_id, code) WHERE tenant_id IS NOT NULL`.
- `ck_roles_system_tenant`: `(is_system AND tenant_id IS NULL) OR (NOT is_system AND tenant_id IS NOT NULL)`.

#### 4.1.5 `permissions`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `code` | `varchar(150)` | No | — | Stable permission code. |
| `description` | `text` | No | — | — |
| `created_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `uq_permissions_code`: `UNIQUE (code)`.

Minimum permission catalog for Release 1:

- `students.view`, `students.manage`
- `groups.view`, `groups.manage`
- `sessions.view`, `sessions.manage`
- `attendance.view`, `attendance.record`, `attendance.correct`
- `assistant_assignments.view`, `assistant_assignments.manage`
- `student_payments.view`, `student_payments.manage`
- `reports.view`, `exports.create`
- `assistants.manage`
- `settings.manage`

#### 4.1.6 `role_permissions`

| Column | Type | Null | Notes |
| :--- | :--- | :--- | :--- |
| `role_id` | `uuid` | No | FK `roles.id`. |
| `permission_id` | `uuid` | No | FK `permissions.id`. |

PK `(role_id, permission_id)`.

#### 4.1.7 `membership_roles`

| Column | Type | Null | Notes |
| :--- | :--- | :--- | :--- |
| `tenant_membership_id` | `uuid` | No | FK `tenant_memberships.id`. |
| `role_id` | `uuid` | No | FK `roles.id`. |

PK `(tenant_membership_id, role_id)`.

#### 4.1.8 `membership_permissions`

| Column | Type | Null | Notes |
| :--- | :--- | :--- | :--- |
| `tenant_membership_id` | `uuid` | No | FK `tenant_memberships.id`. |
| `permission_id` | `uuid` | No | FK `permissions.id`. |
| `is_granted` | `boolean` | No | `true` = explicit grant, `false` = explicit deny. |

PK `(tenant_membership_id, permission_id)`.

Effective permission rule: union of role permissions, then explicit grants, then explicit denies. **Explicit deny wins.**

#### 4.1.9 `assistant_invitations`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `phone_normalized` | `varchar(32)` | No | — | Invitee phone. |
| `invite_code_hash` | `text` | No | — | Hash only. |
| `expires_at_utc` | `timestamptz` | No | — | 24 hours. |
| `used_at_utc` | `timestamptz` | Yes | — | — |
| `revoked_at_utc` | `timestamptz` | Yes | — | — |
| `created_by_membership_id` | `uuid` | No | — | FK `tenant_memberships.id`. |
| `created_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `uq_assistant_invitations_code`: `UNIQUE (invite_code_hash)`.
- `uq_assistant_invitations_active`: `UNIQUE (tenant_id, phone_normalized) WHERE used_at_utc IS NULL AND revoked_at_utc IS NULL`.
- `ck_assistant_invitations_expiry`: `expires_at_utc > created_at_utc`.
- `ck_assistant_invitations_used`: `used_at_utc IS NULL OR used_at_utc >= created_at_utc`.
- `ck_assistant_invitations_revoked`: `revoked_at_utc IS NULL OR revoked_at_utc >= created_at_utc`.
- Index `ix_assistant_invitations_tenant_phone` on `(tenant_id, phone_normalized)`.

> Expired invitations must be marked revoked by cleanup before a new invitation is issued to the same phone. A Teacher account cannot redeem an invitation.

#### 4.1.10 `assistant_group_assignments`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `tenant_membership_id` | `uuid` | No | — | FK `tenant_memberships.id`. |
| `group_id` | `uuid` | No | — | FK `groups.id`. |
| `effective_from` | `date` | No | — | — |
| `effective_to` | `date` | Yes | — | `NULL` = open-ended. |
| `assigned_by_membership_id` | `uuid` | No | — | FK `tenant_memberships.id`; must be the owner. |
| `created_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `ck_assistant_group_assignments_dates`: `effective_to IS NULL OR effective_from <= effective_to`.
- `ex_assistant_group_assignments_no_overlap`: `EXCLUDE USING gist (tenant_membership_id WITH =, group_id WITH =, daterange(effective_from, effective_to, '[]') WITH &&)`.
- Index `ix_assistant_group_assignments_tenant_group` on `(tenant_id, group_id)`.
- Index `ix_assistant_group_assignments_membership` on `(tenant_membership_id)`.

> The assignment scopes access; it does not grant permissions by itself. General Assistants use explicit permissions and are not automatically scoped by this table.

#### 4.1.11 `platform_admins`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `user_id` | `uuid` | No | — | PK; FK `users.id`. |
| `is_active` | `boolean` | No | `true` | — |
| `mfa_required` | `boolean` | No | `true` | Must remain true in Release 1. |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `created_by_user_id` | `uuid` | Yes | — | FK `users.id`. |
| `revoked_at_utc` | `timestamptz` | Yes | — | — |
| `revoked_by_user_id` | `uuid` | Yes | — | FK `users.id`. |

Constraints:

- `ck_platform_admins_revoked`: `(is_active AND revoked_at_utc IS NULL) OR (NOT is_active AND revoked_at_utc IS NOT NULL)`.
- `ck_platform_admins_mfa`: `mfa_required = true`. MFA must remain required in Release 1.
- Index `ix_platform_admins_active` on `(is_active)`.

> Platform Admin is not a TenantMembership. It uses separate routes and policies.

### 4.2 Tenant Workspace

#### 4.2.1 `tenants`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `owner_user_id` | `uuid` | No | — | FK `users.id`; unique. |
| `name` | `text` | No | — | Teacher workspace name. |
| `time_zone_id` | `text` | No | `Africa/Cairo` | IANA time zone. |
| `default_late_grace_minutes` | `integer` | No | `0` | `>= 0`. |
| `access_state` | `text` | No | `Full` | `Full`, `ReadOnly`, `Suspended`. |
| `access_state_changed_at_utc` | `timestamptz` | No | `now()` | — |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `uq_tenants_owner`: `UNIQUE (owner_user_id)` — one Tenant per owner.
- `ck_tenants_grace`: `default_late_grace_minutes >= 0`.
- `ck_tenants_access_state`: `access_state IN ('Full','ReadOnly','Suspended')`.
- Index `ix_tenants_access_state` on `(access_state)`.
- Concurrency: `xmin`.

> `owner_user_id` and the owner `tenant_memberships` row must agree. The signup workflow creates both in one transaction; an integration test enforces the invariant.

#### 4.2.2 `tenant_sequences`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `sequence_name` | `varchar(50)` | No | — | For example `student_code`. |
| `next_value` | `bigint` | No | `1` | `> 0`. |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

PK `(tenant_id, sequence_name)`. Allocation uses `UPDATE ... RETURNING` inside a transaction.

### 4.3 Academic Management

#### 4.3.1 `subject_catalog`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `name` | `text` | No | — | — |
| `normalized_name` | `text` | No | — | Unique. |
| `is_active` | `boolean` | No | `true` | — |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `uq_subject_catalog_normalized_name`: `UNIQUE (normalized_name)`.

#### 4.3.2 `tenant_subjects`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `subject_catalog_id` | `uuid` | Yes | — | FK `subject_catalog.id`. |
| `custom_name` | `text` | Yes | — | Custom subject name. |
| `display_name` | `text` | No | — | Resolved display name. |
| `normalized_display_name` | `text` | No | — | Lookup/unique value. |
| `is_primary` | `boolean` | No | `false` | At most one per Tenant; Tenant setup creates one. |
| `is_archived` | `boolean` | No | `false` | — |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `ck_tenant_subjects_source`: `(subject_catalog_id IS NOT NULL AND custom_name IS NULL) OR (subject_catalog_id IS NULL AND custom_name IS NOT NULL)`.
- `uq_tenant_subjects_catalog`: `UNIQUE (tenant_id, subject_catalog_id) WHERE subject_catalog_id IS NOT NULL`.
- `uq_tenant_subjects_name`: `UNIQUE (tenant_id, normalized_display_name)`.
- `uq_tenant_subjects_primary`: `UNIQUE (tenant_id) WHERE is_primary` — at most one primary subject.
- `uq_tenant_subjects_tenant_id`: `UNIQUE (tenant_id, id)` for composite FKs.
- `ck_tenant_subjects_archived`: `NOT (is_archived AND is_primary)`.
- Index `ix_tenant_subjects_tenant_archived` on `(tenant_id, is_archived)`.

#### 4.3.3 `academic_years`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `name` | `text` | No | — | For example `2026/2027`. |
| `start_date` | `date` | No | — | — |
| `end_date` | `date` | No | — | — |
| `is_current` | `boolean` | No | `false` | At most one per Tenant. |
| `is_archived` | `boolean` | No | `false` | — |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `uq_academic_years_name`: `UNIQUE (tenant_id, name)`.
- `uq_academic_years_current`: `UNIQUE (tenant_id) WHERE is_current`.
- `uq_academic_years_tenant_id`: `UNIQUE (tenant_id, id)` for composite FKs.
- `ck_academic_years_dates`: `start_date <= end_date`.
- `ck_academic_years_archived`: `NOT (is_archived AND is_current)`.
- Index `ix_academic_years_tenant_dates` on `(tenant_id, start_date, end_date)`.

#### 4.3.4 `students`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `student_code` | `varchar(50)` | No | — | Tenant-unique, stable, never reused. |
| `full_name` | `text` | No | — | — |
| `normalized_full_name` | `text` | No | — | Arabic-normalized lookup. |
| `phone` | `varchar(32)` | Yes | — | Optional. |
| `normalized_phone` | `varchar(32)` | Yes | — | Optional. |
| `stage` | `text` | Yes | — | Optional. |
| `grade` | `text` | Yes | — | Optional. |
| `registration_date` | `date` | No | `current_date` | Product-optional; defaults to creation date. |
| `notes` | `text` | Yes | — | — |
| `status` | `text` | No | `Active` | `Active`, `Inactive`. |
| `deactivated_at_utc` | `timestamptz` | Yes | — | Required when `Inactive`. |
| `deactivation_reason` | `text` | Yes | — | Required when `Inactive`. |
| `deactivated_by_membership_id` | `uuid` | Yes | — | FK `tenant_memberships.id`; required when `Inactive`. |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `uq_students_code`: `UNIQUE (tenant_id, student_code)`.
- `uq_students_tenant_id`: `UNIQUE (tenant_id, id)` for composite FKs.
- `ck_students_status`: `(status = 'Active' AND deactivated_at_utc IS NULL AND deactivation_reason IS NULL AND deactivated_by_membership_id IS NULL) OR (status = 'Inactive' AND deactivated_at_utc IS NOT NULL AND deactivation_reason IS NOT NULL AND deactivated_by_membership_id IS NOT NULL)`.
- `ck_students_phone_pair`: `(phone IS NULL) = (normalized_phone IS NULL)`.
- Index `ix_students_tenant_name` on `(tenant_id, normalized_full_name)`.
- Index `ix_students_tenant_phone` on `(tenant_id, normalized_phone)`.
- Index `ix_students_tenant_status` on `(tenant_id, status)`.
- Concurrency: `xmin`.

> `StudentCode` allocation uses `tenant_sequences` in a transaction. The exact format is an implementation detail; it must be unique within the Tenant, stable, and never reused.

#### 4.3.5 `student_guardians`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `student_id` | `uuid` | No | — | FK `students.id`. |
| `full_name` | `text` | Yes | — | Optional. |
| `phone` | `varchar(32)` | Yes | — | Optional. |
| `relationship` | `text` | Yes | — | Optional. |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `uq_student_guardians_student`: `UNIQUE (tenant_id, student_id)` — one optional guardian per Student.
- Index `ix_student_guardians_tenant_phone` on `(tenant_id, phone)`.

#### 4.3.6 `groups`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `academic_year_id` | `uuid` | No | — | FK `academic_years.id`. |
| `tenant_subject_id` | `uuid` | No | — | FK `tenant_subjects.id`. |
| `name` | `text` | Yes | — | Optional. |
| `stage` | `text` | No | — | Required. |
| `grade` | `text` | No | — | Required. |
| `group_type` | `text` | No | `Main` | `Main`, `Review`, `Makeup`. |
| `payment_cycle` | `text` | No | — | `Monthly`, `PerSession`; required. |
| `location` | `text` | Yes | — | Optional. |
| `max_students` | `integer` | Yes | — | Advisory; `> 0`. |
| `late_grace_minutes_override` | `integer` | Yes | — | `>= 0`; overrides Tenant default. |
| `status` | `text` | No | `Draft` | `Draft`, `Active`, `Paused`, `Archived`. |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `uq_groups_tenant_id`: `UNIQUE (tenant_id, id)` for composite FKs.
- `ck_groups_type`: `group_type IN ('Main','Review','Makeup')`.
- `ck_groups_payment_cycle`: `payment_cycle IN ('Monthly','PerSession')`.
- `ck_groups_status`: `status IN ('Draft','Active','Paused','Archived')`.
- `ck_groups_max_students`: `max_students IS NULL OR max_students > 0`.
- `ck_groups_grace`: `late_grace_minutes_override IS NULL OR late_grace_minutes_override >= 0`.
- Index `ix_groups_tenant_status` on `(tenant_id, status)`.
- Index `ix_groups_tenant_academic_year` on `(tenant_id, academic_year_id)`.
- Index `ix_groups_tenant_subject` on `(tenant_id, tenant_subject_id)`.
- Concurrency: `xmin`.

Business rules enforced by the domain service:

- A `Draft` Group may have no `GroupSchedule`.
- Recurring Session generation requires at least one active `GroupSchedule`.
- `tenant_subject_id` and `academic_year_id` may change only while the Group has no Enrollments and no Sessions.
- `payment_cycle` may change only while no `StudentPaymentStatus` exists for the Group.

#### 4.3.7 `enrollments`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `student_id` | `uuid` | No | — | FK `students.id`. |
| `group_id` | `uuid` | No | — | FK `groups.id`. |
| `start_date` | `date` | No | — | — |
| `end_date` | `date` | Yes | — | `NULL` while `Active`. |
| `status` | `text` | No | `Active` | `Active`, `Completed`, `Withdrawn`, `Transferred`. |
| `end_reason` | `text` | Yes | — | Required when ended. |
| `ended_at_utc` | `timestamptz` | Yes | — | Required when ended. |
| `ended_by_membership_id` | `uuid` | Yes | — | FK `tenant_memberships.id`. |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `created_by_membership_id` | `uuid` | No | — | FK `tenant_memberships.id`. |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `uq_enrollments_tenant_id`: `UNIQUE (tenant_id, id)` for composite FKs.
- `ck_enrollments_dates`: `end_date IS NULL OR start_date <= end_date`.
- `ck_enrollments_status`: `(status = 'Active' AND end_date IS NULL) OR (status <> 'Active' AND end_date IS NOT NULL)`.
- `ck_enrollments_end_fields`: `status = 'Active' OR (ended_at_utc IS NOT NULL AND ended_by_membership_id IS NOT NULL AND end_reason IS NOT NULL)`.
- `ex_enrollments_no_overlap`: `EXCLUDE USING gist (tenant_id WITH =, student_id WITH =, group_id WITH =, daterange(start_date, end_date, '[]') WITH &&) WHERE (status = 'Active')`.
- Index `ix_enrollments_tenant_student_status` on `(tenant_id, student_id, status)`.
- Index `ix_enrollments_tenant_group_status` on `(tenant_id, group_id, status)`.
- Concurrency: `xmin`.

> Multiple active Enrollments in different Groups are allowed. Overlap in the same Group is rejected. Same-subject duplication produces a warning, not a block.

### 4.4 Scheduling

#### 4.4.1 `group_schedules`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `group_id` | `uuid` | No | — | FK `groups.id`. |
| `day_of_week` | `smallint` | No | — | ISO 1–7 (Monday = 1). |
| `local_start_time` | `time` | No | — | Tenant local time. |
| `duration_minutes` | `integer` | No | — | `> 0`. |
| `effective_from` | `date` | No | — | — |
| `effective_to` | `date` | Yes | — | `NULL` = open-ended. |
| `is_active` | `boolean` | No | `true` | — |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `uq_group_schedules_tenant_id`: `UNIQUE (tenant_id, id)` for composite FKs.
- `ck_group_schedules_day`: `day_of_week BETWEEN 1 AND 7`.
- `ck_group_schedules_duration`: `duration_minutes > 0`.
- `ck_group_schedules_dates`: `effective_to IS NULL OR effective_from <= effective_to`.
- Index `ix_group_schedules_tenant_group_active` on `(tenant_id, group_id, is_active)`.

#### 4.4.2 `sessions`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `group_id` | `uuid` | No | — | FK `groups.id`. |
| `group_schedule_id` | `uuid` | Yes | — | FK `group_schedules.id`; null for extra Sessions. |
| `starts_at_utc` | `timestamptz` | No | — | Planned start. |
| `ends_at_utc` | `timestamptz` | No | — | Planned end. |
| `duration_minutes` | `integer` | No | — | `> 0`. |
| `status` | `text` | No | `Scheduled` | `Scheduled`, `OpenAttendance`, `Closed`, `Cancelled`. |
| `is_extra_session` | `boolean` | No | `false` | — |
| `notes` | `text` | Yes | — | — |
| `attendance_opened_at_utc` | `timestamptz` | Yes | — | Actual open time. |
| `attendance_closed_at_utc` | `timestamptz` | Yes | — | Actual close time. |
| `created_by_membership_id` | `uuid` | No | — | FK `tenant_memberships.id`. |
| `updated_by_membership_id` | `uuid` | Yes | — | FK `tenant_memberships.id`. |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `uq_sessions_tenant_id`: `UNIQUE (tenant_id, id)` for composite FKs.
- `ck_sessions_duration`: `duration_minutes > 0`.
- `ck_sessions_end`: `ends_at_utc = starts_at_utc + (duration_minutes * interval '1 minute')`.
- `ck_sessions_status_timestamps`:
  - `Scheduled`: `attendance_opened_at_utc IS NULL AND attendance_closed_at_utc IS NULL`
  - `OpenAttendance`: `attendance_opened_at_utc IS NOT NULL AND attendance_closed_at_utc IS NULL`
  - `Closed`: `attendance_opened_at_utc IS NOT NULL AND attendance_closed_at_utc IS NOT NULL`
  - `Cancelled`: `attendance_opened_at_utc IS NULL AND attendance_closed_at_utc IS NULL`
- `ck_sessions_extra`: `(is_extra_session AND group_schedule_id IS NULL) OR (NOT is_extra_session AND group_schedule_id IS NOT NULL)`.
- `uq_sessions_generated`: `UNIQUE (group_schedule_id, starts_at_utc) WHERE group_schedule_id IS NOT NULL` — idempotent generation.
- Index `ix_sessions_tenant_group_start` on `(tenant_id, group_id, starts_at_utc)`.
- Index `ix_sessions_tenant_status_start` on `(tenant_id, status, starts_at_utc)`.
- Concurrency: `xmin`.

> No `actual_started_at_utc`. Planned start and attendance-open time are sufficient for Release 1. Actor attribution for automatically generated Sessions is unresolved (`DEF-24` / `DEF-T25`); do not assume that an owner membership is the creator.

#### 4.4.3 `session_time_changes`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `session_id` | `uuid` | No | — | FK `sessions.id`. |
| `old_starts_at_utc` | `timestamptz` | No | — | — |
| `old_ends_at_utc` | `timestamptz` | No | — | — |
| `new_starts_at_utc` | `timestamptz` | No | — | — |
| `new_ends_at_utc` | `timestamptz` | No | — | — |
| `reason` | `text` | No | — | Required. |
| `changed_by_membership_id` | `uuid` | No | — | FK `tenant_memberships.id`. |
| `changed_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `ck_session_time_changes_diff`: `old_starts_at_utc <> new_starts_at_utc OR old_ends_at_utc <> new_ends_at_utc`.
- `ck_session_time_changes_order`: `new_starts_at_utc < new_ends_at_utc`.
- Index `ix_session_time_changes_tenant_session` on `(tenant_id, session_id, changed_at_utc)`.

> Append-only. Session-time edits never recalculate existing Attendance.

### 4.5 Attendance

#### 4.5.1 `student_qr_tokens`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `student_id` | `uuid` | No | — | FK `students.id`. |
| `token_hash` | `text` | No | — | Unique hash. Never plaintext. |
| `encrypted_token` | `bytea` | Yes | — | Only if encrypted reprint is approved. |
| `version` | `integer` | No | `1` | `> 0`. |
| `issued_at_utc` | `timestamptz` | No | `now()` | — |
| `revoked_at_utc` | `timestamptz` | Yes | — | — |
| `replaced_by_token_id` | `uuid` | Yes | — | Self-FK. |
| `is_active` | `boolean` | No | `true` | One active token per Student. |
| `created_by_membership_id` | `uuid` | Yes | — | FK `tenant_memberships.id`. |

Constraints:

- `uq_student_qr_tokens_hash`: `UNIQUE (token_hash)`.
- `uq_student_qr_tokens_active`: `UNIQUE (tenant_id, student_id) WHERE is_active`.
- `ck_student_qr_tokens_active`: `(is_active AND revoked_at_utc IS NULL) OR (NOT is_active AND revoked_at_utc IS NOT NULL)`.
- `ck_student_qr_tokens_version`: `version > 0`.
- `ck_student_qr_tokens_replacement`: `replaced_by_token_id IS NULL OR replaced_by_token_id <> id`.
- Index `ix_student_qr_tokens_tenant_student` on `(tenant_id, student_id)`.

> Hash-only vs encrypted reprint is **DEF-02**. Do not implement a strategy until the security design approves it. `encrypted_token` is nullable and must not be populated by assumption.

#### 4.5.2 `attendances`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `session_id` | `uuid` | No | — | FK `sessions.id` (host Session). |
| `student_id` | `uuid` | No | — | FK `students.id`. |
| `enrollment_id` | `uuid` | No | — | FK `enrollments.id` (academic source). |
| `original_session_id` | `uuid` | Yes | — | FK `sessions.id`; optional missed Session. |
| `attendance_type` | `text` | No | `Regular` | `Regular`, `Makeup`. |
| `status` | `text` | No | — | `Present`, `Late`, `Absent`, `Excused`. |
| `checked_in_at_utc` | `timestamptz` | Yes | — | Required for `Present`/`Late`. |
| `recorded_at_utc` | `timestamptz` | No | `now()` | — |
| `recorded_by_membership_id` | `uuid` | No | — | FK `tenant_memberships.id`. |
| `updated_at_utc` | `timestamptz` | Yes | — | — |
| `updated_by_membership_id` | `uuid` | Yes | — | FK `tenant_memberships.id`. |

Constraints:

- `uq_attendances_tenant_id`: `UNIQUE (tenant_id, id)` for composite FKs.
- `uq_attendances_session_student`: `UNIQUE (tenant_id, session_id, student_id)`.
- `ck_attendances_type`: `attendance_type IN ('Regular','Makeup')`.
- `ck_attendances_status`: `status IN ('Present','Late','Absent','Excused')`.
- `ck_attendances_checked_in`: `status NOT IN ('Present','Late') OR checked_in_at_utc IS NOT NULL`.
- `ck_attendances_original_session`: `original_session_id IS NULL OR attendance_type = 'Makeup'`.
- `ck_attendances_updated`: `(updated_at_utc IS NULL AND updated_by_membership_id IS NULL) OR (updated_at_utc IS NOT NULL AND updated_by_membership_id IS NOT NULL)`.
- Index `ix_attendances_tenant_session` on `(tenant_id, session_id)`.
- Index `ix_attendances_tenant_student_recorded` on `(tenant_id, student_id, recorded_at_utc)`.
- Concurrency: `xmin`.

Cross-table invariants are listed in section 7.

#### 4.5.3 `attendance_audit_logs`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `attendance_id` | `uuid` | No | — | FK `attendances.id`. |
| `actor_membership_id` | `uuid` | No | — | FK `tenant_memberships.id`. |
| `old_status` | `text` | Yes | — | `NULL` on creation. |
| `new_status` | `text` | No | — | — |
| `old_checked_in_at_utc` | `timestamptz` | Yes | — | — |
| `new_checked_in_at_utc` | `timestamptz` | Yes | — | — |
| `reason` | `text` | Yes | — | Required for post-close edits. |
| `changed_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `ck_attendance_audit_logs_status`: `(old_status IS NULL OR old_status IN ('Present','Late','Absent','Excused')) AND new_status IN ('Present','Late','Absent','Excused')`.
- `ck_attendance_audit_logs_change`: `old_status IS DISTINCT FROM new_status OR old_checked_in_at_utc IS DISTINCT FROM new_checked_in_at_utc`.
- Index `ix_attendance_audit_logs_tenant_attendance` on `(tenant_id, attendance_id, changed_at_utc)`.

> Append-only. No update/delete through the application role.

### 4.6 Student Payments

#### 4.6.1 `student_payment_statuses`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `student_id` | `uuid` | No | — | FK `students.id`. |
| `group_id` | `uuid` | No | — | FK `groups.id`. |
| `session_id` | `uuid` | Yes | — | FK `sessions.id`; required for PerSession. |
| `payment_cycle` | `text` | No | — | `Monthly`, `PerSession`; snapshot. |
| `period_start` | `date` | Yes | — | First day of month for Monthly. |
| `period_end` | `date` | Yes | — | Last day of month for Monthly. |
| `status` | `text` | No | `Unpaid` | `Paid`, `Unpaid`. |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `created_by_membership_id` | `uuid` | No | — | FK `tenant_memberships.id`. |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_by_membership_id` | `uuid` | No | — | FK `tenant_memberships.id`. |

Constraints:

- `uq_student_payment_statuses_tenant_id`: `UNIQUE (tenant_id, id)` for composite FKs.
- `ck_student_payment_statuses_cycle`: `payment_cycle IN ('Monthly','PerSession')`.
- `ck_student_payment_statuses_status`: `status IN ('Paid','Unpaid')`.
- `ck_student_payment_statuses_shape`:
  - `(payment_cycle = 'Monthly' AND session_id IS NULL AND period_start IS NOT NULL AND period_end IS NOT NULL)`
  - `OR (payment_cycle = 'PerSession' AND session_id IS NOT NULL AND period_start IS NULL AND period_end IS NULL)`
- `ck_student_payment_statuses_period`:
  - `period_start IS NULL`
  - `OR (period_start <= period_end AND date_trunc('month', period_start)::date = period_start AND (date_trunc('month', period_start) + interval '1 month - 1 day')::date = period_end)`
- `uq_student_payment_statuses_monthly`: `UNIQUE (tenant_id, student_id, group_id, period_start) WHERE session_id IS NULL`.
- `uq_student_payment_statuses_session`: `UNIQUE (tenant_id, student_id, group_id, session_id) WHERE session_id IS NOT NULL`.
- Index `ix_student_payment_statuses_tenant_group_period` on `(tenant_id, group_id, period_start)`.
- Index `ix_student_payment_statuses_tenant_group_session` on `(tenant_id, group_id, session_id)`.
- Index `ix_student_payment_statuses_tenant_student_status` on `(tenant_id, student_id, status)`.
- Concurrency: `xmin`.

> `payment_cycle` is a snapshot. If a Group's cycle changes (only allowed before any status exists), existing rows keep their original shape. Actor attribution for automatically generated Monthly statuses is unresolved (`DEF-24` / `DEF-T25`); do not assume that an owner membership is the creator.

#### 4.6.2 `student_payment_status_history`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `student_payment_status_id` | `uuid` | No | — | FK `student_payment_statuses.id`. |
| `previous_status` | `text` | Yes | — | `NULL` on creation. |
| `new_status` | `text` | No | — | `Paid`, `Unpaid`. |
| `reason` | `text` | Yes | — | Optional. |
| `changed_at_utc` | `timestamptz` | No | `now()` | — |
| `actor_membership_id` | `uuid` | No | — | FK `tenant_memberships.id`. |

Constraints:

- `ck_student_payment_status_history_previous`: `previous_status IS NULL OR previous_status IN ('Paid','Unpaid')`.
- `ck_student_payment_status_history_new`: `new_status IN ('Paid','Unpaid')`.
- `ck_student_payment_status_history_change`: `previous_status IS DISTINCT FROM new_status`.
- Index `ix_student_payment_status_history_tenant_status` on `(tenant_id, student_payment_status_id, changed_at_utc)`.

> Append-only. `previous_status IS NULL` records creation. Actor attribution for automatically generated creation entries is unresolved (`DEF-24` / `DEF-T25`).

### 4.7 Platform Operations

#### 4.7.1 `plans`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `code` | `varchar(50)` | No | — | Unique. |
| `name` | `text` | No | — | — |
| `monthly_price` | `numeric(12,2)` | No | — | `>= 0`; EGP. |
| `currency` | `char(3)` | No | `EGP` | — |
| `trial_days` | `integer` | No | `14` | `>= 0`. |
| `grace_days` | `integer` | No | `7` | `>= 0`. |
| `is_active` | `boolean` | No | `true` | — |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `uq_plans_code`: `UNIQUE (code)`.
- `ck_plans_price`: `monthly_price >= 0`.
- `ck_plans_trial`: `trial_days >= 0`.
- `ck_plans_grace`: `grace_days >= 0`.

#### 4.7.2 `tenant_subscriptions`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`; unique. |
| `plan_id` | `uuid` | No | — | FK `plans.id`. |
| `status` | `text` | No | `Trial` | `Trial`, `Active`, `GracePeriod`, `ReadOnly`. |
| `trial_starts_at_utc` | `timestamptz` | No | — | — |
| `trial_ends_at_utc` | `timestamptz` | No | — | — |
| `current_period_starts_at_utc` | `timestamptz` | Yes | — | — |
| `current_period_ends_at_utc` | `timestamptz` | Yes | — | — |
| `grace_ends_at_utc` | `timestamptz` | Yes | — | — |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `uq_tenant_subscriptions_tenant`: `UNIQUE (tenant_id)`.
- `uq_tenant_subscriptions_tenant_id`: `UNIQUE (tenant_id, id)` for composite FKs.
- `ck_tenant_subscriptions_status`: `status IN ('Trial','Active','GracePeriod','ReadOnly')`.
- `ck_tenant_subscriptions_trial`: `trial_ends_at_utc > trial_starts_at_utc`.
- `ck_tenant_subscriptions_period`: `(current_period_starts_at_utc IS NULL) = (current_period_ends_at_utc IS NULL)`.
- `ck_tenant_subscriptions_period_order`: `current_period_starts_at_utc IS NULL OR current_period_ends_at_utc > current_period_starts_at_utc`.
- `ck_tenant_subscriptions_grace`: `grace_ends_at_utc IS NULL OR current_period_ends_at_utc IS NULL OR grace_ends_at_utc > current_period_ends_at_utc`.
- Concurrency: `xmin`.

> No `Cancelled` status. Billing lifecycle is separate from `tenants.access_state` and `tenant_suspensions`.

#### 4.7.3 `platform_payment_records`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `tenant_subscription_id` | `uuid` | No | — | FK `tenant_subscriptions.id`. |
| `amount` | `numeric(12,2)` | No | — | `> 0`; platform payment only. |
| `currency` | `char(3)` | No | `EGP` | — |
| `payment_method` | `text` | No | — | For example `VodafoneCash`, `Manual`. |
| `reference` | `text` | Yes | — | Transfer reference. |
| `evidence_reference` | `text` | Yes | — | WhatsApp/proof reference. |
| `status` | `text` | No | `Pending` | `Pending`, `Verified`, `Rejected`. |
| `submitted_at_utc` | `timestamptz` | No | `now()` | — |
| `verified_at_utc` | `timestamptz` | Yes | — | — |
| `verified_by_platform_admin_user_id` | `uuid` | Yes | — | FK `platform_admins.user_id`. |
| `rejection_reason` | `text` | Yes | — | Required when rejected. |
| `period_starts_at_utc` | `timestamptz` | Yes | — | — |
| `period_ends_at_utc` | `timestamptz` | Yes | — | — |

Constraints:

- `ck_platform_payment_records_amount`: `amount > 0`.
- `ck_platform_payment_records_status`: `status IN ('Pending','Verified','Rejected')`.
- `ck_platform_payment_records_verified`: `status <> 'Verified' OR (verified_at_utc IS NOT NULL AND verified_by_platform_admin_user_id IS NOT NULL)`.
- `ck_platform_payment_records_rejected`: `status <> 'Rejected' OR rejection_reason IS NOT NULL`.
- `ck_platform_payment_records_period`: `(period_starts_at_utc IS NULL) = (period_ends_at_utc IS NULL)`.
- `ck_platform_payment_records_period_order`: `period_starts_at_utc IS NULL OR period_ends_at_utc > period_starts_at_utc`.
- Index `ix_platform_payment_records_tenant_submitted` on `(tenant_id, submitted_at_utc)`.
- Index `ix_platform_payment_records_status` on `(status)`.

> This table records the Teacher's payment to the platform. It is not a student payment ledger.

#### 4.7.4 `tenant_suspensions`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `suspension_type` | `text` | No | — | `Admin`, `OwnerPause`. |
| `reason` | `text` | No | — | Required. |
| `notes` | `text` | Yes | — | — |
| `suspended_at_utc` | `timestamptz` | No | `now()` | — |
| `suspended_by_user_id` | `uuid` | Yes | — | FK `users.id`. |
| `lifted_at_utc` | `timestamptz` | Yes | — | — |
| `lifted_by_user_id` | `uuid` | Yes | — | FK `users.id`. |

Constraints:

- `ck_tenant_suspensions_type`: `suspension_type IN ('Admin','OwnerPause')`.
- `ck_tenant_suspensions_lift`: `(lifted_at_utc IS NULL AND lifted_by_user_id IS NULL) OR (lifted_at_utc IS NOT NULL AND lifted_by_user_id IS NOT NULL)`.
- `ck_tenant_suspensions_order`: `lifted_at_utc IS NULL OR lifted_at_utc >= suspended_at_utc`.
- `uq_tenant_suspensions_active`: `UNIQUE (tenant_id) WHERE lifted_at_utc IS NULL`.
- Index `ix_tenant_suspensions_tenant_suspended` on `(tenant_id, suspended_at_utc)`.

> Suspension is separate from subscription status. Release 1 default: a suspended Tenant is denied login for all Tenant members.

#### 4.7.5 `support_access_grants`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | No | — | FK `tenants.id`. |
| `granted_by_owner_user_id` | `uuid` | No | — | FK `users.id`. |
| `granted_to_platform_admin_user_id` | `uuid` | No | — | FK `platform_admins.user_id`. |
| `purpose` | `text` | No | — | Required. |
| `granted_at_utc` | `timestamptz` | No | `now()` | — |
| `expires_at_utc` | `timestamptz` | No | — | — |
| `revoked_at_utc` | `timestamptz` | Yes | — | — |
| `status` | `text` | No | `Active` | `Active`, `Expired`, `Revoked`. |

Constraints:

- `ck_support_access_grants_status`: `status IN ('Active','Expired','Revoked')`.
- `ck_support_access_grants_expiry`: `expires_at_utc > granted_at_utc`.
- `ck_support_access_grants_revoked`: `status <> 'Revoked' OR revoked_at_utc IS NOT NULL`.
- Index `ix_support_access_grants_tenant_status` on `(tenant_id, status)`.
- Index `ix_support_access_grants_admin_status` on `(granted_to_platform_admin_user_id, status)`.

> Support Operator is outside Release 1. Grants are issued to Platform Admins.

#### 4.7.6 `audit_logs`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | Yes | — | FK `tenants.id`. |
| `actor_user_id` | `uuid` | Yes | — | FK `users.id`. |
| `actor_membership_id` | `uuid` | Yes | — | FK `tenant_memberships.id`. |
| `platform_admin_user_id` | `uuid` | Yes | — | FK `platform_admins.user_id`. |
| `action` | `text` | No | — | For example `StudentDeactivated`. |
| `entity_type` | `text` | No | — | — |
| `entity_id` | `uuid` | Yes | — | Value, not a foreign key. |
| `before_json` | `jsonb` | Yes | — | Redacted. |
| `after_json` | `jsonb` | Yes | — | Redacted. |
| `reason` | `text` | Yes | — | Required for sensitive actions. |
| `occurred_at_utc` | `timestamptz` | No | `now()` | — |
| `correlation_id` | `uuid` | Yes | — | Request/operation trace. |
| `client_ip` | `inet` | Yes | — | Optional; privacy-reviewed. |

Constraints:

- `ck_audit_logs_actor`: `actor_user_id IS NOT NULL OR actor_membership_id IS NOT NULL OR platform_admin_user_id IS NOT NULL`.
- Index `ix_audit_logs_tenant_occurred` on `(tenant_id, occurred_at_utc)`.
- Index `ix_audit_logs_entity` on `(entity_type, entity_id)`.
- Index `ix_audit_logs_correlation` on `(correlation_id)`.

Append-only enforcement:

```sql
CREATE OR REPLACE FUNCTION prevent_audit_log_mutation()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
  RAISE EXCEPTION 'audit_logs is append-only';
END;
$$;

CREATE TRIGGER trg_audit_logs_no_update
BEFORE UPDATE OR DELETE ON audit_logs
FOR EACH ROW EXECUTE FUNCTION prevent_audit_log_mutation();
```

> `entity_id` is intentionally not a foreign key so a permitted hard delete does not erase audit history.

#### 4.7.7 `background_jobs`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `job_type` | `text` | No | — | For example `GenerateSessions`. |
| `tenant_id` | `uuid` | Yes | — | FK `tenants.id`; required for Tenant jobs. |
| `payload_json` | `jsonb` | No | `'{}'::jsonb` | Versioned payload; no secrets. |
| `status` | `text` | No | `Pending` | `Pending`, `Leased`, `Running`, `Succeeded`, `Failed`, `DeadLettered`. |
| `run_at_utc` | `timestamptz` | No | `now()` | — |
| `lease_owner` | `text` | Yes | — | Instance id. |
| `lease_expires_at_utc` | `timestamptz` | Yes | — | — |
| `attempts` | `integer` | No | `0` | `>= 0`. |
| `max_attempts` | `integer` | No | `5` | `> 0`. |
| `last_error` | `text` | Yes | — | — |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `updated_at_utc` | `timestamptz` | No | `now()` | — |

Constraints:

- `ck_background_jobs_status`: `status IN ('Pending','Leased','Running','Succeeded','Failed','DeadLettered')`.
- `ck_background_jobs_attempts`: `attempts >= 0`.
- `ck_background_jobs_max_attempts`: `max_attempts > 0`.
- `ck_background_jobs_lease`: `(status NOT IN ('Leased','Running')) OR (lease_owner IS NOT NULL AND lease_expires_at_utc IS NOT NULL)`.
- Index `ix_background_jobs_status_run_at` on `(status, run_at_utc)`.
- Index `ix_background_jobs_tenant_status` on `(tenant_id, status)`.
- Concurrency: `xmin`.

> Claiming uses `FOR UPDATE SKIP LOCKED` with a lease expiry. Jobs are idempotent and Tenant context is explicit.

#### 4.7.8 `background_job_runs`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `job_id` | `uuid` | No | — | FK `background_jobs.id`. |
| `started_at_utc` | `timestamptz` | No | `now()` | — |
| `finished_at_utc` | `timestamptz` | Yes | — | — |
| `status` | `text` | No | — | `Succeeded`, `Failed`. |
| `error` | `text` | Yes | — | Required when failed. |

Constraints:

- `ck_background_job_runs_status`: `status IN ('Succeeded','Failed')`.
- `ck_background_job_runs_finished`: `finished_at_utc IS NULL OR finished_at_utc >= started_at_utc`.
- `ck_background_job_runs_error`: `(status = 'Succeeded' AND error IS NULL) OR (status = 'Failed' AND error IS NOT NULL)`.
- Index `ix_background_job_runs_job_started` on `(job_id, started_at_utc)`.

#### 4.7.9 `idempotency_keys`

| Column | Type | Null | Default | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `uuid` | No | `gen_random_uuid()` | PK. |
| `tenant_id` | `uuid` | Yes | — | FK `tenants.id`. |
| `user_id` | `uuid` | No | — | FK `users.id`. |
| `key` | `text` | No | — | Client-supplied idempotency key. |
| `request_hash` | `text` | No | — | Detects key reuse with a different body. |
| `response_status` | `integer` | Yes | — | Cached response. |
| `response_body` | `jsonb` | Yes | — | Cached response. |
| `created_at_utc` | `timestamptz` | No | `now()` | — |
| `expires_at_utc` | `timestamptz` | No | — | — |

Constraints:

- `uq_idempotency_keys_scope`: `UNIQUE (user_id, key)`.
- `ck_idempotency_keys_expiry`: `expires_at_utc > created_at_utc`.
- Index `ix_idempotency_keys_expiry` on `(expires_at_utc)`.

> Used for critical POSTs such as attendance close, subscription renewal, and payment verification. A reused key with a different `request_hash` is rejected.

---

## 5. Relationship and cardinality summary

| Relationship | Cardinality | Rule |
| :--- | :--- | :--- |
| `users -> tenant_memberships` | 1 to 0..N historical | At most one `Active` membership per User. |
| `tenants -> tenant_memberships` | 1 to 1..N | One owner and zero or more assistants. |
| `users -> tenants` (owner) | 1 to 0..1 | At most one Tenant owned per User. |
| `tenants -> students` | 1 to 0..N | Every Student belongs to one Tenant. |
| `students -> student_guardians` | 1 to 0..1 | One optional guardian. |
| `subject_catalog -> tenant_subjects` | 1 to 0..N | Catalog entries are shared; custom subjects have no catalog row. |
| `tenants -> tenant_subjects` | 1 to 1..N | One primary subject by default; additional subjects allowed. |
| `tenants -> academic_years` | 1 to 0..N | At most one `is_current`. |
| `academic_years -> groups` | 1 to 0..N | Each Group belongs to one AcademicYear. |
| `tenant_subjects -> groups` | 1 to 0..N | Each Group references one TenantSubject. |
| `students -> enrollments` | 1 to 0..N | Historical and active participation. |
| `groups -> enrollments` | 1 to 0..N | Each Enrollment references one Group. |
| `groups -> group_schedules` | 1 to 0..N | A Draft Group may have none. |
| `groups -> sessions` | 1 to 0..N | Each Session belongs to one Group. |
| `group_schedules -> sessions` | 1 to 0..N optional | Extra Sessions have no schedule source. |
| `sessions -> attendances` | 1 to 0..N | One attendance row per Student/Session. |
| `students -> attendances` | 1 to 0..N | Attendance history. |
| `enrollments -> attendances` | 1 to 0..N | Academic source for Regular/Makeup. |
| `attendances -> attendance_audit_logs` | 1 to 0..N | Append-only history. |
| `students -> student_qr_tokens` | 1 to 0..N | One active token per Student. |
| `students/groups/sessions -> student_payment_statuses` | 1 to 0..N | Monthly or PerSession status. |
| `student_payment_statuses -> student_payment_status_history` | 1 to 0..N | Append-only history. |
| `tenants -> tenant_subscriptions` | 1 to 1 current | One current subscription per Tenant. |
| `tenant_subscriptions -> platform_payment_records` | 1 to 0..N | Manual platform payments. |
| `tenants -> tenant_suspensions` | 1 to 0..N | At most one active suspension. |
| `tenants -> support_access_grants` | 1 to 0..N | Purpose-bound support access. |
| `tenant_memberships/groups -> assistant_group_assignments` | 1 to 0..N | Assignment scopes Attendance Assistants. |
| `tenants -> audit_logs` | 1 to 0..N | Tenant activity; platform actions may be Tenant-null. |

---

## 6. Critical constraints and indexes

| Area | Constraint / index | Purpose |
| :--- | :--- | :--- |
| **Tenant isolation** | Composite FKs `(tenant_id, <entity>_id)` to `(tenant_id, id)` | Prevent cross-Tenant links. |
| **One active membership** | `UNIQUE (user_id) WHERE status = 'Active'` | Enforce MEM-01. |
| **One owner per Tenant** | `UNIQUE (tenant_id) WHERE membership_type = 'Owner' AND status = 'Active'` | Enforce one owner. |
| **One Tenant per owner** | `UNIQUE (owner_user_id)` on `tenants` | Enforce at most one owned Tenant. |
| **Student code** | `UNIQUE (tenant_id, student_code)` | Unique within Tenant; never reused. |
| **Primary subject** | `UNIQUE (tenant_id) WHERE is_primary` | At most one primary subject. |
| **Academic year** | `UNIQUE (tenant_id, name)`; `UNIQUE (tenant_id) WHERE is_current` | No duplicate/current ambiguity. |
| **Enrollment overlap** | `EXCLUDE USING gist (... daterange(...) WITH &&) WHERE status = 'Active'` | No overlapping active Enrollment in the same Group. |
| **Attendance** | `UNIQUE (tenant_id, session_id, student_id)` | Duplicate scan protection. |
| **QR** | `UNIQUE (token_hash)`; `UNIQUE (tenant_id, student_id) WHERE is_active` | One valid active QR per Student. |
| **Monthly payment** | `UNIQUE (tenant_id, student_id, group_id, period_start) WHERE session_id IS NULL` | One monthly status. |
| **PerSession payment** | `UNIQUE (tenant_id, student_id, group_id, session_id) WHERE session_id IS NOT NULL` | One per-session status. |
| **Payment shape** | `CHECK` on cycle/session/period | Monthly has period/no session; PerSession has session/no period. |
| **Session duration** | `CHECK ends_at_utc = starts_at_utc + duration` | Valid planned times. |
| **Generated Session** | `UNIQUE (group_schedule_id, starts_at_utc) WHERE group_schedule_id IS NOT NULL` | Idempotent generation. |
| **Assignment overlap** | `EXCLUDE USING gist (... daterange(...) WITH &&)` | No overlapping assignment for the same membership/Group. |
| **Suspension** | `UNIQUE (tenant_id) WHERE lifted_at_utc IS NULL` | One active suspension per Tenant. |
| **Audit immutability** | Trigger prevents `UPDATE`/`DELETE` | Append-only audit. |
| **Idempotency** | `UNIQUE (user_id, key)` | Safe retries. |

---

## 7. Cross-table invariants and enforcement

Some invariants span tables and cannot be expressed as a simple `CHECK`. They must be enforced inside the owning module's transaction and covered by integration tests. Where feasible, a PostgreSQL trigger provides defense in depth.

| Invariant | Enforcement |
| :--- | :--- |
| **Regular attendance:** `enrollment.group_id = session.group_id`. | Attendance domain service + integration test; optional trigger. |
| **Makeup attendance:** same `tenant_id`; `enrollment.group.tenant_subject_id = session.group.tenant_subject_id`; `original_session_id` (if present) belongs to `enrollment.group_id`. | Attendance domain service + integration test; optional trigger. |
| **Attendance Student/Tenant match:** `attendance.tenant_id = session.tenant_id = student.tenant_id = enrollment.tenant_id`. | Composite FKs + service validation. |
| **Enrollment Tenant match:** `student.tenant_id = group.tenant_id = enrollment.tenant_id`. | Composite FKs. |
| **Session Tenant match:** `session.tenant_id = group.tenant_id`. | Composite FK. |
| **Payment status Tenant match:** `student.tenant_id = group.tenant_id = session.tenant_id = status.tenant_id`. | Composite FKs. |
| **Group subject/AcademicYear immutability:** no change after Enrollments or Sessions exist. | Group domain service + concurrency token. |
| **Group PaymentCycle immutability:** no change after payment statuses exist. | Student Payments/Group domain service + integration test. |
| **Owner membership matches `tenants.owner_user_id`.** | Signup/ownership workflow + integration test. |
| **Assistant assignment does not grant permission.** | Authorization service: permission AND active assignment. |
| **Suspended Tenant cannot log in.** | Authorization/authentication pipeline + Tenant access state. |
| **ReadOnly blocks writes.** | Authorization policy + endpoint tests. |
| **Student deactivation ends active Enrollments at the effective date.** | Academic Management transaction + audit. |
| **Cancelled Session has no Attendance or payment statuses.** | Session lifecycle rule + Attendance/Payments services. |

### 7.1 Optional trigger for attendance eligibility

If the team chooses database enforcement, implement a `BEFORE INSERT OR UPDATE` trigger on `attendances` that:

1. Loads the Session, Enrollment, Student, and Groups.
2. Rejects Tenant mismatches.
3. For `Regular`, rejects `enrollment.group_id <> session.group_id`.
4. For `Makeup`, rejects `enrollment.group.tenant_subject_id <> session.group.tenant_subject_id`.
5. For `Makeup` with `original_session_id`, rejects a Session that does not belong to `enrollment.group_id`.

The domain service must still perform the same validation for a clear error response. Do not rely on the trigger alone.

---

## 8. Core workflows

| Workflow | Database behavior |
| :--- | :--- |
| **Teacher signup** | Create `users`, `tenants`, owner `tenant_memberships`, Trial `tenant_subscriptions` in one transaction. |
| **Assistant invitation** | Create `assistant_invitations` with a one-time hash; expire in 24h; consume once; create/reactivate `users` + Assistant membership; reject Teacher accounts. |
| **Student deactivation** | Set `students.status = 'Inactive'`, `deactivated_at_utc`, `deactivation_reason`, `deactivated_by_membership_id`; end active `enrollments` at the effective date with `status = 'Withdrawn'` and end fields; audit. |
| **Enrollment transfer** | End old Enrollment as `Transferred`; create new `Active` Enrollment; audit; no history rewrite. |
| **Group pause** | Stop future schedule generation; explicitly cancel/reschedule affected future Sessions; preserve history. |
| **Schedule edit** | Close old `group_schedules` effective range; create new schedule for a future date; never rewrite past Sessions. |
| **Session generation** | Insert `sessions` with `group_schedule_id` + `starts_at_utc`; unique index makes retries idempotent. |
| **Open attendance** | `sessions.status = 'OpenAttendance'`, `attendance_opened_at_utc = now()`; per-session payment statuses generated for expected Students. |
| **Close attendance** | Build expected roster; review missing Students; create `Absent` outcomes; set `status = 'Closed'`, `attendance_closed_at_utc`; idempotent; audit. |
| **Makeup attendance** | Insert `attendances` with original `enrollment_id`, host `session_id`, `attendance_type = 'Makeup'`, optional `original_session_id`; validate same Tenant/Subject. |
| **Monthly payment** | Upsert one `Paid`/`Unpaid` row per Student/Group/calendar month; no prorating; history on change. |
| **Per-session payment** | Generate rows when attendance opens for expected Students; no rows for Cancelled Sessions; history on change. |
| **Subscription expiry** | `Trial`/`Active` -> `GracePeriod` -> `ReadOnly`; update `tenants.access_state`; audit. |
| **Subscription renewal** | Verified payment extends from current expiry (Active) or prior expiry (GracePeriod); after ReadOnly, new period starts at verification date; update access state; audit. |
| **Suspension** | Create `tenant_suspensions`; set `tenants.access_state = 'Suspended'`; audit. Lift recomputes access state from subscription. |
| **Support access** | Owner creates `support_access_grants`; Platform Admin access validates purpose, expiry, and Tenant; audit. |

---

## 9. Authorization and Tenant security

1. Resolve Tenant context from the authenticated User's single active `TenantMembership`. Never trust a `TenantId` supplied by Angular.
2. Effective permission = role permissions + explicit grants - explicit denies. Explicit deny wins.
3. Attendance Assistant needs both attendance permission and an active `assistant_group_assignments` row for the target Group.
4. General Assistant receives broader access only through explicit permissions.
5. Platform Admin is a separate platform-level principal, never a Tenant role. MFA is required.
6. Support access requires an active `support_access_grants` row with matching Tenant, Platform Admin, purpose, and expiry.
7. Apply Tenant scoping to reads, writes, background jobs, exports, QR lookup, reports, and read models.
8. ReadOnly enforcement is server-side; hiding UI controls is not authorization.
9. Suspended Tenants are denied login for all Tenant members in Release 1.
10. Audit every sensitive action with actor, Tenant, action, target, before/after, reason, and correlation.

---

## 10. Release 1 exclusions

| Excluded | Reason / future option |
| :--- | :--- |
| **Student/parent accounts and portal** | No student-facing identity in MVP. |
| **Online video learning** | Deferred due to hosting and payment complexity. |
| **Student amounts, balances, installments, expenses, profit/loss** | `Paid`/`Unpaid` only. |
| **Automated payment gateway** | Manual proof + admin verification initially. |
| **Offline attendance sync** | Online-only; show disconnected state; paper fallback then manual entry. |
| **Branches/rooms hierarchy** | Keep initial Tenant model lean. |
| **Full support ticketing** | WhatsApp + contact form initially. |
| **Term/Semester entity** | `AcademicYear` only until a real need is validated. |
| **Multiple guardians** | One optional guardian record initially. |
| **Cancelled subscription status** | No approved cancellation workflow. |
| **Support Operator** | Outside Release 1. |
| **Multi-tenant switching** | One active membership per User. |
| **ConsentRecord** | Legal review required; not a Release 1 table. |

---

## 11. Deferred schema: `ConsentRecord`

`ConsentRecord` is **not** part of the Release 1 physical schema. The ERD v1.0 proposal is retained here only as a design note for the legal workstream.

Do not create this table until:

1. Egyptian legal/privacy review defines the consent policy and evidence requirements.
2. The Product Owner approves a decision in the Decision Register.
3. The technical model is reviewed for data minimization, retention, and access control.

A future model is likely to include: consent type, purpose, policy version, guardian/student reference, consent method, evidence reference, granted/withdrawn timestamps, and the recording membership. The exact fields are intentionally not fixed.

---

## 12. Mermaid domain ERD overview

```mermaid
erDiagram
    USERS ||--o{ REFRESH_TOKENS : has
    USERS ||--o{ TENANT_MEMBERSHIPS : joins
    USERS ||--o| TENANTS : owns
    TENANTS ||--o{ TENANT_MEMBERSHIPS : has
    TENANTS ||--o{ TENANT_SEQUENCES : allocates
    TENANTS ||--o{ STUDENTS : manages
    STUDENTS ||--o| STUDENT_GUARDIANS : has
    STUDENTS ||--o{ ENROLLMENTS : enrolls
    TENANTS ||--o{ TENANT_SUBJECTS : configures
    SUBJECT_CATALOG o|--o{ TENANT_SUBJECTS : source
    TENANTS ||--o{ ACADEMIC_YEARS : defines
    TENANT_SUBJECTS ||--o{ GROUPS : categorizes
    ACADEMIC_YEARS ||--o{ GROUPS : organizes
    GROUPS ||--o{ ENROLLMENTS : receives
    GROUPS ||--o{ GROUP_SCHEDULES : schedules
    GROUPS ||--o{ SESSIONS : holds
    GROUP_SCHEDULES o|--o{ SESSIONS : generates
    SESSIONS ||--o{ ATTENDANCES : records
    STUDENTS ||--o{ ATTENDANCES : attends
    ENROLLMENTS ||--o{ ATTENDANCES : source
    ATTENDANCES ||--o{ ATTENDANCE_AUDIT_LOGS : history
    SESSIONS ||--o{ SESSION_TIME_CHANGES : changes
    STUDENTS ||--o{ STUDENT_QR_TOKENS : owns
    GROUPS ||--o{ STUDENT_PAYMENT_STATUSES : tracks
    STUDENTS ||--o{ STUDENT_PAYMENT_STATUSES : payment
    SESSIONS o|--o{ STUDENT_PAYMENT_STATUSES : per_session
    STUDENT_PAYMENT_STATUSES ||--o{ STUDENT_PAYMENT_STATUS_HISTORY : history
    TENANTS ||--o| TENANT_SUBSCRIPTIONS : subscribes
    PLANS ||--o{ TENANT_SUBSCRIPTIONS : plan
    TENANT_SUBSCRIPTIONS ||--o{ PLATFORM_PAYMENT_RECORDS : payments
    TENANT_MEMBERSHIPS ||--o{ ASSISTANT_GROUP_ASSIGNMENTS : assigned
    GROUPS ||--o{ ASSISTANT_GROUP_ASSIGNMENTS : scoped
    TENANTS ||--o{ TENANT_SUSPENSIONS : suspends
    TENANTS ||--o{ SUPPORT_ACCESS_GRANTS : support
    PLATFORM_ADMINS ||--o{ SUPPORT_ACCESS_GRANTS : grants
    TENANTS ||--o{ AUDIT_LOGS : audits
    TENANTS ||--o{ BACKGROUND_JOBS : jobs
    BACKGROUND_JOBS ||--o{ BACKGROUND_JOB_RUNS : runs
```

---

## 13. Handoff to physical schema

This is the complete logical ERD baseline for Release 1. It is not a SQL migration script.

The next artifact (Sprint 1) must specify:

1. Exact EF Core configurations, value converters, and `UseXminAsConcurrencyToken()` mappings.
2. Nullability and default mapping for every column.
3. Composite alternate keys and composite foreign keys.
4. Partial unique indexes and `btree_gist` exclusion constraints.
5. Check constraints and the optional attendance-eligibility trigger.
6. Delete behavior per relationship (`RESTRICT` by default).
7. Migration order per `docs/architecture/MODULE-OWNERSHIP-MAP.md`, applied by the approved dedicated deployment-time migration runner (`DEF-15` / `DEF-T13`): per-module migration histories in the shared `public` schema, a shared PostgreSQL advisory lock to serialize concurrent deployments, no migrations on API startup, and no runtime DDL.
8. Integration tests for every critical constraint.
9. A real PostgreSQL test environment (Docker/Testcontainers).
10. A seed strategy for `permissions`, system `roles`, `subject_catalog`, and the single approved `plans` row through the approved migration/seed step once defined.
11. Resolution of schema-affecting deferred items before finalizing migrations: QR token storage/reprint (`DEF-02` / `DEF-T01`), StudentCode allocation details (`DEF-23` / `DEF-T20`), and actor attribution for automatic Session/Monthly payment generation (`DEF-24` / `DEF-T25`).

Implement only the agreed Release 1 scope. Preserve the listed extension points without prematurely building deferred modules.

---

**End of ERD v2.0**
