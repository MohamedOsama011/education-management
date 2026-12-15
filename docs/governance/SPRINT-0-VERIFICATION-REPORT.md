# Sprint 0 Verification Report

**Document:** Sprint 0 Documentation Reconciliation Verification Report  
**Date:** 14 December 2026  
**Status:** Final — Release 1 documentation baseline complete  
**Baseline:** PRD v2.0, Domain Model v2.0, ERD v2.0, Architecture v1.0, Constitution v1.0.0 (ratified)

---

## 1. Outcome

Sprint 0 is complete. The PRD, Domain Model, ERD, Architecture, Decision Register, Glossary, Deferred/Legal Register, Module-to-Table Ownership Map, Architecture Decision Records, AGENTS.md, and Constitution now describe one consistent Release 1 baseline.

No application code, migrations, solution/package manifests, or scaffolding were created. `backend/` and `frontend/` remain empty. Sprint 1 was not started.

Git is initialized on branch `main` tracking `origin/main`; the reconciled baseline is committed as `first commit`.

After Sprint 0, GitHub Spec Kit 1.5.0 was initialized for OpenCode as development tooling. That added `.specify/` templates, scripts, integration metadata, and the bundled SDD workflow plus `.opencode/commands/speckit.*.md`; it did not change the approved Release 1 baseline, application scope, or the empty `backend/`/`frontend/` state.

---

## 2. Files created or changed

### 2.1 Created

| File | Important content |
| :--- | :--- |
| `docs/governance/DECISION-REGISTER.md` | Canonical approved decisions (`SCOPE-01..08`, `PAY-01..06`, `ACA-01..04`, `ATT-01..06`, `MEM-01..03`, `SUB-01..05`, `ADM-01..04`, `DATA-01..06`, `ARCH-01..10`), deferred decisions `DEF-01..24`, and cross-reference to `D-138..D-153`. |
| `docs/governance/GLOSSARY.md` | Canonical entity names, status values, deprecated terminology, and naming conventions. |
| `docs/governance/DEFERRED-AND-LEGAL.md` | Deferred features `DEF-F01..F20`, unresolved technical/product items `DEF-T01..T25`, mandatory pre-pilot legal gates `LEGAL-01..12`, pilot guardrail, and Release 1 included/excluded boundary. |
| `docs/architecture/MODULE-OWNERSHIP-MAP.md` | Seven modules, ownership of all 37 ERD tables, cross-module FK list and policy, dependency graph, migration order, transaction-coordinator use cases, and architecture-test expectations. |
| `docs/architecture/decisions/ADR-001-authentication-token-strategy.md` | Approved cookie-based SPA authentication, in-memory access token, rotating refresh-token cookie, CSRF/CORS, revocation, and MFA for Platform Admin. |
| `docs/architecture/decisions/ADR-002-mediatr.md` | Approved MediatR use in Release 1 with licence-tier verification before adding the package and prohibition on committing licence keys. |
| `docs/architecture/decisions/ADR-003-cross-module-transactions.md` | Approved module ownership, public contracts, and application-level transaction coordinator using a shared PostgreSQL connection/transaction and EF Core `UseTransaction`. |
| `docs/architecture/decisions/ADR-004-background-jobs.md` | Approved ASP.NET Core Hosted Services with PostgreSQL job/lease tables, idempotency, retries/backoff, explicit Tenant context, and duplicate-execution prevention. |
| `docs/architecture/decisions/ADR-005-postgresql-database.md` | Approved PostgreSQL 16+ / Npgsql baseline and conventions. |
| `README.md` | Repository overview, reading order, precedence, layout, build/test status, legal guardrail, and Release 1 boundaries. |
| `.gitignore` | OS/editor, .NET, Node/Angular, secrets, logs, and local database ignores. |
| `.gitattributes` | Line-ending normalization and binary asset rules. |
| `docs/governance/SPRINT-0-VERIFICATION-REPORT.md` | This report. |

### 2.2 Changed or rewritten

| File | Important changes |
| :--- | :--- |
| `docs/product/PRD.md` | Reconciled as PRD v2.0 approved baseline: scope, roles, journeys, functional requirements, business rules, conceptual data model/constraints, NFRs, acceptance criteria, open points mapped to deferred IDs, and appendices. Includes status-only student payments, AcademicYear, makeup attendance, assistant assignments, subscription/read-only matrix, suspension separation, and pre-pilot legal guardrail. |
| `docs/product/DOMAIN-MODEL.md` | Reconciled as Domain Model v2.0: canonical glossary, relationships, business rules, lifecycles, roles/tenant boundaries, payment rules, read-only behavior, audit/security, `D-138..D-153`, open design questions with dispositions, and ERD alignment checklist. Removed `SubscriptionEvent` as a separate Release 1 table; lifecycle changes use `AuditLog`. |
| `docs/product/ERD.md` | Rewritten as ERD v2.0 PostgreSQL logical design. Removed SQL Server types. Defines 37 tables, PostgreSQL conventions, tenant-aware composite keys and FKs, indexes, check constraints, partial unique indexes, `btree_gist` exclusion constraints, append-only audit trigger, payment status/history rules, makeup attendance, assistant assignments, platform admin, suspensions, background jobs, and idempotency keys. `ConsentRecord` is documented as deferred, not a Release 1 table. |
| `docs/architecture/ARCHITECTURE.md` | Reconciled as Architecture v1.0 approved baseline: modular-monolith structure under `backend/`, module boundaries, Clean Architecture layers, dependency rules, AD-001..AD-005 resolved with ADR links, PostgreSQL conventions, migration ownership, tenant isolation, API conventions, auth/CSRF/CORS/MFA, background jobs, testing including real PostgreSQL, audit/privacy, and governance. |
| `AGENTS.md` | Updated repository state, reading order, precedence/conflict rules, current blockers, non-obvious invariants, document map, working rules, and build/test status. |
| `.specify/memory/constitution.md` | Ratified Version 1.0.0 with Principles I–XIII, technical baseline, product/domain invariants, legal pre-pilot gates, workflow, mandatory quality gates, and governance. |

### 2.3 Final verification fixes

- Recorded missing actor attribution for automatically generated Sessions and Monthly payment statuses as `DEF-24` / `DEF-T25`; did not assume the Tenant Owner is the creator. Added notes to the affected ERD tables and domain open questions.
- Added the explicit composite tenant-aware FK table to ERD §2.5 and aligned the Module Ownership Map, including `students.deactivated_by_membership_id`.
- Corrected the `ck_platform_admins_mfa` check constraint wording to a valid boolean check.
- Standardized the primary-subject rule across documents: one primary subject by default, at most one enforced by the partial unique index, and Tenant setup creates one.
- Qualified QR reprint behavior as dependent on the approved storage strategy (`DEF-02`).
- Qualified backup retention/RPO/RTO as pending the legal/operations gate (`LEGAL-12`, `DEF-13`).
- Corrected stale `Read-only` code-value wording to `ReadOnly`; corrected PRD/Architecture directory layout to `backend/` and `frontend/`.

---

## 3. Final approved decisions

### 3.1 Scope and product boundaries

- Release 1 includes students, optional guardian contact, subjects, AcademicYear, groups, enrollments, group schedules, sessions, QR/manual attendance, same-Tenant/same-Subject makeup attendance, AssistantGroupAssignment, status-only student payment tracking, subscriptions/read-only access, and Platform Admin support access.
- Students are `Active`/`Inactive`; there is no Student `Archived` status. Groups retain `Draft`/`Active`/`Paused`/`Archived`.
- There is no `Cancelled` subscription status. Support Operator is outside Release 1.
- `PaymentCycle` is `Monthly` or `PerSession`; there is no `None` and no implicit default.
- Cross-group makeup payment rules, payment amounts/balances/installments/arrears/receipts/accounting, student/parent portals, online learning, automated payment gateway, automated messaging, offline sync, branches, and multi-tenant switching are outside Release 1.

### 3.2 Student payment tracking

- `Paid`/`Unpaid` status only; status is per Student + Group + calendar month (`Monthly`) or per Student + Group + Session (`PerSession`).
- Monthly: include students whose Enrollment overlaps the month; default `Unpaid`; no prorating; transfer preserves old group history and creates the new group status; rejoin in the same month reuses the existing status.
- PerSession: generate when attendance opens for expected students; Cancelled Sessions generate no statuses; default `Unpaid`.
- `StudentPaymentStatusHistory` records previous status, new status, actor `TenantMembership`, timestamp, and optional reason.
- Owner manages payment statuses; assistants require explicit `student_payments.manage`; Attendance Assistant has no payment access by default; ReadOnly accounts can view/export but not modify.
- Payment status never gates attendance, academic access, reports, or promotion.
- Automatic payment-status generation pauses during ReadOnly and reconciles only current/future periods after renewal.

### 3.3 Academic structure and students

- `AcademicYear` is Tenant-scoped; each Group belongs to one AcademicYear; students persist across years; historical Groups are archived, not deleted.
- A Group's subject and AcademicYear may change only before any Enrollment or Session exists; `PaymentCycle` may change only before any payment status exists.
- At most one current AcademicYear per Tenant; at most one active Enrollment overlap per Student/Group is prevented by a PostgreSQL exclusion constraint.
- A Group may exist as `Draft` without a schedule; recurring Session generation requires a valid schedule. Group name is optional.
- Student registration date is product-optional and defaults to creation date. Guardian information is optional, with optional name/phone and no guardian login.
- One primary subject per Tenant by default; `TenantSubject.IsPrimary` and a partial unique index enforce at most one; Tenant setup creates the primary subject.
- `StudentCode` is Tenant-unique, stable, and never reused.
- Student deactivation is explicit: mark `Inactive`, end active Enrollments at the effective date, preserve history, and record actor/date/reason. Reactivation does not reopen old Enrollments.
- Hard deletion of a Student is allowed only when no Enrollments, Attendance, payment statuses, or QR token history exist; audit history is retained by value and does not block a permitted hard delete.

### 3.4 Scheduling, sessions, and attendance

- `StartsAtUtc`/`EndsAtUtc` are planned times; `AttendanceOpenedAtUtc` is actual open time; late calculation uses planned start plus applicable grace (`Tenant.DefaultLateGraceMinutes`, overridden by `Group.LateGraceMinutesOverride`); manual override is auditable; existing attendance is not recalculated when Session times change.
- Session lifecycle is `Scheduled` → `OpenAttendance` → `Closed`, or `Scheduled` → `Cancelled`.
- Cancellation and rescheduling are allowed only while `Scheduled`; after attendance opens, time changes are audited and must not silently rewrite attendance history.
- Closing attendance is transactional, idempotent, and concurrency-protected; unrecorded expected students are proposed `Absent` and reviewed/confirmed; post-close edits require audit and reason.
- Session-time edits record before/after start and end, actor, timestamp, and reason.
- Makeup attendance requires the same Tenant and same Subject; references the original Enrollment and host Session; `AttendanceType` is `Regular`/`Makeup`; optional `OriginalSessionId` must belong to the original Enrollment's Group.
- Regular attendance requires the Enrollment's Group to match the Session's Group. Makeup records in Release 1 are created by check-in and are `Present`/`Late` only; there is no expected-makeup booking model.
- `ActualStartedAtUtc` is not added without a concrete product requirement.

### 3.5 Membership, authentication, and platform administration

- One active `TenantMembership` per User; at most one owned Tenant per User; an Assistant belongs to one Teacher/Tenant; no multi-tenant switching; historical memberships may be retained.
- Tenant context is resolved from the authenticated User's single active membership; client-supplied `TenantId` is never trusted.
- Assistant invitations are single-use, phone-bound, 24-hour, rate-limited, hash-stored, and cannot be redeemed by Teachers or used to create/own a Tenant.
- Authentication (AD-001): cookie-based Angular SPA + ASP.NET Core API; short-lived access token in memory; rotating refresh token in `HttpOnly`, `Secure`, appropriately configured `SameSite` cookie; never in `localStorage`/`sessionStorage`; CSRF protection; strict CORS; HTTPS outside local dev; revocation on logout/password change/account or assistant revocation; assistant revocation effective immediately with cache maximum 60 seconds and invalidation.
- Platform Admin is a separate platform-level principal/role in the same identity store, never a Tenant role, with separate routes/policies, required MFA, and support access that is purpose-bound, time-limited, explicitly authorized by the Teacher, and audited.
- AssistantGroupAssignment has effective dates and assigning membership; it scopes access but does not grant permissions; assignments never override Tenant isolation; Teacher controls assignments.

### 3.6 Subscriptions, access state, and suspension

- Three separate dimensions: subscription/billing lifecycle (`Trial`, `Active`, `GracePeriod`, `ReadOnly`), Tenant access state (`Full`, `ReadOnly`, `Suspended`), and suspension records (`Admin`, `OwnerPause`).
- Effective access precedence: `Suspended` > `ReadOnly` > `Full`.
- After the 7-day `GracePeriod`, the Tenant enters `ReadOnly`. Allowed: login, dashboard, view students/groups/sessions/attendance history, view reports, export data, view student payment statuses, view subscription/platform payment history, renew, contact support. Operational writes listed in `SUB-02` are blocked. Assistants inherit restrictions within their permissions.
- Automatic Session and payment-status generation pause during ReadOnly and reconcile only current/future periods after renewal without duplicates or backfilling.
- During Grace, early renewal extends from existing expiry; after ReadOnly, a new period starts from payment verification date; only `Verified` platform payments activate/extend.
- Founding-customer target is 15 customers with 99 EGP/month preserved while continuously subscribed.
- A suspended Tenant is denied login for all Tenant members; data is retained; only Platform Admin lifts an `Admin` suspension. `OwnerPause` blocks login and requires support reactivation after ownership verification. Per-reason suspension restrictions are deferred.

### 3.7 Data, security, audit, and architecture

- PostgreSQL 16+ with EF Core/Npgsql; UUID primary keys; `timestamptz` for instants; `date` for date-only; `time` for local schedule times; `numeric(12,2)` for platform money; `jsonb` for audit payloads; `boolean`; `snake_case`; explicit FKs/indexes/constraints; `RESTRICT` deletes by default; `text` + named `CHECK` constraints; `btree_gist` exclusion constraints; optimistic concurrency through PostgreSQL `xmin` mapped by EF Core.
- No SQL Server types or assumptions.
- Audit records are append-only; application roles insert/select only; a database trigger prevents update/delete; access is authorized and Tenant-scoped; before/after payloads are redacted; secrets and unnecessary PII are never stored.
- QR tokens are random, revocable, and never stored plaintext; hash-only versus encrypted/reprint storage remains deferred (`DEF-02`).
- Tenant time zone defaults to `Africa/Cairo`; `time_zone_id` is retained for future configurability; no per-Tenant timezone UI in Release 1.
- AD-002: MediatR is approved for Release 1; verify the applicable licence tier before adding and never commit licence keys.
- AD-003: invariants/transactions stay inside the owning module; no direct access to another module's DbContext/tables; public contracts; cross-module reads via public query contracts/read models; for necessary immediate consistency, an application-level transaction coordinator with a shared PostgreSQL connection/transaction and EF Core `UseTransaction`; no distributed transactions, brokers, or Outbox by default.
- AD-004: ASP.NET Core Hosted Services with PostgreSQL-backed job/lease tables (`FOR UPDATE SKIP LOCKED`), idempotent jobs, retries/backoff, execution state/failure recording, duplicate-execution prevention, explicit Tenant context; no Hangfire/Quartz without justification.
- Release 1 excludes microservices, external brokers, event sourcing, Kubernetes, and mandatory Redis.
- Clean Architecture dependency directions, module ownership rules, API conventions, testing requirements, observability, privacy, and quality gates are enforced by the ratified Constitution.

---

## 4. Remaining deferred and legal blockers

The full lists are in `docs/governance/DEFERRED-AND-LEGAL.md` and `docs/governance/DECISION-REGISTER.md`.

### 4.1 Mandatory pre-pilot legal gates

`LEGAL-01` through `LEGAL-12` must be completed and evidenced before any real-data pilot. Until then, do not onboard real children/guardians, import real student lists, or issue real QR cards; use synthetic or anonymized data. The gates cover controller/processor review, children's-data consent policy, DPIA, retention/deletion, data residency/hosting, privacy notice/terms, data-subject requests, breach notification, vendor agreements, consent evidence model, support-access safeguards, and backup retention/legal hold.

### 4.2 Feature and technical blockers

| Area | Reference | Gate |
| :--- | :--- | :--- |
| `ConsentRecord` technical model and consent workflow | `DEF-01` / `DEF-F01` / `LEGAL-02`, `LEGAL-10` | Egyptian legal/privacy review |
| QR token hash-only vs encrypted/reprint strategy | `DEF-02` / `DEF-T01` | Security design, before QR implementation |
| Retention, deletion, DPIA, data residency, children's-data safeguards | `DEF-04` / `DATA-05` / `LEGAL-04`, `LEGAL-05` | Legal/privacy review |
| Per-reason suspension feature-restriction matrix | `DEF-03` / `DEF-T02` | Product/security decision |
| Schedule conflict rules | `DEF-05` / `DEF-T03` | Scheduling UX/design |
| Session generation horizon, holidays, DST reconciliation | `DEF-06` / `DEF-T04` | Technical design |
| Actor attribution for automatically generated Sessions and Monthly payment statuses | `DEF-24` / `DEF-T25` | Must be resolved before automatic generation implementation; affected ERD actor columns are currently `NOT NULL` |
| Migration orchestration across module-owned migrations | `DEF-15` / `DEF-T13` | Sprint 1 technical design; before applying module migrations |
| StudentCode allocation details | `DEF-23` / `DEF-T20` | Sprint 1/2; `tenant_sequences` is present in the logical ERD as the proposed allocator, final mechanism/format to be confirmed |
| Email/phone normalization and uniqueness policy | `DEF-07` / `DEF-T05` | Before registration/login implementation |
| Manual account-recovery SOP | `DEF-08` / `DEF-T06` | Before public registration |
| Reporting read models and cross-module query strategy | `DEF-09` / `DEF-T07` | Before reporting implementation |
| Numerical performance/availability targets | `DEF-10` / `DEF-T08` | Hosting/load validation |
| 1,000-student operational cap counting rules | `DEF-11` / `DEF-T09` | Commercial/product validation |
| Tax, currency, and founding-customer terms | `DEF-12` / `DEF-T10` | Commercial/legal |
| Backup RPO/RTO and restore-drill schedule | `DEF-13` / `DEF-T11` | Operations; `LEGAL-12` |
| Observability targets and alert thresholds | `DEF-14` / `DEF-T12` | Operations design |
| PWA/service-worker/offline-indicator details | `DEF-16` / `DEF-T14` | Frontend design |
| Arabic/RTL implementation and font/localization details | `DEF-17` / `DEF-T15` | Frontend design |
| Cross-group makeup payment rules | `DEF-18` / `DEF-F03` | Product decision; outside Release 1 |
| Platform support-access UX and evidence capture | `DEF-19` / `DEF-T16` | Security/UX design |
| Audit retention duration and legal-hold rules | `DEF-20` / `DEF-T17` | Legal/privacy review |
| Subject-catalog maintenance and alias policy | `DEF-21` / `DEF-T18` | Product/admin design |
| Enrollment overlap/backdating validation details | `DEF-22` / `DEF-T19` | ERD/technical design |
| Tenant timezone UI | `DEF-T21` | Post-MVP unless approved |
| Idempotency-key retention/storage details | `DEF-T22` | Sprint 1 |
| Rate-limiting store for multi-instance deployment | `DEF-T23` | Before scaling out |
| Platform Admin MFA recovery procedure | `DEF-T24` | Security/operations; before production launch |

Other deferred features (`DEF-F02..F20`) remain outside Release 1 unless a new explicit decision changes scope.

---

## 5. Unresolved contradictions

No known contradiction between approved decisions remains in the baseline after reconciliation. The final pass closed the previously identified gaps:

- Actor attribution for automatic generation is recorded as a deferred blocker (`DEF-24` / `DEF-T25`) rather than assumed.
- The primary-subject rule is now consistently stated as one primary by default and at most one enforced; Tenant setup creates it.
- The Platform Admin MFA constraint is a valid PostgreSQL check.
- Composite tenant-aware FK coverage and the ownership map include `students.deactivated_by_membership_id`.
- PRD backup retention and QR reprint wording no longer pre-empts deferred gates.
- `SubscriptionEvent` is consistently replaced by `AuditLog` lifecycle records.
- The solution layout consistently uses `backend/` and `frontend/`.
- The module ownership map now states explicitly that database foreign keys are not compile-time project references; the dependency graph is acyclic, and the approved bidirectional `tenants`/`tenant_memberships` FK pair is handled by staged migration order.

Residual implementation clarification (not a contradiction): the ERD includes `tenant_sequences` as the proposed logical allocator while `DEF-23` / `DEF-T20` defers the final StudentCode allocation details. Sprint 1 must confirm the mechanism and format before physical schema finalization. Automatic generation must not be implemented until `DEF-24` / `DEF-T25` is resolved.

---

## 6. Constitution ratification status

- **Version:** 1.0.0
- **Ratified:** 2026-12-14
- **Last amended:** 2026-12-14
- **Supersedes:** Draft Constitution 0.1.0 (unratified)
- **Status:** Ratified and binding for Release 1
- **Principles:** I–XIII, covering tenant isolation/authorization, approved decisions and document precedence, modular monolith/Clean Architecture, module/data ownership, PostgreSQL/migrations, data integrity/concurrency/idempotency, security/authentication/secrets, auditability/privacy, API quality, testing, code quality/review, observability/operations, and documentation/ADRs/governance.
- **Additional sections:** Technology and Architecture Constraints; Product and Domain Invariants; Legal and Privacy Pre-Pilot Gates; Development Workflow and Quality Gates; Governance.

---

## 7. Sprint 0 checklist

- [x] PRD reconciled and approved as v2.0 Release 1 baseline.
- [x] Domain Model reconciled and approved as v2.0.
- [x] ERD rewritten as PostgreSQL v2.0 logical design; 37 tables; SQL Server types removed.
- [x] Architecture reconciled and approved as v1.0.
- [x] Decision Register created with approved and deferred decisions.
- [x] Canonical Glossary created.
- [x] Deferred/Legal Register created with `LEGAL-01..12` and pilot guardrail.
- [x] Module-to-Table Ownership Map created; all 37 ERD tables mapped to exactly one module.
- [x] ADR-001 through ADR-005 created and linked.
- [x] `AGENTS.md` updated with current state, precedence, blockers, invariants, and rules.
- [x] Constitution ratified as v1.0.0.
- [x] `README.md`, `.gitignore`, and `.gitattributes` created.
- [x] Git initialized on `main`; no commits created yet.
- [x] Local Markdown links resolve; no duplicate headings; all `DEF-*` references resolve to defined IDs; no stale SQL Server types or deprecated status values outside explanatory/deprecation context.
- [x] `backend/` and `frontend/` remain empty; no application code, migrations, or scaffolding created.
- [x] Sprint 1 not started; requires explicit approval.

---

## 8. Recommended Sprint 1 plan

**Scope:** Solution foundation only. Do not implement product vertical slices yet.

0. **Use the Spec Kit workflow.** After Sprint 1 is authorized, run `/speckit.specify` with this bounded foundation scope, then `/speckit.clarify`, `/speckit.plan`, `/speckit.tasks`, and `/speckit.analyze` before `/speckit.implement`. Spec Kit artifacts must follow the approved baseline and deferred/legal gates.
1. **Confirm Sprint 1 scope and decisions.** Confirm that Sprint 1 is limited to the foundation. Resolve `DEF-15` / `DEF-T13` (migration orchestration) before creating module migrations. Verify the applicable MediatR licence tier before adding the package (ADR-002). Decide whether the Angular workspace shell is included in Sprint 1 or deferred to the first frontend slice.
2. **Scaffold the backend solution.** Create `backend/EducationManagement.sln` with the API project, the seven module projects (`IdentityAccess`, `TenantWorkspace`, `AcademicManagement`, `Scheduling`, `Attendance`, `StudentPayments`, `PlatformOperations`), `BuildingBlocks`, and the unit/integration/architecture test projects. Use Clean Architecture folders inside each module project and enforce approved project-reference rules.
3. **Establish engineering gates early.** Enable nullable reference types, built-in analyzers, `dotnet format`, and warnings-as-errors as approved. Add CI for restore/build/test/format/architecture checks. Keep secrets out of source.
4. **Create the database foundation.** Configure EF Core with Npgsql, per-module DbContexts/migrations, and a real PostgreSQL test environment (Docker/Testcontainers). Implement approved conventions (UUID keys, `xmin` concurrency, snake_case, delete behavior, composite tenant FKs, check/partial/exclusion constraints). Do not finalize physical migrations for areas blocked by `DEF-02`, `DEF-23`, or `DEF-24`.
5. **Build the platform skeleton.** Add `/api/v1` conventions, DTO validation with FluentValidation, ProblemDetails error handling with stable codes, pagination limits, OpenAPI, correlation IDs, structured logging, health checks, and the API composition root. Implement the authentication skeleton per ADR-001 (refresh-token table, cookie/CSRF/CORS configuration, token rotation/revocation) without implementing full product flows. Add the PostgreSQL-backed background-job skeleton per ADR-004 with lease, retry, idempotency, and failure tracking.
6. **Add tests and architecture enforcement.** Create architecture tests for module references, layer directions, forbidden DbContext/table access, and adoption of the ownership map; add tenant-isolation test infrastructure and baseline PostgreSQL integration tests. Add seed strategy groundwork for permissions, system roles, and `subject_catalog` without inventing product policy.
7. **Document actual commands and exit criteria.** Update `AGENTS.md` with exact build/test/lint/migration commands only after they exist. Establish Sprint 1 exit criteria: solution builds cleanly, CI passes, module architecture tests pass, real PostgreSQL test harness passes, authentication/job skeletons meet ADRs, and no product feature or deferred item is implemented.

**Out of scope for Sprint 1:** student/group/session/attendance/payment feature slices, QR implementation, monthly/session automatic generation, reports, platform admin UI, and any real children's data. Resolve `DEF-24` / `DEF-T25` before implementing automatic Session or Monthly payment-status generation, and `DEF-02` before QR storage/token implementation.

---

**End of Sprint 0 Verification Report**
