# Decision Register

**Document:** Sprint 0 Decision Register  
**Version:** 1.0  
**Date:** 14 December 2026  
**Amended:** 25 December 2026 — `DEF-07`, `DEF-08`, and `DEF-15` approved
**Status:** Approved — Release 1 baseline  
**Owner:** Product Owner  
**Canonical for:** cross-document decisions, status, rationale, and affected documents

---

## 1. Purpose and rules

This register is the canonical index of approved and deferred decisions for Release 1. It exists so that the PRD, Domain Model, ERD, Architecture, Constitution, and agent instructions cannot drift silently.

Rules:

1. A decision is binding only when its status is **Approved**.
2. A **Deferred** decision is not implemented. It must be resolved through a new explicit approval.
3. An approved decision must be propagated to every affected document. A document that still contradicts an approved decision is a defect, not an alternative interpretation.
4. Decision IDs are stable. Do not renumber an ID after it has been referenced.
5. `D-138`–`D-153` in the Domain Model remain valid domain decisions. They are cross-referenced here where they are affected by newer decisions.
6. If an implementation question is not answered by an approved decision, stop and report it. Do not infer a product rule from an implementation preference.

Status values:

- **Approved** — binding for Release 1.
- **Deferred** — explicitly outside Release 1 or awaiting a named gate (legal, security, commercial, or technical design).

---

## 2. Release 1 scope decisions

| ID | Decision | Status | Rationale | Affected documents |
| :--- | :--- | :--- | :--- | :--- |
| **SCOPE-01** | Student Payment Tracking is included in Release 1. It is limited to `Paid`/`Unpaid` status. No amounts, balances, installments, partial payments, arrears, receipts, expenses, accounting, or financial transactions. | Approved | The product needs a simple collection-status aid without becoming a fee/accounting system. | PRD, Domain Model, ERD, Architecture, Constitution, AGENTS.md, Glossary |
| **SCOPE-02** | `AcademicYear` is included in Release 1. It is Tenant-scoped. Each Group belongs to exactly one AcademicYear. Students persist across academic years. Historical Groups are archived, not deleted. | Approved | Teachers organise cohorts by academic year; the data model must preserve year history. | PRD, Domain Model, ERD, Architecture, Constitution, Glossary |
| **SCOPE-03** | Makeup attendance across Groups is included in Release 1 under the rules in ATT-03. | Approved | The teaching model needs a student from one Group to attend a same-subject session in another Group without transferring enrolment. | PRD, Domain Model, ERD, Architecture, Constitution, Glossary |
| **SCOPE-04** | `AssistantGroupAssignment` is included in Release 1. Attendance Assistants can access only assigned Groups and relevant Sessions. General Assistants follow explicit permissions and the approved broader scope. | Approved | Least-privilege access for attendance staff requires Group-level scoping. | PRD, Domain Model, ERD, Architecture, Constitution, Glossary |
| **SCOPE-05** | `ConsentRecord` is not a legally approved Release 1 entity. Children's-data privacy and consent remain a mandatory pre-pilot legal workstream. The technical consent model may be proposed only after legal review defines the requirements. | Deferred | A technical evidence table does not establish legal sufficiency. Building it before legal review risks a false sense of compliance. | PRD, Domain Model, ERD, Architecture, Constitution, Deferred and Legal Register |
| **SCOPE-06** | Do not add a `Cancelled` subscription status in Release 1. Subscription lifecycle and Tenant suspension are separate concepts. | Approved | There is no approved cancellation workflow. Adding a terminal status without one would conflate billing, access, and account state. | PRD, Domain Model, ERD, Architecture, Constitution |
| **SCOPE-07** | Support Operator remains outside Release 1. Platform Admin support access is still required and is governed by ADM-02. | Approved | No approved support-operator role or permission model exists. | PRD, Domain Model, ERD, Architecture, Constitution |
| **SCOPE-08** | Remove `Archived` from the Release 1 Student lifecycle. Students are `Active` or `Inactive`. Groups retain `Archived`. | Approved | A Student profile is long-lived; archiving duplicates `Inactive` and confuses reporting. | PRD, Domain Model, ERD, Constitution, Glossary |

---

## 3. Student payment decisions

| ID | Decision | Status | Rationale | Affected documents |
| :--- | :--- | :--- | :--- | :--- |
| **PAY-01** | Payment tracking uses a Group-level `PaymentCycle`: `Monthly` or `PerSession`. Both are supported. There is no `None` cycle. A Group must select a cycle; no implicit default is assumed. | Approved | Group-level cycles match how teachers actually collect. A `None` cycle would create an untracked state that the approved scope does not require. | PRD, Domain Model, ERD, Architecture, Glossary |
| **PAY-02** | Monthly cycle: one status per Student + Group + calendar month. Include a Student when their Enrollment overlaps the month. New status defaults to `Unpaid`. No prorating. Transfer preserves the old Group's history and creates the new Group's status. Rejoining the same Group in the same month reuses the existing status. | Approved | Monthly tracking is the simplest useful model and avoids mid-month arithmetic. | PRD, Domain Model, ERD, Architecture |
| **PAY-03** | Per-session cycle: one status per Student + Group + Session. Include Students expected to attend based on Enrollment dates. Cancelled Sessions must not generate statuses. New status defaults to `Unpaid`. Statuses are generated when attendance opens, so a Session cancelled while `Scheduled` never creates them. | Approved | Opening attendance is the point at which the expected roster becomes operationally real; cancellation is already impossible after that point. | PRD, Domain Model, ERD, Architecture |
| **PAY-04** | `StudentPaymentStatusHistory` records previous status, new status, actor, timestamp, and optional reason. The responsible `TenantMembership` is recorded, not only the `User`. Owner can manage payment statuses. Assistants need explicit `student_payments.manage`. Attendance Assistant has no payment access by default. | Approved | Status changes need an accountable actor and a defensible history. | PRD, Domain Model, ERD, Architecture, Constitution |
| **PAY-05** | Read-only accounts can view and export payment statuses but cannot modify them. Automatic payment-status generation pauses during ReadOnly and reconciles only for current/future periods after renewal. Cross-group makeup payment behaviour is outside Release 1; no makeup payment rule is invented. | Approved | Read-only is an entitlement state; it must not create new operational records. Makeup payment rules require a separate product decision. | PRD, Domain Model, ERD, Architecture, Constitution |
| **PAY-06** | Payment status never gates attendance, academic access, reports, or promotion. It is an operational tracking flag, not a financial ledger or entitlement control. | Approved | The feature tracks status only; it must not become an access-control mechanism. | PRD, Domain Model, ERD, Architecture, Constitution |

---

## 4. Academic and attendance decisions

| ID | Decision | Status | Rationale | Affected documents |
| :--- | :--- | :--- | :--- | :--- |
| **ACA-01** | `AcademicYear` is Tenant-scoped. Each Group references one AcademicYear. Students persist across years. Historical Groups are archived, not deleted. A Group's AcademicYear may change only before any Enrollment or Session exists. | Approved | Preserves year history and prevents rewriting a used Group's context. | PRD, Domain Model, ERD, Architecture, Glossary |
| **ACA-02** | A Group may exist as `Draft` without a schedule. A Group must have a valid schedule before recurring Session generation is enabled. Group name is optional. A display label may be generated. | Approved | Teachers need to stage a Group before deciding its timetable; name is not a reliable identifier. | PRD, Domain Model, ERD, Architecture, Glossary |
| **ACA-03** | Keep one primary subject per Tenant by default. Add `TenantSubject.IsPrimary` and enforce at most one primary subject per Tenant with a partial unique index; Tenant setup must create the initial primary subject. A Teacher can add additional subjects. | Approved | Resolves OPEN-01 and supports the duplicate-subject warning. | PRD, Domain Model, ERD, Architecture, Glossary |
| **ACA-04** | Student registration date is optional in the product. If omitted, persist the creation date. Guardian information is optional; a Student may have no guardian record. If a guardian record exists, contact fields are optional and no guardian login is created. | Approved | Matches the approved data model and avoids forcing unnecessary PII. | PRD, Domain Model, ERD, Architecture |
| **ATT-01** | `StartsAtUtc` and `EndsAtUtc` represent the planned Session schedule. `AttendanceOpenedAtUtc` represents when the Teacher actually opens attendance. Late status is calculated from planned start + applicable grace. Tenant has `DefaultLateGraceMinutes`; Group may override with `LateGraceMinutesOverride`. Manual status override is allowed and auditable. Do not automatically recalculate existing attendance when Session times are edited. | Approved | Planned start is predictable and reportable; actual open time is operational data, not the late baseline. | PRD, Domain Model, ERD, Architecture, Constitution |
| **ATT-02** | Session lifecycle is `Scheduled` → `OpenAttendance` → `Closed`, or `Scheduled` → `Cancelled`. Cancellation and rescheduling are allowed only while `Scheduled`. After attendance opens, time changes require an audited operation and must not silently rewrite attendance history. Closing attendance is idempotent. Unrecorded expected Students are proposed as `Absent` and must be reviewed/confirmed. Concurrency protection prevents duplicate attendance and conflicting close operations. Post-close edits require audit and reason. Do not add `ActualStartedAtUtc` without a concrete product requirement. | Approved | Prevents ambiguous cancellation, duplicate closes, and silent history rewrites. | PRD, Domain Model, ERD, Architecture, Constitution |
| **ATT-03** | Makeup attendance rules: a Student from Group A may attend a Session in Group B; the original Enrollment remains the academic source; Attendance references the original Enrollment and host Session; `AttendanceType` is `Regular` or `Makeup`; makeup requires the same Tenant and same Subject; `OriginalSessionId` is optional and, if supplied, must belong to the original Enrollment's Group; Regular attendance requires the Enrollment's Group to match the Session's Group. No unrestricted cross-subject or cross-tenant attendance. | Approved | Supports legitimate makeup teaching while preserving academic and Tenant boundaries. | PRD, Domain Model, ERD, Architecture, Constitution |
| **ATT-04** | Makeup records in Release 1 are created by check-in and may be `Present` or `Late`. `Absent`/`Excused` makeup requires an expected-makeup booking model, which is not in Release 1. | Approved | Without a booking model there is no expected makeup roster to mark absent. | PRD, Domain Model, ERD |
| **ATT-05** | Attendance close is transactional, idempotent, and protected by a Session concurrency token. A second close returns a safe "already closed" result rather than duplicating records. | Approved | Concurrent Teacher/Assistant devices are an explicit product scenario. | PRD, Domain Model, ERD, Architecture, Constitution |
| **ATT-06** | Session-time edits record before/after start and end, actor, timestamp, and reason. Attendance statuses are not recalculated automatically. | Approved | Preserves defensible history and avoids retroactive status changes. | PRD, Domain Model, ERD, Architecture, Constitution |

---

## 5. Membership and tenancy decisions

| ID | Decision | Status | Rationale | Affected documents |
| :--- | :--- | :--- | :--- | :--- |
| **MEM-01** | A User can have only one active TenantMembership. A User can own at most one Tenant. An Assistant belongs to one Teacher/Tenant only. No multi-tenant switching. Historical membership records may be retained. | Approved | Simplifies authentication, Tenant resolution, subscription ownership, and authorization. | PRD, Domain Model, ERD, Architecture, Constitution, Glossary |
| **MEM-02** | A Teacher account cannot redeem an Assistant invitation. An Assistant cannot create or own a Tenant through the invitation flow. The invitation is single-use, phone-bound, 24-hour, and rate-limited. | Approved | Prevents privilege escalation and role confusion. | PRD, Domain Model, ERD, Architecture, Constitution |
| **MEM-03** | Tenant context is resolved from the authenticated User's single active membership. The client must never be trusted to select an arbitrary `TenantId`. Enforce with database constraints where practical and application authorization checks. | Approved | Tenant isolation is a security boundary, not a UI convenience. | PRD, Domain Model, ERD, Architecture, Constitution |

---

## 6. Subscription, access, and platform administration decisions

| ID | Decision | Status | Rationale | Affected documents |
| :--- | :--- | :--- | :--- | :--- |
| **SUB-01** | Separate three dimensions: subscription/billing lifecycle (`Trial`, `Active`, `GracePeriod`, `ReadOnly`), Tenant access state (`Full`, `ReadOnly`, `Suspended`), and Tenant suspension records (`Admin`, `OwnerPause`). Do not overload one enum to represent all three. | Approved | Billing, entitlement, and account enforcement change for different reasons and must be auditable independently. | PRD, Domain Model, ERD, Architecture, Constitution, Glossary |
| **SUB-02** | Read-only is entered after the 7-day GracePeriod. Allowed: login, dashboard, view students/groups/sessions/attendance history, view reports, export data, view student payment statuses, view subscription/platform payment history, renew, contact support. Blocked: create/edit/delete students; create/edit/archive groups; create/modify enrollments; create/reschedule/edit sessions; open/modify attendance; issue/revoke/reissue QR tokens; modify student payment statuses; add/remove/modify assistants; change operational settings. Assistants inherit the restrictions within their existing permissions. | Approved | Gives a precise, testable enforcement matrix and preserves renewal/export value. | PRD, Domain Model, ERD, Architecture, Constitution |
| **SUB-03** | Pause automatic Session generation and automatic payment-status generation while ReadOnly. On renewal, reconcile only current/future periods; never backfill historical read-only periods and never create duplicate Sessions. | Approved | Prevents operational records for a non-entitled Tenant while avoiding duplicate history. | PRD, Domain Model, ERD, Architecture, Constitution |
| **SUB-04** | A new subscription period after ReadOnly starts from the payment verification date. During GracePeriod, early renewal extends from the existing expiry date. | Approved | Removes ambiguity about the renewal anchor. | PRD, Domain Model, ERD, Architecture, Constitution |
| **SUB-05** | Founding-customer target is 15 customers. Preserve the agreed 99 EGP/month founding price while continuously subscribed. Exact commercial terms remain subject to the announced launch terms. | Approved | Aligns the product and domain documents on one number and one price commitment. | PRD, Domain Model, Architecture, Constitution |
| **ADM-01** | Platform Admin uses the same Identity store but a separate platform-level principal/role, never a Tenant role. Platform Admin routes and policies are separate. MFA is required. | Approved | Prevents privilege leakage between platform and Tenant roles. | PRD, Domain Model, ERD, Architecture, Constitution |
| **ADM-02** | Support access is purpose-bound, time-limited, explicitly authorized by the Teacher, and audited. Support staff never receive silent Tenant data access. Support Operator remains outside Release 1. | Approved | Support access is a high-risk path and must remain consent-based. | PRD, Domain Model, ERD, Architecture, Constitution |
| **ADM-03** | Admin suspension is separate from billing and access state. It requires a reason and an audit record. Release 1 default: a suspended Tenant is denied login for all Tenant members; data is retained; only Platform Admin can lift it. Per-reason feature-restriction policies are deferred. | Approved | A conservative default is safer than an unspecified "login blocked or features restricted" policy. | PRD, Domain Model, ERD, Architecture, Constitution |
| **ADM-04** | Owner self-pause is modelled as a Tenant suspension of type `OwnerPause`. It blocks login, retains data, and requires Platform Admin/support reactivation after an ownership check. | Approved | The PRD already allows a Teacher to pause their account; modelling it as a suspension keeps enforcement consistent. | PRD, Domain Model, ERD, Architecture, Constitution |

---

## 7. Data, security, and lifecycle decisions

| ID | Decision | Status | Rationale | Affected documents |
| :--- | :--- | :--- | :--- | :--- |
| **DATA-01** | Student deactivation is an explicit `DeactivateStudent` operation: mark the Student `Inactive`; end active Enrollments at the effective date; preserve Enrollment and Attendance history; record actor, date, and reason; do not silently delete or rewrite history. Reactivation does not reopen old Enrollments. | Approved | A visible workflow is safer than an implicit cascade. | PRD, Domain Model, ERD, Architecture, Constitution |
| **DATA-02** | Hard deletion of a Student is allowed only when no operational/history records exist (Enrollments, Attendance, payment statuses, QR token history). Audit history is retained by value (`entity_type` + `entity_id`) and does not block a permitted hard delete. Otherwise use `Inactive`. | Approved | Resolves the audit-log ambiguity without weakening the audit trail. | PRD, Domain Model, ERD, Constitution |
| **DATA-03** | QR tokens must never be stored in plaintext. Hash-only versus encrypted storage/reprinting is unresolved until the security design is finalized. Do not implement a storage strategy by assumption. | Deferred | The security design must choose between hash-only reissue and encrypted reprint. | Domain Model, ERD, Architecture, Constitution, AGENTS.md, Deferred and Legal Register |
| **DATA-04** | Audit records are append-only. Application roles have insert/select access, not update/delete. A database trigger prevents mutation. Audit access is authorized and Tenant-scoped. Before/after payloads are redacted; secrets and unnecessary PII are never stored. | Approved | Audit integrity is a security control, not a log file. | Domain Model, ERD, Architecture, Constitution |
| **DATA-05** | Audit retention duration, legal deletion, DPIA, consent policy, data residency, and children's-data safeguards are mandatory pre-pilot legal gates. Engineering must not invent them. | Deferred | These require Egyptian legal/privacy review. | PRD, Domain Model, ERD, Architecture, Constitution, Deferred and Legal Register |
| **DATA-06** | Tenant time zone defaults to `Africa/Cairo`. The data model retains `time_zone_id` for future configurability; no per-Tenant time-zone UI is exposed in Release 1. | Approved | The initial market is Egypt and the PRD specifies Africa/Cairo. | PRD, Domain Model, ERD, Architecture |

---

## 8. Architecture decisions

| ID | Decision | Status | Rationale | Affected documents |
| :--- | :--- | :--- | :--- | :--- |
| **ARCH-01** | Adopt PostgreSQL with the Npgsql EF Core provider. Remove SQL Server-specific types and assumptions. | Approved | PostgreSQL is the approved architecture baseline and fits the MVP cost model. | ERD, Architecture, Constitution, AGENTS.md |
| **ARCH-02** | PostgreSQL conventions: UUID primary keys; `timestamptz` for instants; `date` for date-only values; `time` for local schedule times; `text`/bounded `varchar` for strings; `numeric` for platform money; `jsonb` for audit payloads; `snake_case` naming; explicit foreign keys, indexes, and constraints; `RESTRICT` deletes by default; optimistic concurrency through PostgreSQL `xmin` mapped by EF Core. | Approved | Makes the logical model directly implementable and avoids provider-specific drift. | ERD, Architecture, Constitution |
| **ARCH-03** | AD-001: cookie-based authentication for Angular SPA + ASP.NET Core API. Access token short-lived and held in memory; refresh token in an `HttpOnly`, `Secure`, appropriately `SameSite` cookie; rotate refresh tokens on use; revoke on logout, password change, and account/assistant revocation; CSRF protection; strict CORS; HTTPS outside local development. | Approved | Reduces token theft risk and matches the SPA/API deployment. | Architecture, ERD, Constitution, ADR-001 |
| **ARCH-04** | AD-002: use MediatR in Release 1. Verify the applicable licence tier before adding the package; do not commit licence keys. | Approved | The team has chosen MediatR for pragmatic CQRS; licensing must still be administered. | Architecture, Constitution, ADR-002 |
| **ARCH-05** | AD-003: keep invariants inside the owning module. Use public module contracts for synchronous communication. For genuinely necessary immediate-consistency workflows, use an application-level transaction coordinator with a shared PostgreSQL connection/transaction and EF Core `UseTransaction`. Do not introduce distributed transactions, brokers, or an Outbox by default. | Approved | Preserves module boundaries and atomicity without distributed-systems overhead. | Architecture, ERD, Constitution, ADR-003, Module Ownership Map |
| **ARCH-06** | AD-004: use ASP.NET Core Hosted Services with PostgreSQL-backed job/lease tables. Jobs are idempotent, retry with backoff, record execution state/failures, carry explicit Tenant context, and prevent duplicate execution across instances. Do not add Hangfire or another scheduler without a concrete requirement. | Approved | Meets reliability needs with the approved stack and no extra infrastructure. | Architecture, ERD, Constitution, ADR-004 |
| **ARCH-07** | Create and maintain a module-to-table ownership map. Cross-module foreign keys are permitted where they enforce a hard invariant, must be documented, and do not grant code-level table access. Modules must not query another module's tables directly; use public query contracts or dedicated read models. | Approved | Keeps database integrity while preserving module boundaries. | Architecture, ERD, Module Ownership Map, Constitution |
| **ARCH-08** | Clean Architecture dependency directions: Domain depends on nothing; Application depends on Domain; Infrastructure depends on Application and Domain; API composes modules and depends on their public contracts. A module must not reference another module's Domain or Infrastructure implementation. | Approved | Makes the layer rules enforceable by architecture tests. | Architecture, Constitution |
| **ARCH-09** | API conventions: `/api/v1` versioned routes; DTOs separate from domain entities; FluentValidation; ProblemDetails with a stable error code; pagination/filtering/sorting with a maximum page size; idempotency keys for critical POSTs; server-side authorization; OpenAPI documentation. | Approved | Prevents ad-hoc contracts and inconsistent errors. | Architecture, Constitution |
| **ARCH-10** | Code quality, audit, logging, and documentation gates: nullable enabled; built-in .NET analyzers; `dotnet format`; warnings as errors; code review; structured logs without secrets/PII; correlation IDs; health checks; ADRs for significant decisions; Decision Register and Glossary maintained. | Approved | Establishes enforceable engineering quality gates before scaffolding. | Architecture, Constitution |

### 8.1 Sprint 2 resolution decisions (approved 25 December 2026)

| ID | Decision | Status | Rationale | Affected documents |
| :--- | :--- | :--- | :--- | :--- |
| **DEF-07** | Email/phone canonicalization, uniqueness, and login classification. Email is trimmed and normalized to uppercase in `normalized_email`; syntax and length are validated. Egyptian mobile numbers supplied in common formats (leading `0`, `+20`, `0020`, spaces, hyphens) are validated and normalized to digits-only international form with country code `20` and no `+` (for example `201012345678`) in `normalized_phone`. Both email and phone may be supplied, but at least one is required. Login input containing `@` is classified as email; otherwise it is normalized as a phone number. Uniqueness is enforced through the approved partial unique indexes on normalized values. Duplicate/conflict responses are stable and non-enumerating and do not reveal whether email or phone matched. Contact changes still require current-password confirmation and do not add a new refresh-token revocation reason. | Approved | Removes the former deferred ambiguity while keeping identifiers case/format-insensitive and difficult to enumerate; aligns with the approved ERD normalized columns and partial unique indexes. | ERD, PRD, Domain Model, Architecture, Glossary, Deferred and Legal Register, AGENTS.md |
| **DEF-08** | Manual account recovery is a support SOP only. Support verifies ownership, then resets the password only and revokes all active refresh tokens after reset. The SOP must require an individually attributable Platform Admin/support operator identity recorded in `audit_logs.platform_admin_user_id`; anonymous or shared actors are prohibited. No contact restoration, OTP, automated reset, messaging automation, public recovery endpoint, or new internal tooling is included in the Sprint 2 slice. Public registration remains gated until the approved SOP and the required individually attributable identity are available. | Approved | Resolves the policy while retaining the launch safeguard: recovery remains manual and fully attributable, and the application does not implement recovery tooling in this slice. | PRD, Domain Model, ERD, Architecture, Deferred and Legal Register, AGENTS.md |
| **DEF-15** | Migration orchestration uses a dedicated deployment-time migration runner. Each module keeps its own migration history in the shared `public` schema. Migrations are applied in the approved ownership-map order: Identity & Access (`users`, `refresh_tokens`) → Tenant Workspace (`tenants`) → Identity & Access (`tenant_memberships`) → Platform Operations (`plans`, `tenant_subscriptions`, `audit_logs`). A shared PostgreSQL advisory lock serializes concurrent deployments. Migrations do not run on API startup, and runtime DDL is prohibited. The single approved `plans` row is provisioned through the approved migration/seed step once defined. | Approved | Provides a deterministic, concurrency-safe deployment step without coupling schema changes to application startup or duplicating module history ownership. | Architecture, Module Ownership Map, ERD, AGENTS.md |

---

## 9. Deferred decisions and gates

These items are not Release 1 implementation inputs. They are tracked in `docs/governance/DEFERRED-AND-LEGAL.md` with owners and gates.

| ID | Deferred decision | Gate | Affected documents |
| :--- | :--- | :--- | :--- |
| **DEF-01** | Technical `ConsentRecord` model and consent workflow | Egyptian legal/privacy review | ERD, Domain Model, PRD, Deferred and Legal Register |
| **DEF-02** | QR token hash-only vs encrypted/reprint strategy | Security design | Domain Model, ERD, Architecture, AGENTS.md |
| **DEF-03** | Per-reason suspension feature-restriction matrix | Product/security decision | PRD, Domain Model, Architecture |
| **DEF-04** | Retention, deletion, DPIA, data residency, and children's-data safeguards | Legal/privacy review | PRD, Domain Model, ERD, Architecture, Constitution |
| **DEF-05** | Schedule conflict rules across Groups and Sessions | Scheduling UX/design | PRD, Domain Model, ERD |
| **DEF-06** | Session generation horizon, holidays, DST reconciliation details | Technical design | Architecture, ERD |
| **DEF-09** | Reporting read models and cross-module query strategy | Technical design | Architecture, ERD |
| **DEF-10** | Numerical performance and availability targets | Hosting/load validation | PRD, Architecture |
| **DEF-11** | 1,000-student operational cap counting rules | Commercial/product validation | PRD, Domain Model |
| **DEF-12** | Tax, currency, and detailed founding-customer terms | Commercial/legal | PRD, Architecture |
| **DEF-13** | Backup RPO/RTO and restore-drill schedule | Operations/legal | PRD, Architecture |
| **DEF-14** | Observability targets and alert thresholds | Operations design | Architecture |
| **DEF-16** | PWA/service-worker and offline-indicator details | Frontend design | PRD, Architecture |
| **DEF-17** | Arabic/RTL implementation and font/localization details | Frontend design | PRD, Architecture |
| **DEF-18** | Cross-group makeup payment rules | Product decision | PRD, Domain Model, ERD |
| **DEF-19** | Platform support-access UX and evidence capture | Security/UX design | Architecture, Domain Model |
| **DEF-20** | Audit retention duration and legal-hold rules | Legal/privacy review | Constitution, Architecture |
| **DEF-21** | Subject-catalog maintenance and alias policy | Product/admin design | Domain Model, ERD |
| **DEF-22** | Enrollment overlap/backdating validation details | ERD/technical design | Domain Model, ERD |
| **DEF-23** | StudentCode allocation mechanism | Sprint 1 technical design | ERD, Domain Model |
| **DEF-24** | Actor attribution for automatically generated Sessions and Monthly payment statuses (system actor vs accountable membership) | Technical/audit design; also `DEF-T25` | ERD, Architecture, Module Ownership Map |

---

## 10. Cross-reference to domain decisions

The following domain decisions remain valid. Where a newer decision changes their wording, the newer decision controls and the domain table has been annotated.

| Domain ID | Subject | Relationship to this register |
| :--- | :--- | :--- |
| **D-138** | Teacher subject model | Confirmed and extended by ACA-03. |
| **D-139** | Subject catalog strategy | Confirmed. |
| **D-140** | Parent/guardian information | Confirmed and clarified by ACA-04; canonical entity is `StudentGuardian`. |
| **D-141** | Student and Enrollment lifecycle | Confirmed; deactivation clarified by DATA-01. |
| **D-142** | Student code | Confirmed; allocation mechanism is DEF-23. |
| **D-143** | Student deletion | Amended by SCOPE-08 and DATA-02: `Archived` removed; hard delete only with no operational history. |
| **D-144** | Group subject stability | Confirmed; AcademicYear stability added by ACA-01. |
| **D-145** | Subject archiving | Confirmed. |
| **D-146** | Enrollment states | Confirmed. |
| **D-147** | Schedule and Session separation | Confirmed. |
| **D-148** | Attendance states | Confirmed; canonical `Excused`. |
| **D-149** | Attendance record rules | Confirmed; close/idempotency clarified by ATT-02/ATT-05. |
| **D-150** | QR token lifecycle | Confirmed; storage strategy is DEF-02. |
| **D-151** | Tenant ownership and subscription | Confirmed; membership multiplicity clarified by MEM-01. |
| **D-152** | Ownership transfer | Confirmed; no self-service transfer. |
| **D-153** | Audit log | Confirmed; immutability/redaction clarified by DATA-04. |

---

**End of Decision Register**
