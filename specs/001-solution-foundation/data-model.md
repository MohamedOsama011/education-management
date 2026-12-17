# Phase 1 Data Model — Sprint 1 Solution Foundation

**Feature**: `specs/001-solution-foundation/spec.md` | **Date**: 2026-12-15

## 1. Business entities

**None.** This sprint introduces no business entity, aggregate, table, column, constraint, index, seed record, or API resource. The ERD (`docs/product/ERD.md`, 37 tables) remains the approved future logical model and is **not** implemented here. The domain invariants in `docs/product/DOMAIN-MODEL.md` are therefore not exercised by this feature.

## 2. Technical persistence structure

The only "model" in this sprint is structural: one DbContext type per module, all targeting the same approved PostgreSQL database and shared schema, with no entity configuration.

| Module | DbContext type | Artifact owner | Tables in this sprint | Migration status |
| :--- | :--- | :--- | :--- | :--- |
| Identity & Access | `IdentityAccessDbContext` | `EducationManagement.Modules.IdentityAccess/Infrastructure` | 0 | Deferred (`DEF-T13`) |
| Tenant Workspace | `TenantWorkspaceDbContext` | `EducationManagement.Modules.TenantWorkspace/Infrastructure` | 0 | Deferred (`DEF-T13`) |
| Academic Management | `AcademicManagementDbContext` | `EducationManagement.Modules.AcademicManagement/Infrastructure` | 0 | Deferred (`DEF-T13`) |
| Scheduling | `SchedulingDbContext` | `EducationManagement.Modules.Scheduling/Infrastructure` | 0 | Deferred (`DEF-T13`) |
| Attendance | `AttendanceDbContext` | `EducationManagement.Modules.Attendance/Infrastructure` | 0 | Deferred (`DEF-T13`) |
| Student Payments | `StudentPaymentsDbContext` | `EducationManagement.Modules.StudentPayments/Infrastructure` | 0 | Deferred (`DEF-T13`) |
| Platform Operations | `PlatformOperationsDbContext` | `EducationManagement.Modules.PlatformOperations/Infrastructure` | 0 | Deferred (`DEF-T13`) |

Rules:

1. Exactly one DbContext per module; no shared/application-wide DbContext.
2. A module's DbContext is registered by its own module registration method and is not resolvable through another module's contract.
3. No `DbSet` properties and no `IEntityTypeConfiguration` implementations exist this sprint.
4. No `Database.Migrate()`, `EnsureCreated()`, or implicit schema creation is called at startup.
5. The migrations-history table name per module is **not** chosen here; it is part of the `DEF-T13` resolution.
6. Connection configuration is supplied by the API composition root and never embedded in a module.

## 3. Future table ownership (reference only, not created)

The ownership map stays authoritative. These are the tables each module will own once business schema begins, recorded here only to keep the DbContext-to-module mapping unambiguous:

| Module | Future owned tables (ERD) |
| :--- | :--- |
| Identity & Access | `users`, `refresh_tokens`, `tenant_memberships`, `roles`, `permissions`, `role_permissions`, `membership_roles`, `membership_permissions`, `assistant_invitations`, `assistant_group_assignments`, `platform_admins` |
| Tenant Workspace | `tenants`, `tenant_sequences` |
| Academic Management | `subject_catalog`, `tenant_subjects`, `academic_years`, `students`, `student_guardians`, `groups`, `enrollments` |
| Scheduling | `group_schedules`, `sessions`, `session_time_changes` |
| Attendance | `student_qr_tokens`, `attendances`, `attendance_audit_logs` |
| Student Payments | `student_payment_statuses`, `student_payment_status_history` |
| Platform Operations | `plans`, `tenant_subscriptions`, `platform_payment_records`, `tenant_suspensions`, `support_access_grants`, `background_jobs`, `background_job_runs`, `idempotency_keys`, `audit_logs` |

## 4. Binding persistence conventions for future entities

These rules are established now and apply to the first entity added, per Constitution V and `ADR-005`. They are documented and configured, not exercised, in this sprint.

| Area | Rule |
| :--- | :--- |
| Keys | `uuid` primary keys, default `gen_random_uuid()` |
| Instants | `timestamptz`, `_at_utc` suffix |
| Date-only | `date` |
| Local schedule times | `time` |
| Strings | `text` or bounded `varchar(n)` |
| Platform money | `numeric(12,2)` only |
| Audit payloads | `jsonb`, redacted |
| Booleans | `boolean`, never `bit` |
| Naming | `snake_case`, plural tables, singular columns, enforced by the model naming convention |
| Constraints | Explicit `pk_`, `fk_`, `uq_`, `ck_`, `ix_` names |
| Enum-like values | `text` + named `CHECK` constraints with canonical PascalCase values |
| Partial uniqueness | Partial unique indexes |
| Date-range overlap | `btree_gist` exclusion constraints where applicable |
| Delete behavior | `RESTRICT` by default; `CASCADE` only for owned link/child tables, never across modules |
| Concurrency | PostgreSQL `xmin` mapped by EF Core |
| Forbidden | SQL Server types (`datetime2`, `uniqueidentifier`, `rowversion`, `nvarchar`, `bit`) and SQL Server-specific index syntax |

## 5. Validation rules in scope

| Rule | Where enforced | Failure behavior |
| :--- | :--- | :--- |
| A database connection string must be present and parseable | API startup configuration validation | Startup fails with a clear message that names the missing setting and contains no credential value |
| The connection string must target PostgreSQL | Npgsql configuration | Startup fails; no silent fallback provider |
| A configured port for the local database must be free | Compose/documented procedure | Documented troubleshooting; the API still starts and readiness reports unhealthy |
| Module DbContexts must be individually resolvable | DI registration | Container validation at startup/tests fails |
| No module may resolve another module's DbContext | Architecture test | Build/test failure with the offending type named |

## 6. State transitions

None. This sprint has no aggregate lifecycle, status field, or workflow. All product state machines (Student status, Enrollment lifecycle, attendance close, subscription/access/suspension states, payment status) remain unimplemented and governed by the Domain Model.

## 7. Explicit non-artifacts

- No tables, views, sequences, extensions, or functions are created.
- No seed data, including no plans, roles, permissions, or Tenant records.
- No EF Core model snapshot or migration folder content is generated.
- No schema-verification claim is made beyond "the schema contains zero application tables".
