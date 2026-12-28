# Module-to-Table Ownership Map

**Document:** Release 1 Module and Data Ownership Map  
**Version:** 1.0  
**Date:** 14 December 2026  
**Status:** Approved — Release 1 baseline  
**Companion to:** `docs/architecture/ARCHITECTURE.md`, `docs/product/ERD.md`

---

## 1. Purpose

This map makes module ownership explicit at the database level. It supports three rules:

1. Every table has exactly one owning module.
2. A module never reads or writes another module's tables through its own DbContext.
3. Cross-module relationships are either public contracts or documented database foreign keys that do not grant code-level access.

The map is also the input for migration ordering and architecture tests.

---

## 2. Modules and owned tables

| Module | Owned tables | Primary responsibility |
| :--- | :--- | :--- |
| **Identity & Access** | `users`, `refresh_tokens`, `tenant_memberships`, `roles`, `permissions`, `role_permissions`, `membership_roles`, `membership_permissions`, `assistant_invitations`, `assistant_group_assignments`, `platform_admins` | Authentication identity, memberships, roles/permissions, assistant invitations, platform-admin identity, and assignment-based authorization scoping. |
| **Tenant Workspace** | `tenants`, `tenant_sequences` | Tenant profile, access state, time zone, late-grace default, and Tenant-scoped sequence allocation. |
| **Academic Management** | `subject_catalog`, `tenant_subjects`, `academic_years`, `students`, `student_guardians`, `groups`, `enrollments` | Students, guardian contact, subjects, academic years, Groups, and Enrollment history. |
| **Scheduling** | `group_schedules`, `sessions`, `session_time_changes` | Recurring schedules, actual Sessions, generation, rescheduling, cancellation, and Session-time audit. |
| **Attendance** | `student_qr_tokens`, `attendances`, `attendance_audit_logs` | QR token lifecycle, attendance capture, makeup attendance, close/review, and attendance history. |
| **Student Payments** | `student_payment_statuses`, `student_payment_status_history` | `Paid`/`Unpaid` status tracking for Monthly and PerSession cycles. |
| **Platform Operations** | `plans`, `tenant_subscriptions`, `platform_payment_records`, `tenant_suspensions`, `support_access_grants`, `audit_logs`, `background_jobs`, `background_job_runs`, `idempotency_keys` | SaaS billing lifecycle, manual payment verification, Tenant access/suspension, support access, audit, background jobs, and API idempotency. |

`BuildingBlocks` owns no tables. It contains shared technical abstractions only.

---

## 3. Module responsibilities and public contracts

### 3.1 Identity & Access

Owns:

- User credentials, contact identifiers, and account status.
- Refresh-token families and revocation.
- TenantMembership lifecycle and one-active-membership enforcement.
- Roles, permissions, and membership overrides.
- Assistant invitations and redemption.
- PlatformAdmin identity and MFA requirement.
- AssistantGroupAssignment records.

Public contracts (examples):

- `IUserDirectory` — resolve a User by id; create/invite a User.
- `IMembershipDirectory` — resolve the active membership for a User; validate Tenant access.
- `IPermissionEvaluator` — evaluate effective permissions for a membership.
- `IAssignmentScope` — resolve assigned Group ids for an Attendance Assistant.
- `IPlatformAdminDirectory` — resolve active PlatformAdmin status.

Must not expose:

- Password hashes, refresh-token hashes, invitation hashes, or internal role entities.
- Its DbContext or entity models.

### 3.2 Tenant Workspace

Owns:

- Tenant profile, owner, time zone, default late-grace minutes.
- `TenantAccessState` (`Full`, `ReadOnly`, `Suspended`).
- Tenant-scoped sequence allocation.

Public contracts (examples):

- `ITenantDirectory` — resolve Tenant profile and access state.
- `ITenantAccessStateWriter` — set access state as part of an orchestrated workflow.
- `ITenantSequence` — allocate the next Tenant-scoped number.

### 3.3 Academic Management

Owns:

- Students and optional guardian records.
- Subject catalog references and Tenant subjects, including the primary subject.
- Academic years.
- Groups, Group status, PaymentCycle, and academic context.
- Enrollments and participation history.

Public contracts (examples):

- `IStudentDirectory` — resolve Student summary and status.
- `IGroupDirectory` — resolve Group summary, subject, academic year, and PaymentCycle.
- `IEnrollmentDirectory` — resolve the active/eligible Enrollment for a Student and Group.
- `IAcademicYearDirectory` — resolve the current/selected AcademicYear.

### 3.4 Scheduling

Owns:

- Group schedules and recurrence rules.
- Session generation, extra Sessions, rescheduling, cancellation.
- Session-time audit.

Public contracts (examples):

- `ISessionDirectory` — resolve Session summary, Group, planned times, and status.
- `ISessionLifecycle` — open/close/cancel/reschedule under the approved rules.
- `ISessionGeneration` — generate future Sessions idempotently.

### 3.5 Attendance

Owns:

- QR token lifecycle.
- Attendance records, including makeup attendance.
- Attendance close/review.
- Attendance audit history.

Public contracts (examples):

- `IAttendanceDirectory` — resolve attendance for a Session/Student.
- `IAttendanceCapture` — check in, override, and close attendance.
- `IQrTokenService` — issue/revoke/replace QR tokens.
- `IAttendanceEligibility` — validate Regular/Makeup eligibility through public contracts.

### 3.6 Student Payments

Owns:

- `StudentPaymentStatus` and history.
- Monthly and PerSession generation.
- Payment-status permissions and read-only behavior.

Public contracts (examples):

- `IStudentPaymentDirectory` — resolve statuses for a Student/Group/period/Session.
- `IStudentPaymentWriter` — change status with actor and reason.
- `IStudentPaymentGeneration` — idempotent generation for a month or Session.

### 3.7 Platform Operations

Owns:

- Plans and Tenant subscriptions.
- Manual platform payment records and verification.
- Tenant suspension records.
- Support access grants.
- Audit log.
- Background jobs and executions.
- API idempotency keys.

Public contracts (examples):

- `ISubscriptionDirectory` — resolve subscription status and dates.
- `ISubscriptionLifecycle` — activate/renew/extend/transition.
- `ISupportAccess` — validate an active grant for a Platform Admin and Tenant.
- `IAuditWriter` — append an audit event.
- `IBackgroundJobQueue` — enqueue and lease jobs.
- `IIdempotencyStore` — reserve/replay critical requests.

---

## 4. Cross-module foreign keys

Cross-module foreign keys are allowed only when they enforce a hard invariant. They are listed here and must not be added silently.

| Foreign key | From (module) | To (module) | Purpose |
| :--- | :--- | :--- | :--- |
| `tenants.owner_user_id` → `users.id` | Tenant Workspace | Identity & Access | One owner per Tenant. |
| `tenant_memberships.tenant_id` → `tenants.id` | Identity & Access | Tenant Workspace | Membership belongs to a Tenant. |
| `tenant_memberships.user_id` → `users.id` | Identity & Access | Identity & Access | Same-module. |
| `refresh_tokens.user_id` → `users.id` | Identity & Access | Identity & Access | Same-module. |
| `assistant_invitations.tenant_id` → `tenants.id` | Identity & Access | Tenant Workspace | Invitation is Tenant-scoped. |
| `assistant_invitations.created_by_membership_id` → `tenant_memberships.id` | Identity & Access | Identity & Access | Same-module. |
| `assistant_group_assignments.tenant_id` → `tenants.id` | Identity & Access | Tenant Workspace | Tenant-scoped assignment. |
| `assistant_group_assignments.tenant_membership_id` → `tenant_memberships.id` | Identity & Access | Identity & Access | Same-module. |
| `assistant_group_assignments.group_id` → `groups.id` | Identity & Access | Academic Management | Assignment targets a Group. |
| `assistant_group_assignments.assigned_by_membership_id` → `tenant_memberships.id` | Identity & Access | Identity & Access | Same-module. |
| `platform_admins.user_id` → `users.id` | Identity & Access | Identity & Access | Same-module. |
| `students.tenant_id` → `tenants.id` | Academic Management | Tenant Workspace | Tenant ownership. |
| `students.deactivated_by_membership_id` → `tenant_memberships.id` | Academic Management | Identity & Access | Deactivation actor. |
| `student_guardians.tenant_id` → `tenants.id` | Academic Management | Tenant Workspace | Tenant ownership. |
| `student_guardians.student_id` → `students.id` | Academic Management | Academic Management | Same-module. |
| `tenant_subjects.tenant_id` → `tenants.id` | Academic Management | Tenant Workspace | Tenant ownership. |
| `tenant_subjects.subject_catalog_id` → `subject_catalog.id` | Academic Management | Academic Management | Same-module. |
| `academic_years.tenant_id` → `tenants.id` | Academic Management | Tenant Workspace | Tenant ownership. |
| `groups.tenant_id` → `tenants.id` | Academic Management | Tenant Workspace | Tenant ownership. |
| `groups.academic_year_id` → `academic_years.id` | Academic Management | Academic Management | Same-module. |
| `groups.tenant_subject_id` → `tenant_subjects.id` | Academic Management | Academic Management | Same-module. |
| `enrollments.tenant_id` → `tenants.id` | Academic Management | Tenant Workspace | Tenant ownership. |
| `enrollments.student_id` → `students.id` | Academic Management | Academic Management | Same-module. |
| `enrollments.group_id` → `groups.id` | Academic Management | Academic Management | Same-module. |
| `enrollments.created_by_membership_id` → `tenant_memberships.id` | Academic Management | Identity & Access | Actor attribution. |
| `enrollments.ended_by_membership_id` → `tenant_memberships.id` | Academic Management | Identity & Access | Actor attribution. |
| `group_schedules.tenant_id` → `tenants.id` | Scheduling | Tenant Workspace | Tenant ownership. |
| `group_schedules.group_id` → `groups.id` | Scheduling | Academic Management | Schedule belongs to a Group. |
| `sessions.tenant_id` → `tenants.id` | Scheduling | Tenant Workspace | Tenant ownership. |
| `sessions.group_id` → `groups.id` | Scheduling | Academic Management | Session belongs to a Group. |
| `sessions.group_schedule_id` → `group_schedules.id` | Scheduling | Scheduling | Same-module. |
| `sessions.created_by_membership_id` → `tenant_memberships.id` | Scheduling | Identity & Access | Actor attribution. |
| `sessions.updated_by_membership_id` → `tenant_memberships.id` | Scheduling | Identity & Access | Actor attribution. |
| `session_time_changes.tenant_id` → `tenants.id` | Scheduling | Tenant Workspace | Tenant ownership. |
| `session_time_changes.session_id` → `sessions.id` | Scheduling | Scheduling | Same-module. |
| `session_time_changes.changed_by_membership_id` → `tenant_memberships.id` | Scheduling | Identity & Access | Actor attribution. |
| `student_qr_tokens.tenant_id` → `tenants.id` | Attendance | Tenant Workspace | Tenant ownership. |
| `student_qr_tokens.student_id` → `students.id` | Attendance | Academic Management | Token belongs to a Student. |
| `student_qr_tokens.created_by_membership_id` → `tenant_memberships.id` | Attendance | Identity & Access | Actor attribution. |
| `attendances.tenant_id` → `tenants.id` | Attendance | Tenant Workspace | Tenant ownership. |
| `attendances.session_id` → `sessions.id` | Attendance | Scheduling | Attendance belongs to a Session. |
| `attendances.student_id` → `students.id` | Attendance | Academic Management | Attendance belongs to a Student. |
| `attendances.enrollment_id` → `enrollments.id` | Attendance | Academic Management | Academic source. |
| `attendances.original_session_id` → `sessions.id` | Attendance | Scheduling | Optional missed Session. |
| `attendances.recorded_by_membership_id` → `tenant_memberships.id` | Attendance | Identity & Access | Actor attribution. |
| `attendances.updated_by_membership_id` → `tenant_memberships.id` | Attendance | Identity & Access | Actor attribution. |
| `attendance_audit_logs.tenant_id` → `tenants.id` | Attendance | Tenant Workspace | Tenant ownership. |
| `attendance_audit_logs.attendance_id` → `attendances.id` | Attendance | Attendance | Same-module. |
| `attendance_audit_logs.actor_membership_id` → `tenant_memberships.id` | Attendance | Identity & Access | Actor attribution. |
| `student_payment_statuses.tenant_id` → `tenants.id` | Student Payments | Tenant Workspace | Tenant ownership. |
| `student_payment_statuses.student_id` → `students.id` | Student Payments | Academic Management | Status belongs to a Student. |
| `student_payment_statuses.group_id` → `groups.id` | Student Payments | Academic Management | Status belongs to a Group. |
| `student_payment_statuses.session_id` → `sessions.id` | Student Payments | Scheduling | PerSession status. |
| `student_payment_statuses.created_by_membership_id` → `tenant_memberships.id` | Student Payments | Identity & Access | Actor attribution. |
| `student_payment_statuses.updated_by_membership_id` → `tenant_memberships.id` | Student Payments | Identity & Access | Actor attribution. |
| `student_payment_status_history.tenant_id` → `tenants.id` | Student Payments | Tenant Workspace | Tenant ownership. |
| `student_payment_status_history.student_payment_status_id` → `student_payment_statuses.id` | Student Payments | Student Payments | Same-module. |
| `student_payment_status_history.actor_membership_id` → `tenant_memberships.id` | Student Payments | Identity & Access | Actor attribution. |
| `tenant_subscriptions.tenant_id` → `tenants.id` | Platform Operations | Tenant Workspace | Subscription belongs to a Tenant. |
| `tenant_subscriptions.plan_id` → `plans.id` | Platform Operations | Platform Operations | Same-module. |
| `platform_payment_records.tenant_id` → `tenants.id` | Platform Operations | Tenant Workspace | Tenant ownership. |
| `platform_payment_records.tenant_subscription_id` → `tenant_subscriptions.id` | Platform Operations | Platform Operations | Same-module. |
| `platform_payment_records.verified_by_platform_admin_user_id` → `platform_admins.user_id` | Platform Operations | Identity & Access | Verification actor. |
| `tenant_suspensions.tenant_id` → `tenants.id` | Platform Operations | Tenant Workspace | Suspension belongs to a Tenant. |
| `tenant_suspensions.suspended_by_user_id` → `users.id` | Platform Operations | Identity & Access | Actor attribution. |
| `tenant_suspensions.lifted_by_user_id` → `users.id` | Platform Operations | Identity & Access | Actor attribution. |
| `support_access_grants.tenant_id` → `tenants.id` | Platform Operations | Tenant Workspace | Grant is Tenant-scoped. |
| `support_access_grants.granted_by_owner_user_id` → `users.id` | Platform Operations | Identity & Access | Owner consent. |
| `support_access_grants.granted_to_platform_admin_user_id` → `platform_admins.user_id` | Platform Operations | Identity & Access | Grantee. |
| `audit_logs.tenant_id` → `tenants.id` | Platform Operations | Tenant Workspace | Tenant attribution. |
| `audit_logs.actor_user_id` → `users.id` | Platform Operations | Identity & Access | Actor attribution. |
| `audit_logs.actor_membership_id` → `tenant_memberships.id` | Platform Operations | Identity & Access | Membership attribution. |
| `audit_logs.platform_admin_user_id` → `platform_admins.user_id` | Platform Operations | Identity & Access | Platform actor. |
| `background_jobs.tenant_id` → `tenants.id` | Platform Operations | Tenant Workspace | Optional Tenant context. |
| `background_job_runs.job_id` → `background_jobs.id` | Platform Operations | Platform Operations | Same-module. |
| `idempotency_keys.tenant_id` → `tenants.id` | Platform Operations | Tenant Workspace | Optional Tenant scope. |
| `idempotency_keys.user_id` → `users.id` | Platform Operations | Identity & Access | Actor scope. |

### 4.1 Cross-module FK policy

1. A cross-module FK is permitted only when it enforces a hard invariant that cannot be safely left to application code.
2. Every cross-module FK must be listed in section 4. Adding one requires an update to this map and an architecture review.
3. Cross-module FKs do not grant code-level access. A module must not add a navigation property or LINQ join across a module boundary.
4. Cross-module reads use public query contracts or dedicated read models. Cross-module writes use public contracts and, when immediate consistency is required, the transaction coordinator.
5. Delete behavior is `RESTRICT` by default. `CASCADE` is allowed only for owned link/child tables where the parent deletion is explicitly permitted by the domain. Never cascade across a module boundary.
6. Composite Tenant-aware foreign keys are required for Tenant-owned relationships where the referenced table exposes `(tenant_id, id)`.
7. A cross-module FK must not create a circular module dependency. If it would, use a contract and application validation instead.
8. Database foreign keys are not compile-time project references. A module does not reference the owning module's project, data context, or entities merely because a FK exists. The dependency graph in section 5 describes code-level references only.
9. The approved bidirectional `tenants.owner_user_id` → `users.id` and `tenant_memberships.tenant_id` → `tenants.id` FK pair is not a code cycle. It is resolved by staged migration order in section 6: Identity & Access creates `users` first, Tenant Workspace creates `tenants` next, and Identity & Access then adds `tenant_memberships`.

---

## 5. Module dependency graph

```text
Identity & Access  <──  Tenant Workspace
       ▲                     ▲
       │                     │
Academic Management ────────┘
       ▲
       │
   Scheduling
       ▲
       │
   Attendance ────► Student Payments
       ▲                 ▲
       └──── Platform Operations ────┘
```

Rules:

- Arrows show allowed compile-time references to public contracts, not table access.
- The graph is a code-dependency graph only. A database FK between two modules adds no edge here and does not authorize a project reference. The `tenants`/`tenant_memberships` FK pair is handled by staged migration order, not by a code cycle.
- `Platform Operations` may call contracts in any module; no module may call Platform Operations' internals.
- `Student Payments` may call Academic Management and Scheduling contracts; it must not query their tables.
- `Attendance` may call Academic Management and Scheduling contracts; it must not query their tables.
- No cycles. If a workflow appears to need a cycle, introduce an orchestrator in the API/application layer or a public contract owned by the callee.

---

## 6. Migration order

Because modules own their migrations and cross-module FKs exist, migrations must be applied in dependency order by the approved migration runner (§6.1).

| Order | Module | Tables introduced | Notes |
| :--- | :--- | :--- | :--- |
| 1 | Identity & Access | `users`, `refresh_tokens`, `permissions`, `roles`, `role_permissions` | Identity foundation. |
| 2 | Tenant Workspace | `tenants`, `tenant_sequences` | `tenants.owner_user_id` references `users`. |
| 3 | Identity & Access | `tenant_memberships`, `membership_roles`, `membership_permissions`, `platform_admins`, `assistant_invitations` | Memberships reference `tenants`. |
| 4 | Academic Management | `subject_catalog`, `tenant_subjects`, `academic_years`, `students`, `student_guardians`, `groups`, `enrollments` | References `tenants` and memberships. |
| 5 | Scheduling | `group_schedules`, `sessions`, `session_time_changes` | References Groups and memberships. |
| 6 | Identity & Access | `assistant_group_assignments` | References Groups; created after Academic Management. |
| 7 | Attendance | `student_qr_tokens`, `attendances`, `attendance_audit_logs` | References Sessions, Students, Enrollments, memberships. |
| 8 | Student Payments | `student_payment_statuses`, `student_payment_status_history` | References Groups, Sessions, Students, memberships. |
| 9 | Platform Operations | `plans`, `tenant_subscriptions`, `platform_payment_records`, `tenant_suspensions`, `support_access_grants`, `background_jobs`, `background_job_runs`, `idempotency_keys`, `audit_logs` | References Tenants, Users, PlatformAdmins. |

### 6.1 Migration orchestration requirements

The approved orchestration mechanism is a dedicated deployment-time migration runner (`DEF-T13` / `DEF-15`, approved 25 December 2026):

- Each module keeps its own migration history in the shared `public` schema.
- The runner applies each module's migrations in the order above. Within the Sprint 2 slice, the order is Identity & Access (`users`, `refresh_tokens`) → Tenant Workspace (`tenants`) → Identity & Access (`tenant_memberships`) → Platform Operations (`plans`, `tenant_subscriptions`, `audit_logs`).
- A shared PostgreSQL advisory lock serializes concurrent deployments.
- Migrations do not run on API startup, and runtime DDL is prohibited.
- A migration must fail visibly and stop the deployment; do not continue with a partial schema.
- Migrations must be repeatable in a clean environment and idempotent at the orchestration level.
- No module may edit another module's migration history.
- The single approved Release 1 `plans` row is provisioned through the approved migration/seed step once defined; no plan row or tier is invented here.

---

## 7. Read-model policy

Cross-module reporting must not join across module DbContexts.

Allowed:

- A module exposes a public query contract returning DTOs.
- A dedicated read model (database view, materialized view, or query service) owned by the consuming module.
- The read model is read-only and documented in this map.

Not allowed:

- A module's DbContext querying another module's tables.
- A module's entity having a navigation property to another module's entity.
- A reporting endpoint that bypasses Tenant scoping.

Read models must apply Tenant scoping and must not expose secrets or unnecessary PII.

---

## 8. Transaction coordinator use cases

The following workflows may require immediate consistency across modules and must use the approved coordinator when they do:

| Workflow | Participating modules | Why immediate consistency matters |
| :--- | :--- | :--- |
| Teacher signup | Identity & Access, Tenant Workspace, Platform Operations | User, Tenant, owner membership, and Trial subscription must exist together. |
| Assistant invitation redemption | Identity & Access, Tenant Workspace | User, membership, and invitation consumption must not partially apply. |
| Student deactivation | Academic Management, Attendance (read), Student Payments (read) | Student status and active Enrollments must change together; history remains. |
| Enrollment transfer | Academic Management | Old Enrollment end and new Enrollment creation must be atomic. |
| Attendance close | Scheduling, Attendance, Student Payments | Session close, attendance outcomes, and per-session payment generation must be consistent. |
| Subscription renewal | Platform Operations, Tenant Workspace | Subscription period and Tenant access state must change together. |
| Suspension/lift | Platform Operations, Tenant Workspace | Suspension record and access state must change together. |
| Support access grant | Platform Operations | Grant and audit event must be atomic. |

Workflows that do not require immediate consistency may use internal events, provided handlers are idempotent and failures are recoverable.

---

## 9. Architecture tests

The following tests must exist once scaffolding is created:

1. No module references another module's `Domain` or `Infrastructure` namespace.
2. No module references another module's `DbContext`.
3. No circular module references.
4. Every table in the ERD has exactly one owner in this map.
5. Every cross-module FK in the database appears in section 4.
6. Every public contract is in the owning module's `Contracts` namespace.
7. `BuildingBlocks` references no business module.

---

**End of Module Ownership Map**
