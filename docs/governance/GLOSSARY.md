# Canonical Glossary

**Document:** Release 1 Canonical Glossary  
**Version:** 1.0  
**Date:** 14 December 2026  
**Status:** Approved — Release 1 baseline  
**Canonical for:** entity names, status values, terminology, and naming conventions

---

## 1. How to use this glossary

1. This glossary is the naming authority for product, domain, database, API, UI, and test vocabulary.
2. When a document uses a different spelling or casing for a listed term, the canonical form here wins.
3. Display labels may be localized (for example Arabic), but code, database values, API contracts, and tests use the canonical forms.
4. A new term or status requires a decision in `docs/governance/DECISION-REGISTER.md` before it is used as an approved concept.
5. Deprecated terms are listed in section 8. Do not use them in new work.

---

## 2. Tenancy, identity, and access

| Term | Definition | Canonical notes |
| :--- | :--- | :--- |
| **Tenant** | One teacher's workspace and data-isolation boundary. | Owns academic data and the platform subscription. One owner in Release 1. |
| **User** | A person's authentication identity. | Login accepts email or phone plus password. Email is trimmed and uppercase-normalized; Egyptian mobile numbers normalize to digits-only international form with country code `20` and no `+` (e.g. `201012345678`). At least one identifier is required; input containing `@` is email, otherwise phone. Conflicts are non-enumerating. A User has at most one active TenantMembership. |
| **Manual account recovery** | Ownership-verified support recovery using a manual SOP only. | Password reset only; revokes all active refresh tokens; attributed to an individual Platform Admin/support operator via `audit_logs.platform_admin_user_id` (no anonymous or shared actor). No contact restoration, OTP, automated reset, public recovery endpoint, or new internal tooling; public registration remains gated until the approved SOP and operator identity are available. |
| **TenantMembership** | The relationship granting a User access to a Tenant. | Membership types: `Owner`, `Assistant`. Status: `Active`, `Revoked`. A User has at most one active membership. |
| **Teacher / Tenant Owner** | The User who owns the Tenant. | One owner per Tenant. Manages subscription, assistants, assignments, and all academic operations. |
| **Assistant** | A User with a TenantMembership that is not the owner. | Types: Attendance Assistant, General Assistant, or a custom permission set. Belongs to one Tenant. |
| **Attendance Assistant** | An Assistant whose access is scoped to assigned Groups and relevant Sessions. | Requires `AssistantGroupAssignment` in addition to attendance permissions. No student-payment access by default. |
| **General Assistant** | An Assistant with broader operational permissions. | Access is determined by explicit permissions; not automatically scoped to assigned Groups. |
| **Platform Admin** | A platform-level principal/role, separate from Tenant roles. | Uses the same Identity store, separate routes/policies, MFA required. Never a TenantMembership role. |
| **Support Operator** | A future limited support role. | Outside Release 1. Do not model or implement. |
| **AssistantInvitation** | A single-use invitation for an Assistant to join a Tenant. | Phone-bound, 24-hour expiry, rate-limited, stored as a hash. A Teacher account cannot redeem it. |
| **AssistantGroupAssignment** | A time-bounded assignment of an Attendance Assistant to a Group. | Effective dates, assigning membership, Tenant-scoped. Does not grant permissions by itself. |
| **Permission** | A specific allowed action. | Enforced server-side. Example: `student_payments.manage`. |
| **Role** | A named bundle of permissions. | System preset roles or Tenant custom roles. |
| **Tenant context** | The authorized Tenant resolved from the authenticated User's single active membership. | Never accepted from a client-supplied `TenantId` without validation. |

---

## 3. Academic structure

| Term | Definition | Canonical notes |
| :--- | :--- | :--- |
| **Student** | The long-lived profile of a learner managed by a Teacher. | Tenant-owned. Status: `Active`, `Inactive`. No student login. `StudentCode` is stable and never reused. |
| **StudentCode** | The Tenant-unique human-readable code for a Student. | Example format: `STU-000125`. Stable across Group moves. Never reused. |
| **StudentGuardian** | Optional contact details for one parent/guardian associated with a Student. | One optional record per Student. Contact fields are optional. No guardian login. Formerly `ParentInfo`. |
| **SubjectCatalog** | The platform-managed list of predefined subjects. | Shared reference data. Teachers cannot delete catalog entries. |
| **TenantSubject** | A subject made available to a Tenant. | Created from a catalog entry or a custom subject. Exactly one source. `IsPrimary` marks the Tenant's primary subject. |
| **Primary Subject** | The default subject for a Tenant. | One primary `TenantSubject` by default; the partial unique index enforces at most one, and Tenant setup creates one. Additional subjects are allowed. |
| **AcademicYear** | A Tenant-scoped academic period. | Each Group belongs to one AcademicYear. Students persist across years. Historical Groups are archived. |
| **Group** | A Teacher-managed cohort for one subject, stage/grade, academic year, and learning purpose. | Status: `Draft`, `Active`, `Paused`, `Archived`. Name is optional. Type: `Main`, `Review`, `Makeup`. |
| **GroupSchedule** | A recurring timetable rule for a Group. | Multiple weekly rules per Group. Changes affect future Session generation only. |
| **Enrollment** | A time-bounded record of one Student's participation in one Group. | Status: `Active`, `Completed`, `Withdrawn`, `Transferred`. A rejoin creates a new Enrollment. |
| **Stage** | The educational stage (for example Preparatory or Secondary). | Group requires stage and grade. Student stage/grade are optional. |
| **Grade** | The educational grade within a stage. | Group requires grade. Student grade is optional. |

---

## 4. Scheduling, attendance, and QR

| Term | Definition | Canonical notes |
| :--- | :--- | :--- |
| **Session** | One dated lesson occurrence for a Group. | Status: `Scheduled`, `OpenAttendance`, `Closed`, `Cancelled`. Generated from a schedule or created as an extra Session. |
| **Planned start** | `StartsAtUtc` on a Session. | The reference for late calculation. Not the same as when attendance is opened. |
| **Planned end** | `EndsAtUtc` on a Session. | Calculated from planned start + duration. |
| **AttendanceOpenedAtUtc** | The instant the Teacher/Assistant actually opens attendance. | Operational data; not the late baseline. |
| **AttendanceClosedAtUtc** | The instant attendance is closed. | Closing is idempotent. |
| **LateGrace** | The grace period applied after planned start before a check-in is `Late`. | Tenant `DefaultLateGraceMinutes`; Group `LateGraceMinutesOverride` takes precedence. |
| **Attendance** | The attendance outcome for one Student in one Session. | Status: `Present`, `Late`, `Absent`, `Excused`. One current record per Student per Session. |
| **AttendanceType** | Whether attendance is the Student's regular Group or a makeup visit. | `Regular`, `Makeup`. |
| **Makeup attendance** | A Student from Group A attending a Session in Group B under the same Tenant and same Subject. | References the original Enrollment and the host Session. `OriginalSessionId` is optional. |
| **OriginalSession** | The missed Session a makeup attendance relates to, when known. | Optional. If supplied, must belong to the original Enrollment's Group. |
| **Expected roster** | The Students expected at a Session. | Regular: active Enrollments in the Session's Group on the Session date. Makeup: Students already checked in as makeup. |
| **AttendanceAuditLog** | Append-only history of Attendance status changes. | Captures old/new status, actor membership, reason, and timestamp. |
| **SessionTimeChange** | Audited record of a Session time edit. | Captures old/new start and end, actor, timestamp, and reason. |
| **QrToken** | A random, unguessable token used on a Student's QR card. | Never stored plaintext. Hash-only vs encrypted reprint is unresolved. Revocable and replaceable. Not identity proof. |
| **QR scan** | Reading a QrToken to identify a Student for attendance. | Accepted only while the Session is `OpenAttendance`. Displays the Student name before confirmation. |

---

## 5. Student payment tracking

| Term | Definition | Canonical notes |
| :--- | :--- | :--- |
| **StudentPaymentStatus** | A `Paid`/`Unpaid` tracking flag for a Student in a Group for a period or Session. | No amounts, balances, installments, receipts, or accounting. |
| **PaymentCycle** | The Group-level tracking mode. | `Monthly`, `PerSession`. No `None`. Required at Group creation. |
| **Monthly cycle** | One status per Student + Group + calendar month. | Include Students whose Enrollment overlaps the month. Default `Unpaid`. No prorating. |
| **PerSession cycle** | One status per Student + Group + Session. | Generate when attendance opens for expected Students. Cancelled Sessions generate none. Default `Unpaid`. |
| **StudentPaymentStatusHistory** | Append-only history of payment-status changes. | Previous status, new status, actor membership, timestamp, optional reason. |
| **Payment status** | The `Paid`/`Unpaid` value. | Does not gate attendance, academic access, reports, or promotion. |
| **Student payment tracking** | The Release 1 feature that records the status only. | It does not process or record actual money. |

---

## 6. Subscription, access, and platform operations

| Term | Definition | Canonical notes |
| :--- | :--- | :--- |
| **Subscription** | The Tenant's commercial entitlement to use the SaaS platform. | Status: `Trial`, `Active`, `GracePeriod`, `ReadOnly`. One current subscription per Tenant. |
| **Trial** | The 14-day free period from Tenant creation. | Immediate access; no payment card. |
| **GracePeriod** | The 7-day period after Trial/Active expiry. | Full access continues. |
| **ReadOnly** | The entitlement state after GracePeriod expires. | View/export only; operational writes blocked. |
| **TenantAccessState** | The effective access state enforced by authorization. | `Full`, `ReadOnly`, `Suspended`. Derived from subscription and suspension. Precedence: `Suspended` > `ReadOnly` > `Full`. |
| **TenantSuspension** | A separate account-level suspension record. | Types: `Admin`, `OwnerPause`. Reason and audit required. Release 1 default: login denied. |
| **OwnerPause** | A Teacher-initiated self-pause. | Modelled as a TenantSuspension. Login denied; data retained; reactivation via support. |
| **PlatformPaymentRecord** | A record of a Teacher's payment to the SaaS platform. | Manual proof and verification. Not a student payment. |
| **Plan** | The platform subscription plan. | One plan in Release 1: 99 EGP/month. |
| **SupportAccessGrant** | A purpose-bound, time-limited grant for a Platform Admin to access Tenant data. | Explicit Teacher authorization, expiry, revocation, and audit. |
| **AuditLog** | Append-only history of important actions. | Actor, time, action, target, before/after, reason, correlation. Secrets/PII redacted. |
| **BackgroundJob** | A persisted unit of asynchronous work. | PostgreSQL-backed lease, idempotent, retry/backoff, Tenant context when applicable. |
| **BackgroundJobRun** | One execution attempt of a BackgroundJob. | Records start/finish, status, and error. |

---

## 7. Canonical status values

| Concept | Canonical values | Notes |
| :--- | :--- | :--- |
| **Student.status** | `Active`, `Inactive` | `Archived` is removed. |
| **Enrollment.status** | `Active`, `Completed`, `Withdrawn`, `Transferred` | A rejoin creates a new Enrollment. |
| **Group.status** | `Draft`, `Active`, `Paused`, `Archived` | `Draft` may have no schedule. |
| **Group.group_type** | `Main`, `Review`, `Makeup` | Default `Main`. |
| **Group.payment_cycle** | `Monthly`, `PerSession` | Required; no `None`. |
| **Session.status** | `Scheduled`, `OpenAttendance`, `Closed`, `Cancelled` | Display label may be "Open Attendance". |
| **Attendance.status** | `Present`, `Late`, `Absent`, `Excused` | Display label may be "Excused Absence". |
| **Attendance.attendance_type** | `Regular`, `Makeup` | Makeup requires same Tenant and Subject. |
| **StudentPaymentStatus.status** | `Paid`, `Unpaid` | Default `Unpaid`. |
| **TenantSubscription.status** | `Trial`, `Active`, `GracePeriod`, `ReadOnly` | No `Cancelled`. |
| **TenantAccessState** | `Full`, `ReadOnly`, `Suspended` | Effective access. |
| **TenantSuspension.suspension_type** | `Admin`, `OwnerPause` | Separate from billing. |
| **TenantMembership.membership_type** | `Owner`, `Assistant` | One owner per Tenant. |
| **TenantMembership.status** | `Active`, `Revoked` | At most one active membership per User. |
| **AssistantInvitation status** | Pending, Used, Revoked, Expired | Derived from timestamps; no separate status column required. |
| **PlatformPaymentRecord.status** | `Pending`, `Verified`, `Rejected` | Only `Verified` activates/extends. |
| **QrToken state** | `Active`, `Revoked`, `Replaced` | One active token per Student. |
| **SupportAccessGrant.status** | `Active`, `Expired`, `Revoked` | Derived from dates or stored explicitly. |
| **BackgroundJob.status** | `Pending`, `Leased`, `Running`, `Succeeded`, `Failed`, `DeadLettered` | Lease prevents duplicate execution. |

---

## 8. Deprecated and renamed terms

Do not use these in new documents, code, database objects, or tests.

| Deprecated term | Canonical term | Reason |
| :--- | :--- | :--- |
| `ParentInfo` | `StudentGuardian` | Matches the ERD and broader guardian wording. |
| `Open Attendance` (as a code value) | `OpenAttendance` | No spaces in code/DB/API values. Display label may keep the space. |
| `Excused Absence` (as a code value) | `Excused` | Canonical attendance status. Display label may keep the full phrase. |
| `Grace Period` (as a code value) | `GracePeriod` | No spaces in code/DB/API values. |
| `Read-only` (as a code value) | `ReadOnly` | No hyphen in code/DB/API values. |
| `Suspended` (as a subscription status) | `TenantAccessState.Suspended` | Suspension is separate from billing. |
| `Cancelled` (as a subscription status) | — | Not in Release 1. |
| `Archived` (as a Student status) | `Inactive` | Removed from the Student lifecycle. |
| `SQL Server`, `datetime2`, `uniqueidentifier`, `rowversion`, `nvarchar`, `bit` | PostgreSQL equivalents | The approved database is PostgreSQL. |
| `StudentPayment` (as a money/ledger entity) | `StudentPaymentStatus` | The feature tracks status only. |
| `Parent account`, `student account` | — | No student/parent login in Release 1. |
| `Support Admin` (as a Release 1 role) | `Platform Admin` | Support Operator is outside Release 1. |

---

## 9. Naming conventions

### 9.1 Database

- Tables: plural `snake_case` (`students`, `tenant_memberships`, `student_payment_statuses`).
- Columns: singular `snake_case` (`student_id`, `created_at_utc`, `payment_cycle`).
- Primary keys: `id` (`uuid`).
- Foreign keys: `<referenced_entity>_id` (`student_id`, `group_id`).
- Timestamps representing instants: suffix `_at_utc` and type `timestamptz`.
- Date-only values: suffix `_date` or clear name (`start_date`, `period_start`) and type `date`.
- Booleans: `is_` or `has_` prefix (`is_active`, `is_primary`).
- Constraints: `pk_`, `fk_`, `uq_`, `ck_`, `ix_` prefixes.
- Enum-like values: `text` columns with named `CHECK` constraints, using the canonical PascalCase values above.
- No SQL Server types or `rowversion`. Use `xmin` as the EF Core concurrency token where configured.

### 9.2 API

- Routes: `/api/v1/<resource>` in plural `kebab-case` or lower-case (`/api/v1/student-payment-statuses`).
- JSON properties: `camelCase`.
- Error codes: stable `snake_case` or `dot.case` identifiers; document them in OpenAPI.
- Dates: ISO 8601. Instants include `Z`/offset. Date-only values use `yyyy-MM-dd`.

### 9.3 Code

- .NET types: `PascalCase`; interfaces start with `I`.
- Async methods: suffix `Async`.
- Commands/queries: imperative names (`DeactivateStudentCommand`).
- Domain events: past tense (`StudentDeactivatedDomainEvent`).
- Angular: feature folders, `kebab-case` file names, `PascalCase` classes.

---

## 10. Acronyms

| Acronym | Meaning |
| :--- | :--- |
| **API** | Application Programming Interface |
| **CSRF** | Cross-Site Request Forgery |
| **CORS** | Cross-Origin Resource Sharing |
| **DPIA** | Data Protection Impact Assessment |
| **EF Core** | Entity Framework Core |
| **EGP** | Egyptian Pound |
| **MFA** | Multi-Factor Authentication |
| **PWA** | Progressive Web App |
| **RTL** | Right-to-Left |
| **SaaS** | Software as a Service |
| **SOP** | Standard Operating Procedure |
| **UTC** | Coordinated Universal Time |

---

**End of Glossary**
