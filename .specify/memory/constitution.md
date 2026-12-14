<!--
Sync Impact Report
- Version: 1.0.0 (ratified)
- Previous version: 0.1.0 (draft, unratified)
- Change type: Ratification and full reconciliation with the Sprint 0 Decision Register
- Added principles: I–XIII (replacing draft principles I–VII)
- Added sections: Technology and Architecture Constraints; Product and Domain Invariants;
  Legal and Privacy Pre-Pilot Gates; Development Workflow and Quality Gates; Governance
- Supersedes: Draft Constitution 0.1.0
- Affected documents: PRD v2.0, Domain Model v2.0, ERD v2.0, Architecture v1.0,
  Decision Register v1.0, Module Ownership Map v1.0
- Follow-up: keep the Decision Register, Glossary, and Deferred/Legal Register current;
  do not process real children's data until the legal gates are evidenced.
-->

# Education Management Constitution

## Preamble

This constitution defines the engineering principles and quality gates for the
Education Management SaaS, Release 1 Core MVP.

It governs engineering practice. Product behavior is governed by the approved PRD,
Domain Model, and ERD. Technical implementation is governed by the approved
Architecture and the Decision Register. Where this constitution conflicts with an
approved business rule, the business rule prevails and the conflict must be escalated.

The repository baseline was ratified on 14 December 2026. The constitution is binding
for Release 1.

## Core Principles

### I. Tenant Isolation and Authorization (NON-NEGOTIABLE)

1. Every tenant-owned record MUST belong to exactly one Tenant.
2. Tenant context MUST be resolved from the authenticated User's single active
   `TenantMembership`. A client-supplied `TenantId` MUST NOT be trusted.
3. A User MUST have at most one active membership and MUST own at most one Tenant.
   Multi-tenant switching is not permitted in Release 1.
4. Every read, write, export, report, background job, read model, QR lookup, and
   support operation MUST enforce Tenant scoping.
5. Tenant isolation MUST be reinforced by database relationships where feasible,
   including composite tenant-aware foreign keys.
6. EF Core global query filters MAY provide defense in depth, but MUST NOT be the only
   isolation mechanism.
7. Authorization MUST be enforced server-side. Hiding UI controls is not authorization.
8. Effective permissions MUST be computed as role permissions + explicit grants -
   explicit denies. An explicit deny MUST win.
9. An Attendance Assistant MUST require both attendance permission and an active
   `AssistantGroupAssignment` for the target Group. Assignments scope access but MUST
   NOT grant permissions by themselves.
10. Platform Admin MUST be a separate platform-level principal/role with MFA and
    separate routes/policies. It MUST NOT be a TenantMembership role.
11. Support access MUST require an explicit, purpose-bound, time-limited
    `SupportAccessGrant` authorized by the Teacher and MUST be audited.
12. Cross-tenant access tests are mandatory for every new tenant-owned query, endpoint,
    export, job, and report.

### II. Approved Decisions and Document Precedence

1. The PRD governs product scope and requirements.
2. The Domain Model governs vocabulary, entities, and business invariants.
3. The ERD governs the logical data model within the approved product/domain.
4. The Architecture governs technical implementation within those constraints.
5. `docs/governance/DECISION-REGISTER.md` is the canonical index of approved and
   deferred decisions.
6. `docs/governance/GLOSSARY.md` is the naming authority for entities, statuses, and
   code/database/API values.
7. Agents MUST NOT silently resolve conflicting requirements.
8. Agents MUST NOT promote assumptions or deferred items to approved requirements.
9. A newer approved decision supersedes older text only after it is propagated to every
   affected source-of-truth document.
10. Unresolved conflicts MUST block implementation of the affected feature.
11. Changes to approved product or business rules MUST be proposed separately with
    rationale, impact, and affected artifacts.

### III. Modular Monolith and Clean Architecture

1. The system MUST remain a Modular Monolith for Release 1.
2. Clean Architecture layers MUST be folders inside each module project, not separate
   projects.
3. Domain MUST depend on nothing.
4. Application MUST depend only on its own Domain and approved shared abstractions.
5. Infrastructure MUST depend only on its own Application and Domain layers.
6. API MUST act as the composition root and depend on module public contracts.
7. A module MUST NOT reference another module's Domain or Infrastructure implementation.
8. A module MUST NOT access another module's DbContext.
9. A module MUST NOT query or modify another module's tables directly.
10. Modules MUST communicate through explicit public contracts and internal events.
11. No HTTP calls between modules. No circular module dependencies.
12. BuildingBlocks MUST contain only shared technical abstractions, never business logic.
13. Architecture tests MUST enforce these boundaries.

### IV. Module and Data Ownership

1. Every table MUST have exactly one owning module, recorded in
   `docs/architecture/MODULE-OWNERSHIP-MAP.md`.
2. Each module MUST own its persistence configuration and migrations.
3. Cross-module foreign keys MUST be permitted only when they enforce a hard invariant,
   MUST be documented in the ownership map, and MUST NOT grant code-level table access.
4. Cross-module reads MUST use public query contracts or dedicated read models.
5. Cross-module reporting MUST NOT join across module DbContexts.
6. Migrations MUST be applied in the dependency order defined in the ownership map.
7. A module MUST NOT edit another module's migration history.

### V. PostgreSQL and Migration Discipline

1. PostgreSQL 16+ with EF Core and the Npgsql provider is the approved database stack.
2. Primary keys MUST be `uuid`; instants MUST use `timestamptz`; date-only values MUST
   use `date`; local schedule times MUST use `time`.
3. Database naming MUST be `snake_case` with plural tables and singular columns.
4. Foreign keys, unique constraints, check constraints, and indexes MUST be explicit.
5. Enum-like values MUST use `text` + named `CHECK` constraints with canonical
   PascalCase values.
6. Partial unique indexes MUST be used for conditional uniqueness.
7. `btree_gist` exclusion constraints MUST be used for date-range overlap where
   applicable.
8. Deletes MUST be `RESTRICT` by default. `CASCADE` MUST be limited to owned
   link/child tables where the domain explicitly allows parent deletion, and MUST NOT
   cross a module boundary.
9. Optimistic concurrency MUST use PostgreSQL `xmin` mapped by EF Core on
   concurrency-sensitive aggregates.
10. SQL Server types (`datetime2`, `uniqueidentifier`, `rowversion`, `nvarchar`, `bit`)
    and SQL Server-specific index syntax MUST NOT be used.
11. Integration tests MUST run against real PostgreSQL, not only EF Core InMemory.
12. Migrations MUST fail visibly and MUST NOT leave a partially applied schema.

### VI. Data Integrity, Concurrency, and Idempotency

1. Critical business invariants MUST be enforced by database constraints where
   feasible, not only by application checks.
2. Attendance MUST have at most one current record per Student per Session.
3. Attendance uniqueness MUST be enforced at the database level and MUST handle
   concurrent devices safely.
4. Attendance close MUST be transactional, idempotent, and protected by a Session
   concurrency token. A second close MUST return a safe "already closed" result.
5. Unrecorded expected Students at close MUST be proposed as `Absent` and reviewed/
   confirmed by the operator.
6. Enrollment overlap in the same Group MUST be rejected at the database level.
7. Invitation redemption, StudentCode allocation, subscription renewal, payment-status
   upserts, and Session generation MUST have explicit concurrency/idempotency strategies.
8. History the domain requires—Enrollments, Sessions, attendance corrections, payment
   statuses, subscription changes, and audit records—MUST NOT be silently overwritten
   or deleted.
9. A Cancelled Session MUST NOT generate attendance or payment statuses.
10. Session-time edits MUST NOT automatically recalculate existing attendance.

### VII. Security, Authentication, and Secrets

1. Authentication MUST be cookie-based per AD-001: short-lived access token in memory;
   rotating refresh token in an `HttpOnly`, `Secure`, appropriately configured
   `SameSite` cookie.
2. Access tokens and refresh tokens MUST NOT be stored in `localStorage` or
   `sessionStorage`.
3. Refresh tokens MUST rotate on use. Reuse MUST invalidate the token family.
4. Refresh tokens MUST be revoked on logout, password change, account deactivation,
   assistant revocation, and Platform Admin revocation.
5. CSRF protection MUST be implemented for cookie-authenticated operations.
6. CORS MUST use an explicit, strict allow-list.
7. HTTPS MUST be used outside local development; cookies MUST be `Secure` outside local
   development.
8. Platform Admin MUST require MFA.
9. Passwords, access tokens, refresh tokens, cookies, invitation codes, QR secrets, and
   unnecessary PII MUST NOT appear in logs or audit payloads.
10. Sensitive tokens MUST be unpredictable and MUST support expiry and revocation.
    QR tokens MUST never be stored plaintext.
11. Rate limiting MUST be applied to registration, login, invitations, QR lookup, and
    other sensitive endpoints.
12. Secrets MUST be stored outside source control.

### VIII. Auditability, Privacy, and Data Minimization

1. Audit important operational, access, attendance, payment, subscription, suspension,
   and support events.
2. Audit records MUST capture actor, time, action, target, relevant redacted before/
   after values, and reason where required.
3. Audit records MUST be append-only. Application roles MUST have insert/select access,
   not update/delete, and a database trigger MUST prevent mutation.
4. Audit access MUST be authorized, Tenant-scoped where applicable, and must not expose
   secrets or unnecessary PII.
5. Data minimization MUST be applied to Students, guardians, analytics, logs, and
   support access. Do not collect data without an approved purpose.
6. Student and guardian data are children's personal data. The pre-pilot legal gates
   MUST be complete before processing real data.
7. Consent, retention, deletion, legal hold, DPIA, data residency, and breach-notification
   rules MUST NOT be invented by engineering. They require approved legal/product input.
8. Platform support access MUST remain purpose-bound, time-limited, Teacher-authorized,
   and audited.

### IX. API Contracts and Quality

1. Routes MUST be versioned and begin with `/api/v1`.
2. Request/response DTOs MUST be separate from Domain entities.
3. Validation MUST use FluentValidation and MUST run server-side.
4. Errors MUST use ProblemDetails with a stable error code.
5. Collection endpoints MUST support pagination/filtering/sorting with a maximum page
   size.
6. Critical POSTs MUST support idempotency keys.
7. OpenAPI documentation MUST be maintained.
8. Persistence entities MUST NOT be exposed directly through API responses.
9. JSON properties MUST be camelCase; dates MUST be ISO 8601; instants include an
   offset/`Z`.

### X. Testing and Verification

1. Tests are part of the feature, not optional follow-up work.
2. Unit, integration, architecture, security, tenant-isolation, concurrency, payment,
   background-job, and read-only/suspension tests MUST exist where applicable.
3. Persistence behavior MUST be tested against PostgreSQL, not only EF Core InMemory.
4. Critical attendance concurrency and close-race scenarios MUST have dedicated tests.
5. Subscription lifecycle, renewal anchors, and ReadOnly reconciliation MUST have
   deterministic tests.
6. Payment generation inclusion rules, duplicate rejection, history append, and
   permission enforcement MUST have dedicated tests.
7. Architecture tests MUST verify module boundaries, table ownership, and the
   cross-module FK list.
8. A feature is not complete until its acceptance criteria and quality gates pass.
9. Build, test, and migration commands MUST be documented once scaffolding exists.
10. Do not claim verification without running the relevant commands.

### XI. Code Quality and Review

1. Nullable reference types MUST be enabled.
2. Built-in .NET analyzers MUST be enabled; warnings MUST be treated as errors in CI.
3. `dotnet format` MUST be used for formatting/linting.
4. Async methods MUST use `Async` suffix and MUST NOT block on async work.
5. Public APIs and non-obvious domain logic MUST be documented.
6. Code review MUST verify constitution compliance, module boundaries, Tenant scoping,
   authorization, tests, and audit coverage.
7. Complexity MUST be justified. Simplicity is the default.
8. Angular code MUST follow feature-based folders, typed reactive forms, and the
   project's established style.

### XII. Observability and Operations

1. Structured logs MUST include correlation IDs and MUST NOT include secrets or
   unnecessary PII.
2. Health checks MUST cover critical dependencies.
3. Background jobs MUST record execution state, attempts, failures, and Tenant context.
4. Job health (pending count, oldest pending age, failure rate) MUST be observable.
5. Backup and restore procedures MUST be tested; RPO/RTO and retention are deferred
   operations/legal decisions.
6. Deployment MUST support Development, Staging, and Production configuration.
7. Kubernetes, microservices, external brokers, event sourcing, and mandatory Redis are
   out of scope for Release 1.

### XIII. Documentation, ADRs, and Governance

1. The Decision Register, Glossary, Deferred/Legal Register, Module Ownership Map, and
   ADRs MUST be kept current with approved changes.
2. Significant technical decisions MUST have an ADR with context, decision,
   consequences, alternatives, and affected modules.
3. A decision MUST be propagated to every affected source-of-truth document before it
   is treated as binding.
4. Unresolved conflicts MUST block the affected implementation.
5. The constitution MUST remain consistent with the PRD, Domain Model, ERD, and
   Architecture; inconsistencies MUST be reported, not silently fixed.
6. Amendments require explicit Product Owner approval, a version bump, and a sync
   impact report.

## Technology and Architecture Constraints

### Approved technical baseline

- Backend: ASP.NET Core / .NET.
- Frontend: Angular + TypeScript with standalone components.
- Database: PostgreSQL 16+ with EF Core and Npgsql.
- Application pattern: pragmatic CQRS with MediatR (licence tier verified before use).
- API style: REST with versioned routes beginning with `/api/v1`.
- Authentication: ASP.NET Core Identity with the approved cookie/token design.
- Validation: FluentValidation.
- Logging: Serilog.
- API errors: ProblemDetails.
- Tests: xUnit.
- Local environment: Docker Compose.
- CI: GitHub Actions.
- Architecture: Modular Monolith with Clean Architecture inside each module.

### Resolved architecture decisions

- **AD-001 Authentication/token lifecycle** — approved; see ADR-001.
- **AD-002 MediatR** — approved; verify licence tier before adding the package.
- **AD-003 Cross-module transactions** — approved; application-level coordinator with a
  shared PostgreSQL transaction; no distributed transactions or Outbox by default.
- **AD-004 Background jobs** — approved; hosted services with PostgreSQL-backed
  job/lease tables, idempotency, retries, and duplicate-execution prevention.
- **AD-005 PostgreSQL** — approved; see ADR-005.

### Release 1 exclusions

Unless separately approved, do not introduce:

- Microservices, separate databases per module, or external message brokers.
- Event sourcing, CQRS read replicas, Kubernetes, or mandatory Redis.
- Outbox pattern or distributed transactions.
- Student/parent portal, online learning, automated messaging, or offline sync.
- Student payment amounts, balances, installments, arrears, receipts, or accounting.
- Automated payment gateway.
- Multi-tenant switching or multiple active memberships.
- `Cancelled` subscription status or Support Operator role.
- `ConsentRecord` technical model before legal review.

## Product and Domain Invariants

### Tenancy and identity

- A Tenant is one teacher's workspace and data-isolation boundary.
- One Tenant owner in Release 1. A User owns at most one Tenant.
- A User has at most one active `TenantMembership`. No multi-tenant switching.
- Assistants belong to one Tenant. Attendance Assistants are scoped by effective-dated
  `AssistantGroupAssignment` records.
- Assistant invitations are single-use, 24-hour, phone-bound, rate-limited, and stored
  as a hash. A Teacher account cannot redeem an invitation.
- Revocation removes access immediately while preserving historical audit attribution.

### Students and enrollments

- Student name is required; registration date, guardian contact, stage/grade, phone,
  and notes are optional. If registration date is omitted, use the creation date.
- `StudentCode` is unique within the Tenant, stable, and never reused.
- Student status is `Active`/`Inactive`; there is no Student `Archived`.
- A Student may exist without a current Enrollment.
- Each Group participation is a separate Enrollment.
- Transfers end the old Enrollment and create a new one.
- Multiple active Enrollments in different Groups are allowed; overlap in the same
  Group is rejected.
- Deactivation is explicit: mark `Inactive`, end active Enrollments at the effective
  date, preserve history, and record actor/date/reason. Reactivation does not reopen
  old Enrollments.
- Hard deletion is restricted to records with no operational/history records. Audit
  history is retained by value and does not block a permitted hard delete.

### Academic structure

- `AcademicYear` is Tenant-scoped. Each Group belongs to exactly one AcademicYear.
- Students persist across academic years; historical Groups are archived, not deleted.
- A Tenant has one primary `TenantSubject` by default; at most one is enforced by a
  partial unique index, and Tenant setup must create one.
- Each Group references exactly one `TenantSubject`.
- A Group's subject or AcademicYear may change only before any Enrollment or Session.
- Group types: `Main`, `Review`, `Makeup`. Status: `Draft`, `Active`, `Paused`, `Archived`.
- A Group may be `Draft` without a schedule; recurring generation requires a valid schedule.
- Group name is optional. Capacity is advisory.
- `PaymentCycle` is required: `Monthly` or `PerSession`; no `None`. It may change only
  before any payment status exists.

### Scheduling and sessions

- `GroupSchedule` is recurring intent; `Session` is one occurrence.
- Schedule changes affect future generation only.
- Session lifecycle: `Scheduled` → `OpenAttendance` → `Closed`, or `Scheduled` →
  `Cancelled`. Cancellation/rescheduling is allowed only while `Scheduled`.
- `StartsAtUtc`/`EndsAtUtc` are planned times; `AttendanceOpenedAtUtc` is actual open
  time. Late is calculated from planned start + grace.
- Tenant `DefaultLateGraceMinutes`; Group `LateGraceMinutesOverride` takes precedence.
- Session-time edits record before/after, actor, timestamp, and reason; attendance is
  not recalculated automatically.
- Closing attendance is idempotent and concurrency-protected.
- Cancelled Sessions are preserved and excluded from held-session reporting and
  payment-status generation.
- Do not add `ActualStartedAtUtc` without a concrete product requirement.

### Attendance and QR

- Attendance statuses: `Present`, `Late`, `Absent`, `Excused`.
- One current Attendance record per Student per Session.
- QR is valid only while attendance is open.
- QR displays student identity before confirmation.
- QR tokens are random, revocable, replaceable, and never stored plaintext. Hash-only
  vs encrypted/reprint is deferred to security design.
- Closing attendance requires review of unchecked expected students before creating
  `Absent`.
- Post-close edits require authorization, audit history, and a reason.
- Makeup attendance requires the same Tenant and same Subject; the original Enrollment
  remains the academic source; `AttendanceType` is `Regular`/`Makeup`.
- Makeup records are created by check-in and are `Present`/`Late` in Release 1.

### Student payments

- Release 1 tracks `Paid`/`Unpaid` only.
- No amounts, balances, installments, arrears, receipts, accounting, expenses, or profit/loss.
- Group-level `PaymentCycle`: `Monthly` or `PerSession`; no `None`.
- Monthly: one status per Student + Group + calendar month; include overlapping
  Enrollments; default `Unpaid`; no prorating.
- PerSession: one status per Student + Group + Session; generate when attendance opens;
  Cancelled Sessions generate none; default `Unpaid`.
- Status history is append-only and records previous/new status, actor membership,
  timestamp, and optional reason.
- Owner manages payment statuses; assistants require `student_payments.manage`;
  Attendance Assistant has no access by default.
- Read-only accounts may view/export but not modify.
- Payment status must not gate attendance or academic access.
- Cross-group makeup payment rules are outside Release 1.

### Platform subscription, access, and suspension

- Subscription lifecycle: `Trial` → `Active` → `GracePeriod` → `ReadOnly`. No `Cancelled`.
- Tenant access state: `Full`, `ReadOnly`, `Suspended`. Precedence: `Suspended` >
  `ReadOnly` > `Full`.
- Suspension records: `Admin`, `OwnerPause`. Separate from billing and access state.
- 14-day trial from account creation.
- 7-day grace after expiration.
- ReadOnly allowed: login, dashboard, view/export, view reports, view payment statuses,
  view subscription/payment history, renew, contact support. Blocked operations are
  defined in SUB-11 and must be enforced server-side.
- Renewal during Active extends current expiry; during GracePeriod extends from the
  existing expiry; after ReadOnly starts from payment verification date.
- Automatic Session and payment-status generation pause during ReadOnly and reconcile
  only current/future periods after renewal, without duplicates.
- Manual payment proof and admin verification; no gateway in Release 1.
- Release 1 default: a suspended Tenant is denied login for all Tenant members; data is
  retained; only Platform Admin can lift an `Admin` suspension.

### Audit and privacy

- Audit important operational, access, attendance, payment, subscription, and support
  events.
- Audit records capture actor, time, action, target, and relevant redacted before/after
  values.
- Secrets and unnecessary PII must not be logged.
- Audit records are append-only and access-controlled.
- Audit retention, legal deletion, DPIA, consent, data residency, and children's-data
  safeguards are mandatory pre-pilot legal gates. Engineering must not invent them.

## Legal and Privacy Pre-Pilot Gates

The following are gates, not engineering preferences. Do not process real children's
personal data until they are completed and approved:

- Egyptian legal review of controller/processor roles.
- Children's-data protection and parental/guardian consent policy.
- DPIA or equivalent privacy risk assessment.
- Retention and deletion policy.
- Data residency and hosting-region decision.
- Privacy notice and terms of service.
- Data-subject request procedure.
- Breach notification and incident-response procedure.
- Vendor/data-processor agreements.
- Consent/evidence model for any future `ConsentRecord`.
- Children's-data safeguards in support access.
- Backup retention and legal hold.

Until these gates are complete: do not onboard real Students/guardians, do not import
real student lists, do not issue real QR cards, use synthetic/anonymized data for demos
and testing, and do not claim legal compliance in product copy.

Canonical gate IDs and evidence requirements are in
`docs/governance/DEFERRED-AND-LEGAL.md` (`LEGAL-01`–`LEGAL-12`).

## Development Workflow and Quality Gates

### Workflow

1. Read the relevant product, domain, data, governance, and architecture documents.
2. Confirm the feature is in approved Release 1 scope and not blocked by a deferred item.
3. Write or update the specification and acceptance criteria.
4. Produce a plan that respects module boundaries and approved decisions.
5. Break work into small, verifiable tasks.
6. Implement with tests.
7. Verify build, tests, migrations, security checks, and Tenant isolation.
8. Update documentation, ADRs, and the Decision Register as required.

### Mandatory quality gates

- The solution builds.
- Unit tests pass.
- Integration tests pass against PostgreSQL.
- Architecture tests pass.
- Tenant-isolation tests pass for new tenant-owned paths.
- Attendance concurrency/close tests pass for attendance changes.
- Payment generation and permission tests pass for payment changes.
- Background-job idempotency tests pass for job changes.
- Authorization is enforced server-side, including ReadOnly and suspension.
- Audit events are emitted for sensitive operations and are append-only.
- No secrets, tokens, QR plaintext, or unnecessary PII are logged.
- API contracts and error responses are documented.
- Migrations are reviewed and applied in the approved order.
- Arabic/RTL and timezone/currency behavior are considered for user-facing work.
- No unresolved blocker or legal gate is bypassed.

## Governance

1. This constitution governs engineering practice. Approved product documents govern
   product behavior.
2. All reviews and pull requests MUST verify compliance with this constitution.
3. Amendments require explicit Product Owner approval, a version bump, and a sync
   impact report.
4. Significant technical changes require an ADR with rationale, impact, alternatives,
   and affected modules.
5. Unresolved conflicts MUST block the affected implementation.
6. Complexity must be justified. Simplicity is the default.
7. The constitution must remain consistent with the PRD, Domain Model, ERD, Decision
   Register, and Architecture; inconsistencies must be reported, not silently fixed.

**Version**: 1.0.0 | **Ratified**: 2026-12-14 | **Last Amended**: 2026-12-14
