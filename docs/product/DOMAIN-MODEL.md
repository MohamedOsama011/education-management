# EDUCATION BUSINESS MANAGEMENT / DOMAIN MODEL

**DOMAIN MODEL**  
**Education Business Management SaaS**  
*Domain Map | Glossary | Relationships | Business Rules*

---

## DOCUMENT PURPOSE

A shared, business-oriented model of the core concepts and rules for Release 1. This document is the baseline for the ERD and implementation; it is not a physical database schema or a .NET architecture specification.

| Document control | Value |
| :--- | :--- |
| **Document** | Education Business Management SaaS Domain Model |
| **Version** | 2.0 |
| **Date** | 14 December 2026 |
| **Status** | Approved domain baseline — reconciled with the Sprint 0 Decision Register |
| **Supersedes** | Domain Model v1.0 (13 December 2026) |
| **Related documents** | PRD v2.0, ERD v2.0, Architecture v1.0, Decision Register v1.0, Glossary v1.0 |
| **Audience** | Product owner, analyst, designer, and engineering team |

**Release 1 Core MVP**  
Prepared as the source of truth for domain terminology and approved business decisions.

---

## Contents

1. **Purpose and Scope** — What this model covers and how to use it.
2. **Product Context and Modeling Principles** — The business boundary and core modeling principles.
3. **Domain Map** — The proposed domain areas and their responsibilities.
4. **Domain Glossary** — Definitions of the principal concepts.
5. **Conceptual Relationships** — How the concepts relate and their expected cardinalities.
6. **Core Business Rules** — Rules that must remain true regardless of implementation.
7. **Entity Lifecycles** — Lifecycle summaries for the important domain objects.
8. **Roles, Permissions, and Tenant Boundaries** — Access, ownership, and data-isolation principles.
9. **Subscription, Access, and Platform Operations** — The platform-level commercial, access, and support model.
10. **Student Payment Tracking** — The `Paid`/`Unpaid` domain.
11. **Auditability, Security, and Data Integrity** — Cross-cutting domain requirements.
12. **Approved Decision Register** — Decisions D-138 through D-153, with canonical cross-references.
13. **Open Design Questions** — Items intentionally deferred to ERD and technical design.
14. **ERD Alignment Checklist** — What the ERD and implementation must preserve.
* **Appendix A. Status Reference** — Canonical status values used in the domain model.
* **Appendix B. Scope Boundary** — Explicitly included and excluded capabilities for Release 1.

> **READING NOTE**  
> "Tenant" means one teacher's workspace and data boundary. "Student" is the long-lived student profile within that workspace. "Enrollment" is a time-bounded relationship between that student and one group. "Student payment status" is a `Paid`/`Unpaid` tracking flag, not money movement.

---

## 1. Purpose and Scope

This document defines the business concepts, relationships, lifecycles, and invariants for the Education Business Management SaaS Release 1. It translates the approved product requirements and domain decisions into a shared model that can be used to design the Entity Relationship Diagram (ERD), validate API responsibilities, and guide implementation.

### 1.1 What this document is
* **A business-facing domain model:** it explains what the system represents and why those concepts exist.
* **A terminology reference:** it establishes consistent meanings for terms such as Tenant, Group, Session, Enrollment, Attendance, and StudentPaymentStatus.
* **A business-rule reference:** it records constraints that must hold across the UI, API, and persistence layers.
* **A handoff baseline for ERD and implementation:** it identifies expected relationships without prescribing table names, column types, or indexes.

### 1.2 What this document is not
* It is not the physical PostgreSQL schema. Final keys, columns, constraints, indexes, and delete behaviors belong to the ERD and database design.
* It is not a final Domain-Driven Design aggregate map. Aggregate boundaries and transaction boundaries must be validated during technical design.
* It is not a full API specification, UI specification, or infrastructure deployment plan.

### 1.3 Product scope represented
Release 1 is a multi-tenant operations-management product for independent school teachers in Egypt, initially focused on preparatory and secondary education and supporting different subjects. The primary workflows are student management, group management, academic years, scheduling, sessions, QR/manual attendance, makeup attendance, assistant access and assignments, basic reports, student payment-status tracking, and teacher subscription administration.

> **SCOPE BOUNDARY**  
> Student payment tracking is limited to `Paid`/`Unpaid`. Student tuition amounts, installments, arrears, receipts, expenses, accounting, and a student-facing portal are outside Release 1. The Subscription and PlatformPaymentRecord concepts in this model represent the teacher's payment to the SaaS platform only.

---

## 2. Product Context and Modeling Principles

### 2.1 Primary actors

| Actor | Purpose in Release 1 | Key boundary |
| :--- | :--- | :--- |
| **Teacher / Tenant Owner** | Owns and operates a workspace; manages students, groups, schedules, attendance, payment statuses, assistants, and subscription. | One owner per Tenant; at most one owned Tenant. |
| **Attendance Assistant** | Performs permitted attendance tasks for assigned Groups. | Separate login; linked to one Tenant; scoped by `AssistantGroupAssignment`. |
| **General Assistant** | Performs broader operational tasks as permitted. | Separate login; linked to one Tenant; explicit permissions. |
| **Platform Admin** | Manages platform subscriptions, account status, support access, and platform operations. | Separate platform-level principal; MFA required; never a Tenant role. |
| **Support Operator (Future)** | Provides approved, time-limited support access. | Outside Release 1. |
| **Student** | A person managed in the Teacher's records and enrolled in Groups. | No student login or self-service portal in Release 1. |
| **Parent / Guardian** | Optional contact information associated with a Student. | One optional guardian contact; no separate account. |

### 2.2 Modeling principles
* **Tenant ownership is explicit.** Every teacher-owned academic record belongs to exactly one Tenant.
* **Identity is separate from workspace membership.** A User authenticates; a TenantMembership grants access to one Tenant. A User has at most one active membership and owns at most one Tenant.
* **Student identity is long-lived.** Group participation is represented by separate Enrollment records, not by overwriting the student profile.
* **Academic context is explicit.** A Group belongs to one AcademicYear and one TenantSubject; Students persist across academic years.
* **Planned recurrence is separate from an actual occurrence.** GroupSchedule describes the repeating plan; Session represents one dated lesson.
* **Operational history is preserved.** Important changes, ended enrollments, cancelled sessions, attendance corrections, and payment-status changes remain traceable.
* **Platform subscription is separate from student payment status.** They must never be conflated in the domain model.
* **Billing, access, and suspension are separate.** Subscription status, Tenant access state, and suspension records are distinct dimensions.
* **Business invariants are enforced server-side.** UI validation alone is insufficient for tenant isolation, permissions, uniqueness, and attendance de-duplication.

### 2.3 Tenant as the ownership boundary
A Tenant represents one teacher's workspace. It is the ownership and isolation boundary for Students, StudentGuardians, TenantSubjects, AcademicYears, Groups, Enrollments, GroupSchedules, Sessions, Attendance Records, StudentPaymentStatuses, and teacher-level operational settings. The teacher is the owner of the Tenant; assistants are granted membership in that same Tenant. A student is not a login User and is not shared across teachers.

> **IMPORTANT**  
> The same real-world student may exist as separate Student records in two different Tenants. Release 1 does not attempt global student identity resolution or cross-teacher data sharing.

---

## 3. Domain Map

The following domain areas are a logical organization of the business capabilities. They are not a commitment to create one software project, assembly, microservice, or database per area.

| Domain area | Primary concepts | Responsibility |
| :--- | :--- | :--- |
| **1. Identity & Access** | `User`, `Tenant`, `TenantMembership`, `Role`, `Permission`, `AssistantInvitation`, `AssistantGroupAssignment`, `PlatformAdmin` | Authentication identity, workspace ownership, assistant access, assignment scoping, and authorization. |
| **2. Academic Management** | `Student`, `StudentGuardian`, `SubjectCatalog`, `TenantSubject`, `AcademicYear`, `Group`, `Enrollment` | Student records, optional guardian contact, subjects, academic years, groups, and student-to-group history. |
| **3. Scheduling** | `GroupSchedule`, `Session`, `SessionTimeChange` | Recurring group timetable, each actual scheduled or extra lesson, and time-change history. |
| **4. Attendance** | `Attendance`, `AttendanceAuditLog`, `QrToken` | Per-student attendance outcome, makeup attendance, QR identity token lifecycle, and correction traceability. |
| **5. Student Payments** | `StudentPaymentStatus`, `StudentPaymentStatusHistory` | `Paid`/`Unpaid` status tracking for Monthly and PerSession cycles. |
| **6. Subscription & Billing** | `Subscription`, `PlatformPaymentRecord`, `AuditLog` (lifecycle events) | Teacher's subscription to the SaaS platform and manual payment/renewal history. |
| **7. Platform Administration** | `PlatformAdmin`, `TenantSuspension`, `SupportAccessGrant`, `AuditLog` | Platform operations, suspension, temporary support access, and accountability across the platform. |

### 3.1 Conceptual map

* **IDENTITY & TENANCY**  
  `User` $\rightarrow$ `TenantMembership` $\rightarrow$ `Tenant` (teacher workspace)  
  Teacher owns the Tenant; assistants join through membership and permissions. A User has at most one active membership.

* **ACADEMIC OPERATIONS**  
  `Tenant` $\rightarrow$ `Students`; `Tenant` $\rightarrow$ `TenantSubjects` $\rightarrow$ `Groups`; `Tenant` $\rightarrow$ `AcademicYears` $\rightarrow$ `Groups`  
  `Student` $\leftrightarrow$ `Group` through `Enrollment`. A Student remains stable across group and academic-year changes.

* **SCHEDULING & ATTENDANCE**  
  `Group` $\rightarrow$ `GroupSchedules` and `Sessions` $\rightarrow$ `Attendance Records`  
  `Student` $\rightarrow$ `Attendance Records` and `QrTokens`. QR tokens are not student accounts. A makeup Attendance references the original Enrollment and the host Session.

* **STUDENT PAYMENTS**  
  `Group` $\rightarrow$ `StudentPaymentStatuses` $\rightarrow$ `StudentPaymentStatusHistory`  
  `Paid`/`Unpaid` only; no amounts or balances.

* **PLATFORM OPERATIONS**  
  `Tenant` $\rightarrow$ `Subscription` $\rightarrow$ `PlatformPaymentRecords`; lifecycle changes are recorded in `AuditLog`.  
  `PlatformAdmin`, `TenantSuspension`, and `SupportAccessGrant` operate across tenants under audited controls.

### 3.2 Suggested logical groupings
ERD v2.0 resolves the physical representation: `StudentGuardian` is a standalone Tenant-owned table, and `SubscriptionEvent` is not a separate table in Release 1. Subscription lifecycle changes are captured by `AuditLog` with actor, timestamps, and relevant before/after values.

---

## 4. Domain Glossary

Definitions below are normative for product and engineering conversations. "Tenant-owned" means the record is scoped to one teacher workspace.

### 4.1 Identity and access

| Term | Definition | Ownership / notes |
| :--- | :--- | :--- |
| **User** | A person's authentication identity and login credentials. | Platform identity. A User may be the teacher or an assistant. Login accepts email or phone plus password; identifiers follow the approved canonicalization policy and contact verification is not required in Release 1. Registration may supply both identifiers with at least one required; login input containing `@` is email, otherwise phone. A User has at most one active TenantMembership. |
| **Tenant** | A teacher's workspace and data-isolation boundary. | One owner in Release 1. Academic records and subscription belong to this workspace. |
| **TenantMembership** | The relationship granting a User access to a Tenant. | Carries membership type (`Owner`, `Assistant`), status, and permission assignments. At most one active membership per User. |
| **Role** | A named bundle of permissions, such as Attendance Assistant or General Assistant. | Preset roles can be customized through permission assignments. |
| **Permission** | A specific allowed action or capability. | Must be checked by the server/API; hiding UI controls is not authorization. |
| **AssistantInvitation** | A single-use invitation allowing an assistant to activate access to a teacher's Tenant. | Tied to a phone and teacher; random code; 24-hour expiry; rate-limited; invalid after use. A Teacher account cannot redeem it. |
| **AssistantGroupAssignment** | A time-bounded assignment of an Attendance Assistant to a Group. | Effective dates, assigning membership, Tenant-scoped. Does not grant permissions by itself. |
| **PlatformAdmin** | A platform-level operator identity/role with administrative capabilities. | Separate from ordinary teacher Tenant membership; MFA required; separate routes/policies. |
| **Support Operator** | A future limited support role. | Outside Release 1. |

### 4.2 Academic management

| Term | Definition | Ownership / notes |
| :--- | :--- | :--- |
| **Student** | The long-lived profile of a learner managed by a teacher. | Tenant-owned. Required name; optional phone, grade/stage, registration date, notes, and guardian contact. Has a generated Tenant-unique code. Status: `Active`, `Inactive`. |
| **StudentGuardian** | Optional contact details for one parent/guardian associated with a Student. | One guardian contact maximum in Release 1; name and phone are optional; no parent login. Formerly `ParentInfo`. |
| **SubjectCatalog** | The platform-managed list of predefined subjects. | Shared reference data. Teachers select from it; teachers do not delete catalog entries. |
| **TenantSubject** | A subject made available to a specific Tenant. | Created by selecting a predefined subject or adding a custom subject. A Group references exactly one TenantSubject. `IsPrimary` marks the Tenant's primary subject. |
| **AcademicYear** | A Tenant-scoped academic period. | Each Group belongs to one AcademicYear. Students persist across academic years. Historical Groups are archived, not deleted. |
| **Group** | A teacher-managed cohort of students for one subject, stage/grade, academic year, and learning purpose. | Tenant-owned. Types: Main, Review, Makeup. Status: Draft, Active, Paused, Archived. Name is optional. |
| **Enrollment** | A time-bounded record of one Student's participation in one Group. | Tenant-owned relationship/history. Re-enrollment creates a new record; prior records are retained. |

### 4.3 Scheduling and attendance

| Term | Definition | Ownership / notes |
| :--- | :--- | :--- |
| **GroupSchedule** | A recurring timetable rule for a Group. | A Group may have multiple weekly meeting rules. Editing the rule affects future generation only, not historical Sessions. |
| **Session** | One actual lesson occurrence on a specific date and time. | May be generated from a schedule or created as an extra session. Its state is Scheduled, OpenAttendance, Closed, or Cancelled. |
| **Planned start / end** | `StartsAtUtc` / `EndsAtUtc` on a Session. | The planned schedule. Planned start is the reference for late calculation. |
| **AttendanceOpenedAtUtc** | When the teacher actually opens attendance. | Operational data, not the late baseline. |
| **LateGrace** | The grace period after planned start before a check-in is `Late`. | Tenant `DefaultLateGraceMinutes`; Group `LateGraceMinutesOverride` takes precedence. |
| **Attendance** | The attendance outcome for one Student in one Session. | At most one current record per Student per Session. Status: Present, Late, Absent, or Excused. Changes are traceable. |
| **AttendanceType** | Whether attendance is the Student's regular Group or a makeup visit. | `Regular`, `Makeup`. |
| **Makeup attendance** | A Student from Group A attending a Session in Group B under the same Tenant and same Subject. | References the original Enrollment and the host Session. `OriginalSessionId` is optional. |
| **OriginalSession** | The missed Session a makeup attendance relates to, when known. | Optional. If supplied, must belong to the original Enrollment's Group. |
| **SessionTimeChange** | Audited record of a Session time edit. | Old/new start and end, actor, timestamp, reason. |
| **QrToken** | A random, unguessable token used to identify a Student's QR card. | Separate from Student identity. Can be revoked or replaced; a replacement invalidates the previous token. Reprinting the same token depends on the approved storage strategy. Never stored plaintext. Hash-only vs encrypted reprint is unresolved. |

### 4.4 Student payments

| Term | Definition | Ownership / notes |
| :--- | :--- | :--- |
| **StudentPaymentStatus** | A `Paid`/`Unpaid` tracking flag for a Student in a Group for a calendar month or a Session. | No amounts, balances, installments, receipts, or accounting. |
| **PaymentCycle** | The Group-level tracking mode. | `Monthly` or `PerSession`; required. No `None`. |
| **Monthly cycle** | One status per Student + Group + calendar month. | Include Students whose Enrollment overlaps the month. Default `Unpaid`. No prorating. |
| **PerSession cycle** | One status per Student + Group + Session. | Generate when attendance opens for expected Students. Cancelled Sessions generate none. Default `Unpaid`. |
| **StudentPaymentStatusHistory** | Append-only history of payment-status changes. | Previous status, new status, actor membership, timestamp, optional reason. |

### 4.5 Platform and governance

| Term | Definition | Ownership / notes |
| :--- | :--- | :--- |
| **Subscription** | The Tenant's commercial entitlement to use the SaaS platform. | One subscription per Tenant in Release 1. Status: Trial, Active, GracePeriod, ReadOnly. |
| **TenantAccessState** | The effective access state enforced by authorization. | `Full`, `ReadOnly`, `Suspended`. Precedence: Suspended > ReadOnly > Full. |
| **TenantSuspension** | A separate account-level suspension record. | Types: `Admin`, `OwnerPause`. Reason and audit required. Release 1 default: login denied. |
| **PlatformPaymentRecord** | A record of a payment made by the teacher to the SaaS platform. | Not a student payment record. Initially verified and activated manually. |
| **SubscriptionEvent** | A subscription lifecycle operation, such as activation, renewal, extension, or state change. | Release 1 records lifecycle changes in `AuditLog`; there is no separate `SubscriptionEvent` table. |
| **SupportAccessGrant** | A limited authorization allowing a Platform Admin to access a Tenant's data for a specific purpose. | Requires explicit teacher consent, a reason, an expiry, and audit logging. |
| **AuditLog** | An immutable-style history of important actions and changes. | Captures actor, time, action, target, and relevant before/after values; secrets and unnecessary PII must not be recorded. |

---

## 5. Conceptual Relationships

The cardinalities below describe the intended business relationships. Exact foreign keys, optionality at the column level, and uniqueness constraints are finalized in the ERD.

| Relationship | Expected cardinality | Meaning |
| :--- | :--- | :--- |
| **User - TenantMembership** | User 1 : 0..N historical; at most 1 active | A User may have historical memberships, but only one active membership. |
| **Tenant - TenantMembership** | Tenant 1 : 1..N | A Tenant has an owner membership and may have assistant memberships. One owner is allowed in Release 1. |
| **User - Tenant (owner)** | User 1 : 0..1 | A User owns at most one Tenant. |
| **Tenant - Student** | Tenant 1 : 0..N Students | Each Student belongs to exactly one Tenant. |
| **Student - StudentGuardian** | Student 1 : 0..1 Guardian | A Student may have no guardian details or one optional guardian contact. |
| **SubjectCatalog - TenantSubject** | Catalog item 1 : 0..N TenantSubject references | A predefined item can be selected by many Tenants. Custom TenantSubjects have no catalog item. |
| **Tenant - TenantSubject** | Tenant 1 : 1..N TenantSubjects | A Tenant has one primary subject by default and may add additional subjects. |
| **Tenant - AcademicYear** | Tenant 1 : 0..N AcademicYears | Academic years are Tenant-scoped; at most one current year. |
| **AcademicYear - Group** | AcademicYear 1 : 0..N Groups | Each Group belongs to exactly one AcademicYear. |
| **TenantSubject - Group** | TenantSubject 1 : 0..N Groups | Each Group references exactly one subject available to its Tenant. |
| **Tenant - Group** | Tenant 1 : 0..N Groups | Each Group belongs to exactly one Tenant. |
| **Student - Enrollment** | Student 1 : 0..N Enrollments | A Student can have multiple historical and active group enrollments. |
| **Group - Enrollment** | Group 1 : 0..N Enrollments | A Group can have multiple students over time; each Enrollment references one Group. |
| **Group - GroupSchedule** | Group 1 : 0..N schedules | A Group may have multiple recurring weekly schedule rules. A Draft Group may have none. |
| **Group - Session** | Group 1 : 0..N Sessions | Each Session belongs to one Group; sessions may be scheduled, extra, or cancelled. |
| **Session - Attendance** | Session 1 : 0..N records | Each Attendance refers to one host Session. |
| **Student - Attendance** | Student 1 : 0..N records | Each Attendance refers to one Student; uniqueness is per Student and Session. |
| **Enrollment - Attendance** | Enrollment 1 : 0..N records | Attendance references the original Enrollment; makeup may use a different host Session. |
| **Session - OriginalSession (makeup)** | Session 1 : 0..N makeup records | Optional missed Session for a makeup attendance. |
| **Student - QrToken** | Student 1 : 0..N token history | A Student may have a current token and historical revoked/replaced tokens. |
| **Group - StudentPaymentStatus** | Group 1 : 0..N statuses | Monthly or per-session status. |
| **Student - StudentPaymentStatus** | Student 1 : 0..N statuses | A Student's payment-status history across Groups. |
| **StudentPaymentStatus - History** | Status 1 : 0..N history records | Append-only change history. |
| **Tenant - Subscription** | Tenant 1 : 1 Subscription (Release 1) | The subscription is owned by the Tenant, not by an individual assistant User. |
| **Subscription - PlatformPaymentRecord** | Subscription 1 : 0..N records | A subscription may have multiple renewal/payment records. |
| **Tenant - TenantSuspension** | Tenant 1 : 0..N records; at most 1 active | Suspension is separate from billing. |
| **Tenant - SupportAccessGrant** | Tenant 1 : 0..N grants | Purpose-bound, time-limited support access. |
| **TenantMembership - AssistantGroupAssignment** | Membership 1 : 0..N assignments | Scopes Attendance Assistants to Groups. |
| **Group - AssistantGroupAssignment** | Group 1 : 0..N assignments | Assignment targets a Group. |
| **Tenant - AuditLog** | Tenant 1 : 0..N logs | Tenant activities are attributable and auditable. Platform-level actions may also be logged. |

### 5.1 Relationship notes
* `Enrollment` is the historical bridge between `Student` and `Group`. A Student's subject is derived through the Group referenced by an Enrollment; it is not stored as an independent Student subject.
* `Attendance` links an `Enrollment` and a host `Session`. The system must validate that the Student has an eligible Enrollment in the Session's Group for `Regular` attendance, or the same Tenant/Subject for `Makeup` attendance.
* A `GroupSchedule` describes a recurrence pattern. It is not itself an attendance-bearing lesson and should not be used as the historical record of a held class.
* `StudentGuardian` is deliberately limited to one optional contact. Supporting multiple guardians or parent accounts would require a later domain change.
* `PlatformPaymentRecord` records teacher-to-platform payments only. `StudentPaymentStatus` records `Paid`/`Unpaid` only; it is not a money ledger.
* A `TenantSuspension` does not change `Subscription.Status`. A `Subscription` reaching `ReadOnly` does not create a suspension.

---

## 6. Core Business Rules

### 6.1 Tenant and access rules
* Every teacher-owned operational record must be associated with exactly one Tenant.
* A User can access a Tenant only through a valid membership or an explicitly granted platform support path.
* A User has at most one active TenantMembership and owns at most one Tenant. There is no multi-tenant switching in Release 1.
* An Assistant belongs to one Teacher/Tenant only. A Teacher account cannot redeem an Assistant invitation. An Assistant cannot create or own a Tenant through the invitation flow.
* The Tenant has one owner in Release 1. Assistants cannot change ownership, manage the subscription, or grant themselves permissions.
* Revoking an Assistant removes access immediately while preserving historical actor attribution.
* Permissions are enforced server-side. Every operation must validate both the actor's permission and the record's Tenant boundary.
* Login accepts email or phone plus password. Email/phone verification and OTP are not required in Release 1. Email is trimmed and normalized to uppercase; Egyptian mobile numbers entered in common formats are validated for Egyptian mobile format and length and normalized to digits-only international form with country code `20` and no `+` (e.g. `201012345678`). Login input containing `@` is classified as email; otherwise it is normalized as a phone number. Uniqueness applies to normalized values via the approved partial unique indexes, and duplicate/conflict responses are stable and non-enumerating. Changing sensitive contact information requires current-password confirmation and does not add a new refresh-token revocation reason.
* Tenant context is resolved from the authenticated User's single active membership. A client-supplied `TenantId` is never trusted without server-side validation.

### 6.2 Student and enrollment rules
* A Student must have a name. Other profile details are optional.
* `StudentCode` is generated automatically and is unique within its Tenant. It is stable and is not reused after a record is removed.
* A phone number is not a unique identifier. Duplicate names or phone numbers trigger warnings/review; they must not cause automatic merging.
* A Student may exist without any current Enrollment and can remain `Active` in that state.
* Each new participation in a Group creates a new Enrollment. Ending or transferring an Enrollment never overwrites its historical dates or prior group.
* When a Student moves to another Group, the previous Enrollment is ended with a suitable outcome (typically `Transferred`) and a new `Active` Enrollment is created.
* Multiple active Enrollments in groups of the same subject are allowed with a warning; the product must not silently block legitimate main/review/makeup arrangements.
* Student deactivation is an explicit operation: mark the Student `Inactive`, end active Enrollments at the effective date, preserve Enrollment and Attendance history, and record actor, date, and reason. Reactivation does not reopen old Enrollments.
* The Student lifecycle is `Active`/`Inactive` only. `Archived` is not a Release 1 Student status.
* Hard deletion is permitted only when no operational/history records exist. Audit history is retained by value and does not block a permitted hard delete. Otherwise use `Inactive`.

### 6.3 Subject, academic-year, and group rules
* A Tenant has one Primary Subject by default and may add additional subjects. `TenantSubject.IsPrimary` enforces at most one primary subject per Tenant.
* Teachers choose from the platform `SubjectCatalog` or create Tenant-specific custom subjects.
* Each Group references exactly one `TenantSubject` and exactly one `AcademicYear`.
* A Group's subject or AcademicYear may be changed only while the Group has no Enrollments and no Sessions. Once used, create a new Group for a different subject/year.
* A predefined platform subject cannot be deleted by a teacher. A `TenantSubject` that is in use is archived rather than deleted.
* Group types are `Main`, `Review`, and `Makeup`; `Main` is the default. A Group can be created before students are enrolled.
* A Group may exist as `Draft` without a schedule. Recurring Session generation requires at least one active `GroupSchedule`.
* Group name is optional. A display label may be generated from subject, stage/grade, type, and academic year.
* Group capacity is advisory in Release 1. Reaching the maximum produces a warning; it does not automatically block enrollment.
* Groups can be paused/resumed or archived while preserving Sessions, Enrollments, and attendance history.
* Historical Groups are archived, not deleted, when an academic year ends.

### 6.4 Scheduling and Session rules
* A Group may have multiple weekly recurring schedule rules.
* A Session is one dated occurrence. It can be generated from a `GroupSchedule` or created as an extra Session.
* Changing a recurring schedule affects future Session generation only. Historical Sessions remain unchanged.
* Rescheduling one occurrence changes only that Session; it does not rewrite the recurring schedule.
* Cancelling a Session preserves its record and excludes it from counts of lessons held and normal attendance-rate denominators.
* Session states are `Scheduled`, `OpenAttendance`, `Closed`, and `Cancelled`. Attendance capture by QR is available only while attendance is open.
* Cancellation and rescheduling are allowed only while `Scheduled`. Once attendance opens, the Session cannot be cancelled through the normal flow.
* After attendance opens, time changes require an audited operation and must not silently rewrite attendance history.
* Attendance is not recorded without a Session. If an additional lesson is needed, create an extra Session first.
* Sessions that remain open are flagged for attention; the system does not silently auto-close them.
* `StartsAtUtc` and `EndsAtUtc` are the planned schedule. `AttendanceOpenedAtUtc` is when attendance actually opens. Do not add `ActualStartedAtUtc` without a concrete product requirement.
* Session-time edits record before/after start and end, actor, timestamp, and reason. Existing Attendance statuses are not recalculated automatically.
* Closing attendance is idempotent and protected by concurrency control. Unrecorded expected Students are proposed as `Absent` and must be reviewed/confirmed.

### 6.5 Attendance and QR rules
* Attendance statuses are `Present`, `Late`, `Absent`, and `Excused`.
* There is at most one current Attendance Record per Student per Session. Repeated QR scans are rejected with an "already registered" response.
* `Late` is calculated from planned Session start plus the applicable grace period. The Tenant has `DefaultLateGraceMinutes`; a Group may override with `LateGraceMinutesOverride`. Manual override is permitted and auditable.
* A QR scan displays the Student's name before attendance is recorded; the operator confirms the match.
* At session close, students without an attendance outcome are proposed as `Absent`. The operator reviews and confirms before finalization.
* An authorized teacher or assistant may correct attendance after Session closure. The change is logged with actor, timestamp, before/after values, and a reason where required.
* Attendance reports must be able to show the current result and the history of edits.
* Regular attendance requires the Enrollment's Group to match the Session's Group.
* Makeup attendance requires the same Tenant and same Subject; it references the original Enrollment and the host Session. `OriginalSessionId` is optional and, if supplied, must belong to the original Enrollment's Group.
* Makeup records in Release 1 are created by check-in and may be `Present` or `Late`. `Absent`/`Excused` makeup requires an expected-makeup booking model, which is not in Release 1.
* No unrestricted cross-subject or cross-tenant attendance.

### 6.6 QR token rules
* Each Student can have a personal QR card; the Student does not need an account or device.
* The QR contains a random, unguessable token, not the Student database ID or sensitive personal data.
* Reprinting a card may reuse the current token only if the approved storage strategy supports reprint (`DEF-02`). Until that decision, issue a replacement token and revoke the previous one.
* A token may be revoked if a card is lost or compromised. Manual attendance remains available as a fallback.
* The QR token identifies a Student record; it is not proof that the person holding the card is the Student.
* QR tokens are never stored in plaintext. Hash-only versus encrypted storage/reprinting is unresolved until the security design is finalized.

### 6.7 Student payment rules
* Payment tracking is `Paid`/`Unpaid` only. No amounts, balances, installments, partial payments, arrears, receipts, expenses, accounting, or financial transactions.
* Payment tracking is Group-level. `PaymentCycle` is `Monthly` or `PerSession`; there is no `None`.
* Monthly: one status per Student + Group + calendar month. Include a Student when their Enrollment overlaps the month. New status defaults to `Unpaid`. No prorating. Transfer preserves the old Group's history and creates the new Group's status. Rejoining the same Group in the same month reuses the existing status.
* PerSession: one status per Student + Group + Session. Include Students expected to attend based on Enrollment dates. Generate when attendance opens. Cancelled Sessions must not generate statuses. New status defaults to `Unpaid`.
* `StudentPaymentStatusHistory` records previous status, new status, actor membership, timestamp, and optional reason.
* The Owner can manage payment statuses. Assistants need explicit `student_payments.manage`. Attendance Assistant has no payment access by default.
* Read-only accounts can view and export payment statuses but cannot modify them. Automatic generation pauses during ReadOnly and reconciles only current/future periods after renewal.
* Payment status never gates attendance, academic access, reports, or promotion.
* Cross-group makeup payment rules are outside Release 1. Do not invent a makeup payment rule.

### 6.8 Subscription, access, and suspension rules
* Subscription status is `Trial`, `Active`, `GracePeriod`, or `ReadOnly`. There is no `Cancelled` status in Release 1.
* Tenant access state is `Full`, `ReadOnly`, or `Suspended`. Precedence: `Suspended` > `ReadOnly` > `Full`.
* Suspension is separate from billing. `TenantSuspension` types are `Admin` and `OwnerPause`; both require a reason and audit. Release 1 default: a suspended Tenant is denied login for all Tenant members.
* Read-only is entered after the 7-day GracePeriod. The allowed/blocked matrix is defined in section 9.2.
* Early renewal extends from the current expiry date. Renewal during GracePeriod extends from the prior expiry date. After ReadOnly, a new period starts from the payment verification date.
* Automatic Session generation and automatic payment-status generation pause during ReadOnly. On renewal, reconcile only current/future periods; never backfill historical read-only periods and never create duplicate Sessions.
* Billing state, access state, suspension, and membership revocation are separate dimensions. Do not conflate them.

---

## 7. Entity Lifecycles

### 7.1 Student lifecycle
`Created` $\rightarrow$ `Active` $\leftrightarrow$ `Inactive`

A Student profile persists independently of group membership. Deactivation is an explicit operation that ends active Enrollments at the effective date and preserves history. Reactivation is possible but does not reopen old Enrollments. `Archived` is not a Release 1 Student status. Hard deletion is restricted to records with no operational history; audit history does not block a permitted hard delete.

### 7.2 Enrollment lifecycle
`Created (Active)` $\rightarrow$ `Completed` | `Withdrawn` | `Transferred`

Each Enrollment is a distinct participation period in one Group. A student moving groups ends the old Enrollment and creates a new one. Returning to a previously attended Group creates another new Enrollment rather than reopening an old record.

| Status | Meaning | Typical use |
| :--- | :--- | :--- |
| **Active** | The student is currently enrolled in this Group. | Current membership. |
| **Completed** | The student completed the Group's course/period. | End of planned participation. |
| **Withdrawn** | The student left without completing. | Student or teacher ends participation, including deactivation. |
| **Transferred** | The student moved to another Group. | Old record ends; a new Enrollment is created. |

### 7.3 Group lifecycle
`Created (Draft)` $\rightarrow$ `Active` $\leftrightarrow$ `Paused` $\rightarrow$ `Archived`

A Group may be created empty and as a Draft without a schedule. It becomes Active when ready; recurring generation requires a valid schedule. Pausing temporarily stops normal operation without deleting its history. Archiving removes it from ordinary active views while keeping prior Enrollments, Sessions, and Attendance Records available for reporting. Historical Groups are archived, not deleted.

### 7.4 Session lifecycle
`Scheduled` $\rightarrow$ `OpenAttendance` $\rightarrow$ `Closed` *(or `Scheduled` $\rightarrow$ `Cancelled`)*

Opening attendance is an explicit teacher/assistant action. The operator records attendance using QR or manual search/list selection. Closing attendance triggers a review of students without outcomes and proposes `Absent` for confirmation. A cancelled Session remains in the system but is excluded from held-lesson reporting. Cancellation is only allowed while `Scheduled`; once attendance opens, the Session cannot be cancelled.

### 7.5 Attendance lifecycle
`No record` $\rightarrow$ `Present` | `Late` | `Absent` | `Excused` $\rightarrow$ `Corrected outcome (audited)`

A record may be created by QR confirmation, manual entry, or the absence-finalization step. Later corrections update the current outcome while preserving a history of the change. The model distinguishes the current attendance status from the audit history of how it changed. Makeup records are created by check-in and are `Present` or `Late` in Release 1.

### 7.6 QR token lifecycle
`Issued` $\rightarrow$ `Active` $\rightarrow$ `Revoked` / `Replaced`

Printing another copy may reuse the current token if the approved storage strategy supports reprint. A compromised or lost token can be revoked and replaced. Only the current valid token is accepted for QR attendance. Hash-only vs encrypted reprint is unresolved.

### 7.7 Subscription and access lifecycle
`Trial` $\rightarrow$ `Active` $\rightarrow$ `GracePeriod` $\rightarrow$ `ReadOnly`

The effective `TenantAccessState` is `Full` during Trial/Active/GracePeriod, `ReadOnly` after grace, and `Suspended` when a suspension is active. A suspension can occur at any subscription stage and takes precedence. Lifting a suspension recomputes the access state from the subscription.

### 7.8 Student payment status lifecycle
`No status` $\rightarrow$ `Unpaid` $\rightarrow$ `Paid` $\leftrightarrow$ `Unpaid`

Creation defaults to `Unpaid`. Changes append to `StudentPaymentStatusHistory`. Monthly statuses persist for the calendar month; PerSession statuses persist for the Session. Status is a tracking flag, not a financial transaction.

---

## 8. Roles, Permissions, and Tenant Boundaries

### 8.1 Access model
Use one authentication system for Teachers, Assistants, and Platform Admins, but keep platform-level authorization separate from TenantMembership roles. A User's effective Tenant context is determined by their single active `TenantMembership` and permissions after authentication. Separate routes or screens may improve the experience, but they do not create separate identity systems or bypass authorization.

| Role / profile | Typical capabilities | Restricted capabilities |
| :--- | :--- | :--- |
| **Tenant Owner (Teacher)** | Full operational control of the Tenant; manages assistants, assignments, students, groups, schedules, attendance, payment statuses, reports, and subscription. | Platform-level administration remains separate. |
| **Attendance Assistant** | Attendance operations and limited viewing of assigned Groups and relevant Sessions. | No subscription management, payment access by default, or ownership control. |
| **General Assistant** | Operational student, group, session, attendance, and payment-status tasks as explicitly permitted. | No ownership, subscription, or unrestricted administrative access. |
| **Custom Assistant Role** | A teacher-defined combination of permissions based on preset roles. | Cannot grant permissions beyond the owner's allowed policy. |
| **Platform Admin** | Platform account/subscription operations, suspension, support access, and platform metrics. | Tenant data access for support requires a specific temporary consent grant. MFA required. |

### 8.2 Assistant invitation and assignment
1. The teacher enters the assistant's phone number and creates an invitation.
2. The platform generates a random, single-use invitation code tied to that teacher and phone number.
3. The code expires after 24 hours, is rate-limited, and becomes invalid after use.
4. The assistant activates through the assistant activation flow and creates a password.
5. The invitation must not be usable to create a Teacher/Tenant owner account.
6. The teacher may assign an Attendance Assistant to specific Groups with effective dates. The assignment scopes access but does not grant permissions by itself.
7. General Assistants follow explicit permissions and are not automatically scoped by assignments.
8. The teacher controls assignments. Assignments never override Tenant isolation.

### 8.3 Tenant isolation requirements
* All tenant-scoped reads and writes must include an authorized Tenant context.
* Never trust a `TenantId` supplied by the client without validating membership and record ownership.
* Background jobs, exports, reports, QR lookup, and read models must apply the same Tenant scoping as normal API requests.
* Platform support access is a separate, explicit path and must validate the `SupportAccessGrant`'s purpose, actor, tenant, and expiry.
* Assistant revocation must take effect immediately for subsequent requests; audit history remains intact.
* A User has at most one active membership; a Tenant has one owner; a User owns at most one Tenant.

### 8.4 Permission catalog (minimum)
* `students.view`, `students.manage`
* `groups.view`, `groups.manage`
* `sessions.view`, `sessions.manage`
* `attendance.view`, `attendance.record`, `attendance.correct`
* `assistant_assignments.view`, `assistant_assignments.manage`
* `student_payments.view`, `student_payments.manage`
* `reports.view`, `exports.create`
* `assistants.manage`
* `settings.manage`

Effective permission = role permissions + explicit grants - explicit denies. Explicit deny wins.

---

## 9. Subscription, Access, and Platform Operations

### 9.1 Subscription model
Subscription belongs to the Tenant. Assistants use the same Tenant entitlement and do not hold separate platform subscriptions. There are no student subscriptions or student fee ledgers in Release 1.

`Trial` $\rightarrow$ `Active` $\rightarrow$ `GracePeriod` $\rightarrow$ `ReadOnly`

A 14-day trial starts at account creation and the teacher can use the product immediately without a card. A 7-day grace period follows paid subscription expiry; after grace, the Tenant becomes read-only and its data is retained. Early renewal extends from the current expiry date; renewal during grace extends from the prior expiry date; renewal after read-only starts from the payment verification date. Platform admins may manually activate or extend an account, with the operation logged.

| Item | Approved Release 1 behavior |
| :--- | :--- |
| **Plan** | One plan; EGP 99 per month. No tier matrix in the MVP. |
| **Trial** | 14 days; begins at account creation; no payment card; immediate access. |
| **Grace** | 7 days after subscription expiry. |
| **Post-grace** | Read-only access; preserve data. |
| **Renewal** | Active: add one month to current expiry. Grace: add one month from prior expiry. ReadOnly: new period from payment verification date. |
| **Manual payment** | Teacher sends proof through WhatsApp; platform operation verifies and activates manually. Payment gateway is deferred. |
| **Admin adjustment** | Platform Admin may activate or extend trial/subscription with reason, duration, actor, and audit history. |
| **Founding customers** | First 15 founding customers receive personal onboarding and a fixed EGP 99/month rate while continuously subscribed. |
| **Cancelled status** | Not in Release 1. No cancellation workflow is approved. |

### 9.2 Read-only access matrix
Read-only is an entitlement/access state, not data deletion and not a subscription payment status.

**Allowed:**

* Login.
* View dashboard.
* View students, groups, sessions, and attendance history.
* View reports.
* Export data.
* View student payment statuses.
* View subscription and platform payment history.
* Renew subscription.
* Contact support.

**Blocked:**

* Create, edit, or delete students.
* Create, edit, or archive groups.
* Create or modify enrollments.
* Create, reschedule, or edit sessions.
* Open or modify attendance.
* Issue, revoke, or reissue QR tokens.
* Modify student payment statuses.
* Add, remove, or modify assistants.
* Change operational settings.

Assistants inherit the read-only restrictions and can only view data allowed by their existing permissions. Automatic session generation and payment-status generation pause during ReadOnly. On renewal, reconcile only current/future periods; do not backfill historical read-only periods and do not create duplicate Sessions.

### 9.3 Platform administration
* The Platform Admin dashboard tracks teachers, trial accounts, active subscriptions, accounts expiring soon, platform-level student totals, recent renewals/payments, and accounts needing attention.
* Platform Admin can manually activate, renew, or extend subscriptions/trials. Every change must include an actor and be auditable.
* Platform Admin is a separate platform-level principal with MFA. It is never a TenantMembership role.
* A teacher may self-pause their account. This is a `TenantSuspension` of type `OwnerPause`; login is denied, data is retained, and reactivation requires support after ownership verification.
* The platform may suspend an account for abuse with a reason and preserved records. Release 1 default: suspended Tenants are denied login for all Tenant members.
* Support access requires an explicit, purpose-bound, time-limited `SupportAccessGrant` from the Teacher and is fully audited. Support Operator is outside Release 1.
* The final retention period and deletion workflow remain subject to legal/privacy review; the previously discussed 90-day post-cancellation period is not a finalized rule.

---

## 10. Student Payment Tracking

### 10.1 Boundary
The feature tracks a status only. It does not process or record actual money. There are no amounts, balances, installments, partial payments, arrears, receipts, expenses, accounting entries, or financial transactions.

### 10.2 Payment cycles
Each Group has a required `PaymentCycle`: `Monthly` or `PerSession`. There is no `None` cycle.

| Cycle | Scope | Inclusion | Generation | Default |
| :--- | :--- | :--- | :--- | :--- |
| **Monthly** | Student + Group + calendar month | Enrollment overlaps the month | When the month is first accessed or by an idempotent background job | `Unpaid` |
| **PerSession** | Student + Group + Session | Expected to attend based on Enrollment dates | When attendance opens | `Unpaid` |

### 10.3 Monthly rules
* One status per Student + Group + calendar month.
* No prorating for mid-month enrollment, transfer, or deactivation.
* Transfer: old Group's history remains; new Group gets its own status.
* Rejoin the same Group in the same month: reuse the existing status.
* A deactivated Student keeps statuses for months whose Enrollment overlapped; no new months after deactivation.

### 10.4 PerSession rules
* One status per Student + Group + Session.
* Include Students expected to attend based on Enrollment dates.
* Generate when attendance opens. A Session cancelled while `Scheduled` never generates statuses.
* Cancelled Sessions are excluded.
* Extra Sessions follow the same rule when attendance opens.

### 10.5 History and permissions
* `StudentPaymentStatusHistory` records previous status, new status, actor membership, timestamp, and optional reason.
* Owner can manage payment statuses.
* Assistants need explicit `student_payments.manage`.
* Attendance Assistant has no payment access by default.
* Read-only accounts can view and export payment statuses but cannot modify them.
* Payment status never gates attendance, academic access, reports, or promotion.

### 10.6 Makeup boundary
Cross-group makeup payment behaviour is outside Release 1. Do not create a payment status in the host Group for a makeup attendance. A specific product decision is required before any makeup payment rule is implemented.

---

## 11. Auditability, Security, and Data Integrity

### 11.1 Audit log minimum fields

| Field | Purpose |
| :--- | :--- |
| **TenantId (where applicable)** | Identifies the workspace in which the action occurred. |
| **ActorUserId / ActorMembershipId / PlatformAdminUserId** | Identifies who performed the action. |
| **Action** | Names the operation, such as `StudentUpdated` or `StudentPaymentStatusChanged`. |
| **EntityType and EntityId** | Identifies the affected domain record. `EntityId` is a value, not a foreign key. |
| **Timestamp** | Records when the action occurred. |
| **Before / After** | Captures relevant changed values for traceability; redacted. |
| **Reason** | Required for selected sensitive operations, such as manual subscription extension, suspension, support access, and post-close attendance edits. |
| **Correlation / request reference** | Recommended for tracing related operations across logs and requests. |

### 11.2 Events that must be auditable
* Student creation, profile changes, deactivation, and permitted deletion.
* Enrollment creation, ending, transfer, and group movement.
* Group subject, AcademicYear, PaymentCycle, or schedule changes; Session rescheduling/cancellation and Session time edits.
* Attendance changes, especially any correction after Session closure.
* Student payment-status changes and history.
* Assistant invitation, permission changes, membership revocation, assignment changes, and access recovery.
* QR token issue, revocation, and replacement.
* Subscription activation, renewal, extension, manual payment verification, grace/read-only transitions, suspension, and access-state changes.
* Support access grants and all support access activity.

### 11.3 Security and integrity expectations
* Never store passwords, raw invitation codes, QR secrets, access/refresh tokens, or other authentication secrets in `AuditLog` before/after payloads.
* Use unpredictable invitation and QR tokens; apply expiry, single-use, and rate-limit controls where specified.
* Protect tenant boundaries at the application/service layer and reinforce critical invariants with database constraints where feasible.
* Protect concurrent attendance operations from duplicate records using a database-enforced uniqueness strategy and safe conflict handling.
* Use optimistic concurrency or an equivalent mechanism where concurrent updates could overwrite important state.
* Keep a manual attendance path available when camera/QR scanning is unavailable.
* Account recovery is manual in Release 1 through support after ownership verification (approved `DEF-08` / `DEF-T06` policy). Support resets the password only and revokes all active refresh tokens after reset. The action must be recorded with an individually attributable Platform Admin/support operator identity in `audit_logs.platform_admin_user_id`; anonymous or shared actors are prohibited. No contact restoration, OTP, automated reset, messaging automation, public recovery endpoint, or new internal recovery tooling is included; public registration remains gated until the approved SOP and required operator identity are available.
* Audit records are append-only and access-controlled. Secrets and unnecessary PII are redacted.

---

## 12. Approved Decision Register

This register records the decisions explicitly approved during domain modeling. IDs are stable references for future discussions and change tracking. The canonical cross-document register is `docs/governance/DECISION-REGISTER.md`; where a newer decision changes wording, the newer decision controls.

| ID | Decision | Approved rule | Canonical reference |
| :--- | :--- | :--- | :--- |
| **D-138** | Teacher subject model | Each Tenant has one Primary Subject by default and may add other subjects. Each Group references exactly one subject; a Student's subject is derived through the Group/Enrollment relationship. | ACA-03 |
| **D-139** | Subject catalog strategy | Use a hybrid catalog: shared predefined subjects plus Tenant-specific custom subjects. | — |
| **D-140** | Parent/guardian information | One optional guardian contact per Student; name and phone are optional; no parent account or portal in Release 1. Canonical entity: `StudentGuardian`. | ACA-04 |
| **D-141** | Student and Enrollment lifecycle | One persistent Student profile per Tenant. Every participation in a Group is a separate Enrollment; ending and rejoining creates a new Enrollment record. | DATA-01 |
| **D-142** | Student code | Generate an automatic code unique within the Tenant, stable across group moves, and never reused. Phone number is not unique. | DEF-23 |
| **D-143** | Student deletion | Use `Inactive` instead of hard deletion when related operational history exists. Hard deletion is allowed only when no operational/history records exist. `Archived` is removed. | SCOPE-08, DATA-02 |
| **D-144** | Group subject stability | A Group's subject or AcademicYear can be changed only before any Enrollments or Sessions exist. Once used, create a new Group. | ACA-01, ACA-03 |
| **D-145** | Subject archiving | Teachers cannot delete shared catalog subjects. A `TenantSubject` can be removed when unused or archived when referenced by historical/current groups. | — |
| **D-146** | Enrollment states | Use `Active`, `Completed`, `Withdrawn`, and `Transferred` to represent Enrollment lifecycle outcomes. | — |
| **D-147** | Schedule and Session separation | `GroupSchedule` represents recurrence; `Session` represents an actual dated occurrence. Schedule changes do not rewrite historical Sessions; future Sessions are generated progressively. | ATT-02 |
| **D-148** | Attendance states | Use `Present`, `Late`, `Absent`, and `Excused`. | — |
| **D-149** | Attendance record rules | At most one record per Student per Session. Do not pre-create attendance rows for every student at Session creation; create outcomes through capture or absence finalization. | ATT-02, ATT-05 |
| **D-150** | QR token lifecycle | Use a random, unguessable token separate from Student identity. Tokens can be revoked and replaced; replacement invalidates the prior token. Reprinting the same token depends on the approved storage strategy (`DEF-02`). Never store plaintext. | DATA-03 |
| **D-151** | Tenant ownership and subscription | One Tenant owner in Release 1. Subscription belongs to the Tenant and is shared by its authorized members. A User has at most one active membership and owns at most one Tenant. | MEM-01, SUB-01 |
| **D-152** | Ownership transfer | No self-service ownership transfer in Release 1. Exceptional cases are handled manually by support after verification. | — |
| **D-153** | Audit log | Maintain a central audit history for important operational, access, attendance, payment, subscription, and support events, including actor, time, target, and relevant before/after values. | DATA-04 |

---

## 13. Open Design Questions

> **IMPORTANT**  
> These are not rejected decisions. They are intentionally deferred because they require schema, security, operational, legal, or infrastructure design rather than additional product discovery.  
> Support access must remain consent-based and time-limited. The exact UX and data representation for capturing and revoking that consent will be specified during security and UX design.

| Area | Question / disposition | Status | Canonical reference |
| :--- | :--- | :--- | :--- |
| **Group and Enrollment constraints** | Active overlap in the same Group is rejected by a PostgreSQL exclusion constraint. Same-subject duplication is a warning, not a block. Backdating validation details remain open. | Partially resolved | ATT/ERD; DEF-22 |
| **Database identity** | UUID primary keys are approved. `StudentCode` allocation remains open. | Partially resolved | ARCH-02; DEF-23 |
| **Subject catalog** | Who maintains the shared `SubjectCatalog`, how are duplicate/alias subjects handled, and can catalog items be retired globally? | Open | DEF-21 |
| **GroupSchedule recurrence** | How are schedule versions, effective dates, timezone, holidays, and generation horizon represented? | Open | DEF-06 |
| **Session generation** | What rolling horizon generates future Sessions, how are retries/idempotency handled, and how are schedule edits reconciled? | Open | DEF-06, ADR-004 |
| **Attendance concurrency** | Duplicate attendance is prevented by `UNIQUE (tenant_id, session_id, student_id)`; close is idempotent and protected by `xmin`; exact service locking is an implementation detail. | Resolved at model level | ATT-02, ATT-05, ERD |
| **Attendance history** | Stored in append-only `attendance_audit_logs` with actor and before/after values. | Resolved | DATA-04, ERD |
| **QR secret storage** | Is the raw QR token stored encrypted, or is only a one-way hash stored and compared during scan? How are token rotations handled? | Open | DEF-02 |
| **Tenant contact and login** | Normalization/uniqueness is resolved by `DEF-07`: trim/uppercase email; validate and normalize Egyptian mobile numbers to digits-only international form with country code `20` and no `+`; both identifiers may be supplied with at least one required; deterministic login classification (`@` = email); non-enumerating conflicts. Contact changes require current-password confirmation and add no refresh-token revocation reason. Account recovery is resolved by `DEF-08`: ownership-verified manual SOP only, password reset only, all active refresh tokens revoked, individual attribution via `audit_logs.platform_admin_user_id`; public registration remains gated until the approved SOP and operator identity are available. | Resolved (policy) | DEF-07, DEF-08 |
| **Archive and delete policy** | Student deactivation and hard-delete preconditions are defined. Retention duration and legal deletion exceptions remain open. | Partially resolved | DATA-01, DATA-02, DATA-05 |
| **Student cap** | The proposed 1,000-student cap is a safety/operational assumption, not a finalized pricing tier or approved hard limit. Confirm exact enforcement and exception policy. | Open | DEF-11 |
| **Subscription record design** | Persisted as `tenant_subscriptions`, `platform_payment_records`, and `tenant_suspensions`; renewal anchors are defined; lifecycle changes are audited. | Resolved | SUB-01..SUB-04, ERD |
| **Read-only permissions** | View/export/renew/support remain available; operational writes are blocked. | Resolved | SUB-02 |
| **Audit retention** | How long are audit records retained, who can search them, and how are sensitive payloads minimized? | Open | DATA-05, DEF-20 |
| **Backups and recovery** | Backup frequency, restoration objectives, retention, and restore testing are not defined in this domain document. | Open | DEF-13 |
| **System actor attribution** | Who is recorded as the actor when Sessions or Monthly payment statuses are generated automatically? | Open | DEF-24, DEF-T25 |

---

## 14. ERD Alignment Checklist

The ERD must preserve the approved business rules. This checklist records what the current ERD v2.0 must satisfy.

* Define tables/entities and decide which concepts are independent entities versus owned value objects or history records.
* Define all primary keys, foreign keys, nullability, unique constraints, check constraints, and delete behaviors.
* Ensure every tenant-owned table has an explicit and consistently enforced Tenant boundary (directly or through a validated ownership path).
* Define uniqueness for `StudentCode` within Tenant and for one `Attendance` per Student per Session.
* Model `SubjectCatalog` and `TenantSubject` so predefined and custom subjects can coexist without confusing ownership.
* Model `Student` and `Enrollment` separately so student profiles remain stable while participation history accumulates.
* Model recurring `GroupSchedule` separately from generated/extra `Session` records.
* Model `AcademicYear` and require each Group to reference one.
* Model `StudentPaymentStatus` and `StudentPaymentStatusHistory` for Monthly and PerSession cycles.
* Model `AssistantGroupAssignment` with effective dates and assigning membership.
* Model `TenantSubscription`, `TenantAccessState`, and `TenantSuspension` as separate concepts.
* Model `PlatformAdmin` separately from `TenantMembership`.
* Decide how Enrollment eligibility is validated when creating Attendance Records, including makeup.
* Decide persistence for attendance correction history and subscription lifecycle events.
* Define indexes for tenant-scoped search, `StudentCode`, phone lookup, group/session lists, and attendance reports.
* Define concurrency protection for QR attendance, manual attendance updates, payment-status upserts, and subscription renewal.
* Validate lifecycle transitions and deletion/archive rules with sample scenarios before implementing migrations.

### 14.1 Minimum scenario tests for the ERD

| Scenario | Expected invariant |
| :--- | :--- |
| **A student moves from Group A to Group B.** | Same Student record; old Enrollment ends as `Transferred`; new Enrollment is created; attendance history remains linked to the original Sessions. |
| **A student leaves and later returns to Group A.** | A new Enrollment is created; the historical Enrollment is not reopened or overwritten. |
| **A teacher adds a second subject.** | A `TenantSubject` is created/selected; existing Groups retain their original subject reference. |
| **A teacher tries to change a used Group's subject or AcademicYear.** | Operation is rejected; a new Group is required. |
| **Two devices scan the same QR in one Session.** | Only one Attendance Record exists; the second operation receives a safe duplicate response. |
| **A Session closes with students not yet marked.** | Missing outcomes are proposed as `Absent` and finalized only after operator review/confirmation. |
| **A student QR token is replaced.** | The new token becomes current; the old token is rejected; Student identity is unchanged. |
| **A Tenant subscription expires after grace.** | Tenant becomes read-only; existing academic data and history remain intact. |
| **An assistant is revoked.** | Subsequent access is denied; previous actions remain attributable to that User. |
| **Support accesses a teacher's data.** | An explicit, unexpired `SupportAccessGrant` is required; access is traceable in audit history. |
| **A student attends a makeup Session in another Group.** | Attendance references the original Enrollment and host Session; same Tenant and Subject are required. |
| **A per-session payment status is generated.** | It exists only for expected Students and only after attendance opens; a cancelled Session has none. |
| **A monthly payment status is generated mid-month.** | The Student is included if the Enrollment overlaps the month; no prorating. |
| **A read-only Tenant tries to modify data.** | The operation is rejected; view/export remain available. |
| **A suspended Tenant tries to log in.** | Login is denied for all Tenant members. |

---

## Appendix A. Status Reference

| Concept | Status values | Notes |
| :--- | :--- | :--- |
| **Student** | `Active`; `Inactive` | `Archived` is removed. |
| **Enrollment** | `Active`; `Completed`; `Withdrawn`; `Transferred` | One participation record in one Group. |
| **Group** | `Draft`; `Active`; `Paused`; `Archived` | `Draft` may have no schedule. |
| **Session** | `Scheduled`; `OpenAttendance`; `Closed`; `Cancelled` | A specific lesson occurrence. |
| **Attendance** | `Present`; `Late`; `Absent`; `Excused` | Current attendance outcome for a Student in a Session. |
| **AttendanceType** | `Regular`; `Makeup` | Makeup requires same Tenant and Subject. |
| **StudentPaymentStatus** | `Paid`; `Unpaid` | Default `Unpaid`. |
| **PaymentCycle** | `Monthly`; `PerSession` | No `None`. |
| **Subscription** | `Trial`; `Active`; `GracePeriod`; `ReadOnly` | No `Cancelled`. |
| **TenantAccessState** | `Full`; `ReadOnly`; `Suspended` | Effective access state. |
| **TenantSuspension** | `Admin`; `OwnerPause` | Separate from billing. |
| **TenantMembership** | `Active`; `Revoked` | At most one active membership per User. |
| **QrToken** | `Active`; `Revoked`; `Replaced` | Token validity lifecycle; replacement revokes the prior token. |
| **PlatformPaymentRecord** | `Pending`; `Verified`; `Rejected` | Only `Verified` activates/extends. |

---

## Appendix B. Scope Boundary

### B.1 Included in Release 1
* Teacher account and Tenant workspace.
* Assistant invitations, roles, permissions, and Group assignments.
* Student records, optional guardian contact, subject selection, primary subject, academic years, groups, and Enrollments.
* Recurring schedules, actual Sessions, extra Sessions, and cancellation/rescheduling under the approved lifecycle.
* QR and manual attendance, late calculation, attendance history, makeup attendance, and basic reports.
* Student payment tracking: `Paid`/`Unpaid`, Monthly or PerSession.
* Teacher subscription trial, manual payment verification, admin activation/extension, grace, read-only state, and suspension.
* Platform administration, temporary support access, and audit logging.

### B.2 Excluded from Release 1
* Student or parent accounts, parent portal, and student self-service.
* Student payment amounts, balances, installments, partial payments, arrears, receipts, expenses, or accounting.
* Online learning platform features, lesson/video hosting, and online course delivery.
* Automated WhatsApp messaging or external notification workflows.
* Complex center/academy branches, multi-tenant teacher switching, and self-service ownership transfer.
* Automated payment gateway integration.
* `ConsentRecord` technical model until legal review.
* Support Operator role.
* `Cancelled` subscription status.
* Student `Archived` status.

---

**END OF DOCUMENT**  
*This approved domain baseline is aligned with PRD v2.0, ERD v2.0, Architecture v1.0, and the Sprint 0 Decision Register. Any proposed change to an approved decision must be recorded explicitly with its rationale and impact.*
