# EDUCATION BUSINESS MANAGEMENT | PRODUCT REQUIREMENTS DOCUMENT

## Teacher Business Management Platform (Education Business Management SaaS)

### Product Description

A multi-tenant SaaS platform designed to help independent teachers manage their students, groups, and sessions, and record attendance using QR codes or manual methods, complete with a dashboard, reports, and a monthly platform subscription.

| Document Metadata | Value | 
| ----- | ----- | 
| **Version** | PRD v2.0 | 
| **Date** | December 14, 2026 | 
| **Status** | Approved — Release 1 baseline | 
| **Supersedes** | PRD v1.0 (December 12, 2026) | 
| **Initial Market** | Independent Teachers in Egypt - Preparatory & Secondary Stages | 
| **Release Scope** | Release 1 - Core MVP: Education Business Management | 
| **Commercial Product Name** | Working Title - To Be Determined (TBD) | 

This document consolidates the approved product discovery and Sprint 0 reconciliation decisions. It is the primary product requirements reference for the Domain Model, ERD, Architecture, and implementation. Cross-document decision IDs are recorded in `docs/governance/DECISION-REGISTER.md`.

### Document Control

| Element | Details | 
| ----- | ----- | 
| **Purpose** | Define the problem, goals, scope, users, functional and non-functional requirements, business rules, and Release 1 acceptance criteria. | 
| **Audience** | Product Owner, Development Team, Design, QA/Testing, Operations, and Support. | 
| **Reference** | Project Product Discovery decisions and the Sprint 0 Decision Register, up to December 14, 2026. | 
| **Approval Status** | Approved — Release 1 baseline. Deferred items are tracked in `docs/governance/DEFERRED-AND-LEGAL.md`. | 
| **Document Language** | English (Translated from the original Arabic draft while preserving standard technical terminology). | 

### How to Read Requirements

| Tag | Meaning | 
| ----- | ----- | 
| **Confirmed** | A decision agreed upon during Product Discovery. | 
| **Proposed** | A recommendation put forward to facilitate execution; requires approval if it impacts the product or cost. | 
| **Open** | An unresolved point that must be settled before the phase affected by it. | 
| **P0 / Must** | Essential for the launch of Release 1. | 
| **P1 / Should** | Important, but can be deferred if it threatens the launch timeline or budget. | 
| **Future** | Out of scope for Release 1. | 

### Table of Contents

 1. [Executive Summary](#1-executive-summary)

 2. [Product Background and Problem Statement](#2-product-background-and-problem-statement)

 3. [Vision, Objectives, and Success Metrics](#3-vision-objectives-and-success-metrics)

 4. [Users and Roles](#4-users-and-roles)

 5. [Product Scope and Releases](#5-product-scope-and-releases)

 6. [Core User Journeys and UX](#6-core-user-journeys-and-ux)

 7. [Functional Requirements](#7-functional-requirements)

 8. [Business Rules](#8-business-rules)

 9. [Conceptual Data Model](#9-conceptual-data-model)

10. [Non-Functional Requirements](#10-non-functional-requirements)

11. [Subscriptions, Operations, and Support](#11-subscriptions-operations-and-support)

12. [Measurement and Analytics](#12-measurement-and-analytics)

13. [Risks, Assumptions, and Open Points](#13-risks-assumptions-and-open-points)

14. [Release 1 Acceptance Criteria](#14-release-1-acceptance-criteria)

15. [Next Phase Deliverables After PRD Approval](#15-next-phase-deliverables-after-prd-approval)

* [Appendix A: Glossary](#appendix-a-glossary)

* [Appendix B: Post-MVP Backlog Priorities](#appendix-b-post-mvp-backlog-priorities)

## 1. Executive Summary

The product is a Multi-Tenant SaaS platform initially aimed at independent teachers in Egypt—specifically Preparatory and Secondary stage teachers—supporting various academic subjects. The platform helps teachers organize their student database, academic years, groups, and session schedules, quickly record attendance via QR Codes or manual search/entry, track student payment status as `Paid`/`Unpaid`, and review attendance and payment-status reports from a single dashboard.

Release 1 focuses on managing the teacher's daily operations rather than building an e-learning platform. Therefore, the first release will not include video hosting, student/parent accounts, fee amounts or accounting, or complex multi-branch management. Student payment tracking records status only; it does not process money. In Release 1, the teacher's own subscription to the platform is managed manually via the Platform Admin panel.

### Proposed Positioning

The easiest way for an independent teacher to manage their students and groups and record attendance quickly, without the complexity of large educational center management systems.

### 1.1 Product Summary

| Item | Decision | 
| ----- | ----- | 
| **Target Customer** | An independent teacher with a growing student base who may employ one or more assistants. | 
| **Initial Ideal Customer Size** | Around 100–300 students, designed to scale for larger accounts. | 
| **Core Value** | Organizing students, groups, and sessions, and accelerating attendance recording. | 
| **Student Payment Tracking** | `Paid`/`Unpaid` status per Group (Monthly or PerSession cycle); no amounts, balances, or accounting. | 
| **Academic Structure** | Tenant-scoped AcademicYears; Groups belong to one AcademicYear; Students persist across years. | 
| **Attendance** | QR or manual check-in, including same-Tenant, same-Subject makeup attendance across Groups. | 
| **Usage Method** | Desktop-first, Responsive, and installable as a PWA. | 
| **Access Model** | The teacher's account is an independent Tenant, and they add their assistants. Each User has at most one active membership and owns at most one Tenant. | 
| **Initial Revenue Model** | Single subscription tier priced at 99 EGP per month. | 
| **Free Trial** | 14 days starting immediately upon account creation, without manual approval or a payment method. | 
| **Initial Payment** | Vodafone Cash transfer, sending proof via WhatsApp, followed by manual activation. | 
| **Launch Strategy** | Gradual open registration with personalized onboarding support for the first customers. | 

## 2. Product Background and Problem Statement

### 2.1 Problems Addressed by the Product

* Student and group data management is fragmented across notebooks, Excel sheets, chats, and multiple tools.

* Manual attendance recording consumes the teacher's or assistant's time and increases the likelihood of errors and duplication.

* Difficulty in quickly retrieving a student's or group's attendance history over a specific time period.

* The need for a simple tool that does not impose the complexity or high cost of large center management systems on the independent teacher.

* The need to empower assistants to perform specific tasks without sharing the teacher's password or granting full administrative permissions.

### 2.2 Business Hypothesis

The product hypothesizes that a segment of independent teachers will pay for an easy, fast, and low-cost tool if it reduces student/attendance management time and minimizes errors. The presence of competitors in the market indicates an existing solution category, but it does not alone prove customers' willingness to switch to a new product or continue paying for a subscription. Therefore, the target for the initial cohort is 15 active teachers, and gathering their feedback is an essential part of validating this hypothesis.

### 2.3 Proposed Differentiation

* Ease of use and minimizing the number of steps in daily operations.

* Fast attendance recording via QR codes with practical alternatives using search and manual lists.

* A clear, focused experience for the independent teacher rather than a bloated system filled with unnecessary features.

* Low entry price and personalized assistance in setting up initial accounts.

> **Note:** QR Code is not an exclusive competitive advantage; other solutions offer QR scanning. The required differentiation lies in the quality, speed, and simplicity of the user experience, not merely the presence of QR technology.

## 3. Vision, Objectives, and Success Metrics

### 3.1 Vision

To become a reliable, simple daily operational tool for the independent teacher, starting with student and attendance management, with the potential to expand later into broader educational services once commercial demand is proven.

### 3.2 Release 1 Objectives

* Enable teachers to create an account and start immediately without waiting for administrative review.

* Establish a centralized student database within the teacher's account with search, import, and student status management.

* Organize Groups by Tenant-scoped AcademicYear and subject, with a default primary subject.

* Create groups, schedules, recurring sessions, and extra sessions.

* Record attendance via QR, search, or manual list while preventing duplicates, including approved makeup attendance across Groups.

* Provide a reliable historical record of attendance, edits, and reports.

* Track student payment status as `Paid`/`Unpaid` for Monthly or PerSession cycles.

* Allow teachers to add assistants, define their permissions, and assign Attendance Assistants to specific Groups.

* Manage platform trials and teacher subscriptions manually from the Platform Admin panel.

* Protect each teacher's data from unauthorized access by any other teacher.

### 3.3 Initial Success Metrics

| Metric | Measurement Method | Rationale | 
| ----- | ----- | ----- | 
| **Initial Activation** | Percentage of accounts that created their first group and first student (or imported students) within a specific timeframe. | Measure ease of onboarding and getting started. | 
| **First Session Start** | Time elapsed from account creation to the first Session Attendance. | Measure time-to-core-value. | 
| **Attendance Usage** | Number of sessions with recorded attendance per teacher weekly. | Measure product adoption and engagement. | 
| **Retention** | Percentage of teachers returning to use the product in subsequent weeks. | Measure ongoing value. | 
| **Paid Conversion** | Percentage of free trials converting into paid subscriptions. | Measure willingness to pay. | 
| **Payment Retention** | Percentage of customers renewing after their first month/period. | Measure customer satisfaction and sustained value. | 
| **Support** | Number of recurring support requests and their resolution time. | Identify friction points and complexity. | 

*Note: There are currently no approved numerical targets for these metrics. Targets will be established after the first cohort of users based on actual usage data.*

## 4. Users and Roles

| Role | Description | Key Responsibilities | 
| ----- | ----- | ----- | 
| **Teacher / Tenant Owner** | The teacher who owns the account and data. | Managing students, groups, sessions, attendance, assistants, subscriptions, and account settings. | 
| **Attendance Assistant** | Assistant with restricted attendance permissions. | Executing attendance recording and viewing students/groups linked to their tasks based on permissions. | 
| **General Assistant** | Assistant with broader operational permissions. | Managing students, groups, sessions, and attendance according to granted permissions, excluding sensitive owner permissions. | 
| **Platform Admin** | Platform-level administrator. | Managing teacher accounts, trials, subscriptions, payments, support-access grants, and platform metrics. Separate platform-level principal with MFA; never a TenantMembership role. | 
| **Support Operator (Future)** | Future limited support role. | Outside Release 1. Support access is handled by Platform Admin grants with explicit Teacher authorization. | 

### 4.1 Account Model

* Every independent teacher owns a separate **Tenant**. There is no automatic sharing of student data between teachers.

* A User has at most one active `TenantMembership` and owns at most one Tenant. Historical membership records may be retained, but there is no multi-tenant switching in Release 1.

* Each assistant is linked to only one teacher in Release 1. Tenant context is resolved from the single active membership; a client-supplied `TenantId` is never trusted.

* Only the teacher (Owner) can add assistants, modify their permissions, and assign Attendance Assistants to Groups with effective dates.

* The teacher can customize permissions for each assistant starting from default role templates. General Assistants follow explicit permissions; Attendance Assistants are scoped to assigned Groups and relevant Sessions.

* A Teacher account cannot redeem an Assistant invitation, and an Assistant cannot create or own a Tenant through the invitation flow.

* Terminating an assistant's link to the teacher revokes their access immediately while preserving logs of their past actions.

* Platform Admin is a separate platform-level principal using the same Identity store, with separate routes/policies and mandatory MFA. It is never a Tenant role.

### 4.2 Roles and Permissions Matrix

| Operation | Teacher | Attendance Assistant | General Assistant | 
| ----- | ----- | ----- | ----- | 
| **Manage Students** | Yes | By Permission | By Permission | 
| **Manage Groups & Sessions** | Yes | View what is needed for attendance | By Permission | 
| **Record / Edit Attendance** | Yes | By Permission, assigned Groups only | By Permission | 
| **Record Makeup Attendance** | Yes | By Permission, same Tenant and Subject | By Permission | 
| **Manage Student Payment Status** | Yes | No (no access by default) | By Permission (`student_payments.manage`) | 
| **Add Assistants** | Yes | No | No | 
| **Modify Assistant Permissions** | Yes | No | No | 
| **Assign Attendance Assistants to Groups** | Yes | No | No | 
| **Permanent Student Deletion** | Yes (Subject to constraints) | No | No | 
| **Manage Platform Subscription** | View status / Contact support | No | No | 
| **Sensitive Owner Settings** | Yes | No | No | 

*Note: Permissions must be enforced server-side; hiding buttons in the UI is insufficient.*

## 5. Product Scope and Releases

### 5.1 In Scope: Release 1 - Core MVP

| Domain | Requirements Within Release | Priority | 
| ----- | ----- | ----- | 
| **Account & Login** | Teacher registration, login via email or mobile, contact info management, manual password recovery. | P0 | 
| **Teacher & Assistants** | Owner account, assistant invitations, customizable roles and permissions, Group assignments for Attendance Assistants. | P0 | 
| **Academic Year & Subjects** | Tenant-scoped AcademicYears, one default primary subject per Tenant, catalog and custom subjects. | P0 | 
| **Students** | Add, edit, deactivate (explicit workflow ending active Enrollments), search, Excel import, internal code generation, optional guardian contact. Status: `Active`/`Inactive`. | P0 | 
| **Groups** | Create, manage, archive, pause/resume, optional name and capacity, multiple weekly slots, AcademicYear, required `PaymentCycle` (`Monthly`/`PerSession`), draft without schedule. | P0 | 
| **Schedules & Sessions** | Generate recurring sessions, create extra sessions, edit/reschedule/cancel individual sessions under the approved lifecycle, audited time changes. | P0 | 
| **QR Cards** | Personal student QR, PDF printing for a group or individual card, revocation and re-issuance. | P0 | 
| **Attendance** | QR scan, search by name/code, manual entry, attendance statuses (`Present`, `Late`, `Absent`, `Excused`), makeup attendance across same-Tenant/same-Subject Groups, closing, review, and reports. | P0 | 
| **Student Payment Tracking** | `Paid`/`Unpaid` status only, per Group `Monthly` or `PerSession` cycle, status history, restricted permissions, read-only view/export. | P0 | 
| **Teacher Dashboard** | Counts of students, groups, today's sessions, attendance summary, payment-status summary, and quick actions. | P0 | 
| **Reports** | Session / Student / Group attendance reports and student payment-status reports, export to Excel and PDF. | P0 | 
| **Platform Subscription** | `Trial`, `Active`, `GracePeriod`, `ReadOnly` lifecycle, manual payment records and verification, renewal rules, separate Tenant access state and suspension. | P0 | 
| **Platform Admin** | Manage teachers, subscriptions, payments, suspension records, support-access grants, and admin audit logs; MFA required. | P0 | 
| **Help & Support** | In-app notifications, simplified help center, and WhatsApp/contact form support. | P1 | 

### 5.2 Out of Scope for Release 1

* Video hosting, recorded lessons, or live streaming.

* Student or parent portals or standalone accounts.

* Student payment amounts, balances, installments, partial payments, arrears, receipts, expenses, accounting, or financial revenue shares. (Release 1 includes `Paid`/`Unpaid` status tracking only.)

* Automated online payment gateway for teacher subscriptions.

* Automated WhatsApp, SMS, or Email messages and paid external notifications.

* Geolocation-based attendance or geofencing outside the center.

* Multi-branch/center management and advanced inventory/room resources.

* Offline mode and data synchronization upon reconnection.

* Advanced educational analytics, exams, homework, and educational content.

* Multi-tenant switching or multiple active memberships per User.

* `Support Operator` role; support access is handled by Platform Admin grants in Release 1.

* `Cancelled` subscription status; no cancellation workflow is approved for Release 1.

* `ConsentRecord` technical model and consent workflow until legal/privacy review defines the requirements.

* Cross-group makeup payment rules; these require a separate product decision.

### 5.3 Potential Future Phases

| Potential Release | Expansion Areas | 
| ----- | ----- | 
| **Release 2** | Enhancements based on customer usage, Email Verification/Reset, automated messaging provider if justified by demand. | 
| **Release 3** | **Student Financial Management (beyond status tracking):** amounts, balances, installments, arrears, receipts, expenses, and financial reports. | 
| **Release 4** | **Online Learning:** Videos, lessons, student subscriptions, and potentially exams and educational content. | 
| **Later Expansion** | Multi-center/branch management or advanced features based on market demand. | 

## 6. Core User Journeys and UX

### 6.1 Registration and Onboarding

1. Teacher registers using an email address or mobile number and a password.

2. Account is created and a **14-day Trial** begins automatically without admin approval or OTP verification.

3. Teacher enters the platform directly and is presented with a skippable **Onboarding Wizard** that can be completed later.

4. Onboarding steps: Basic teacher info, selecting educational stage, creating the first group, adding students manually or via Excel import, and issuing QR Cards.

5. Teacher lands on the dashboard with contextual micro-guides that can be hidden and re-enabled later.

6. An **Interactive Demo** is available separately from real account data so test data does not pollute the teacher's records.

### 6.2 Student Management

1. Add a student manually, via Excel import, or by pasting a list of names.

2. Name is mandatory; a student can be saved before being assigned to a group. Mobile, guardian contact, stage/grade, registration date, and notes are optional. If registration date is omitted, the system uses the creation date.

3. System automatically generates a unique internal `Student Code` within the account (e.g., `STU-000125`). The code is stable and never reused.

4. System displays a similarity warning upon detecting a duplicate mobile number or a closely matching normalized Arabic name, without auto-merging.

5. Student can be assigned to a group by creating an `Enrollment`, or transferred by ending the previous `Enrollment` and creating a new one while preserving history.

6. Deactivating a student is an explicit `DeactivateStudent` action: the student becomes `Inactive`, active Enrollments end at the effective date, history is preserved, and actor, date, and reason are recorded. Reactivation does not reopen old Enrollments.

### 6.3 Group and Schedule Management

1. Teacher creates a new group, specifying the educational stage, grade, academic year, subject, and `PaymentCycle` (`Monthly` or `PerSession`; required, no `None`).

2. Group name, location, and maximum capacity are optional fields. A display label may be generated from subject, stage/grade, type, and academic year.

3. Default group type is `Main`, which can be changed to `Review` or `Makeup`.

4. A group can be created empty (without students) and populated later. A group may exist as `Draft` without a schedule; a valid schedule is required before recurring Session generation.

5. Editing the schedule affects future sessions only and does not alter historical sessions.

6. An extra session can be created, or a specific session edited/canceled, without altering the recurring schedule. Cancellation and rescheduling are allowed only while the Session is `Scheduled`.

7. A Group's subject or AcademicYear may be changed only before any Enrollment or Session exists. `PaymentCycle` may be changed only before any student payment status exists.

8. When an academic year ends, historical Groups are archived, not deleted. Students persist across academic years.

### 6.4 Attendance Recording

1. A Session is `Scheduled`, then the teacher or authorized assistant opens attendance, moving it to `OpenAttendance` and recording `AttendanceOpenedAtUtc`. Attendance capture is available only while open.

2. Students can be checked in by scanning their QR code via phone camera or external scanner, searching by name/code, or selecting from the list.

3. Upon QR scan, the system clearly displays the student's name before confirming check-in to minimize scanning errors.

4. System rejects duplicate scans for the same student in the same session with a clear message.

5. `Late` is calculated from the Session's planned start (`StartsAtUtc`) plus the applicable grace period (Tenant `DefaultLateGraceMinutes`, overridable by Group `LateGraceMinutesOverride`). A manual status override is allowed and auditable. `AttendanceOpenedAtUtc` is operational data, not the late baseline.

6. Makeup attendance: a Student from Group A may attend a same-Tenant, same-Subject Session in Group B. Attendance references the original Enrollment and host Session, with `AttendanceType` = `Makeup`; `OriginalSessionId` is optional and must belong to the original Enrollment's Group. Makeup records are created by check-in and are `Present` or `Late` in Release 1.

7. Upon closing attendance, the system displays the student list, suggests `Absent` for unchecked expected students, and requires review and confirmation. Closing is idempotent and concurrency-protected; a second close returns a safe "already closed" result.

8. After closing, QR scanning stops, while manual edits remain available to authorized users with audit logging of the change and reason where required. Session time edits record before/after times, actor, timestamp, and reason, and do not recalculate existing attendance automatically.

### 6.5 Assistants

1. Teacher enters the assistant's mobile number to generate an invitation linked to their account.

2. System generates a random, single-use `Invite Code` valid for 24 hours, bound to the phone number, protected by Rate Limiting. Only a hash of the code is stored.

3. Teacher sends the invitation details to the assistant manually. The assistant accesses a separate `Assistant Login/Activation` flow and sets their password. A Teacher account cannot redeem an invitation, and an Assistant cannot create or own a Tenant through this flow.

4. System uses a unified Authentication mechanism, resolving permissions and Tenant context post-authentication from the User's single active membership.

5. Teacher selects a default role template (Attendance Assistant, General Assistant, or custom) and customizes permissions. For Attendance Assistants, the Teacher assigns specific Groups with effective dates and an assigning membership; assignments scope access but do not grant permissions by themselves. General Assistants follow explicit permissions and are not automatically scoped by assignments.

6. Teacher can revoke an assistant's link immediately, while the assistant's activity logs remain preserved. Revocation invalidates refresh tokens immediately.

## 7. Functional Requirements

The following requirements form the foundation of Release 1 scope. Each requirement must be translated into detailed test and acceptance cases during design and implementation. All **P0** requirements are mandatory for launch unless stated otherwise.

### 7.1 Account and Authentication (ACC)

| ID | Requirement | Priority | 
| ----- | ----- | ----- | 
| **ACC-01** | The system must allow a teacher to create an account using an email address, a mobile number, or both (at least one required) and a password, with identifiers canonicalized and unique per the approved policy. | P0 |
| **ACC-02** | The teacher's account must be able to use the platform immediately upon registration without `Pending Approval`. | P0 |
| **ACC-03** | A 14-day free trial starts the moment the account is created. | P0 |
| **ACC-04** | Login must accept either email address or mobile number as the login identifier. Input containing `@` is classified as email; otherwise it is normalized as an Egyptian mobile number under the approved policy. | P0 |
| **ACC-05** | The system must allow adding/changing contact details or changing the password after re-entering the current password. | P0 |
| **ACC-06** | There is no OTP or Email/Phone Verification in Release 1; contact details are not considered verified merely by entry. | P0 |
| **ACC-07** | Password recovery is handled manually via WhatsApp support after verifying account ownership; support resets the password only, revokes all active refresh tokens after reset, and logs the action with an individually attributable Platform Admin/support operator identity. | P0 |
| **ACC-08** | Rate Limiting and anti-brute-force controls must be applied against automated login/registration attempts. | P0 | 
| **ACC-09** | Changing a password requires re-entering the current password. | P0 | 

### 7.2 Account and Tenant Isolation (TEN)

| ID | Requirement | Priority | 
| ----- | ----- | ----- | 
| **TEN-01** | A teacher's account represents an independent `Tenant`, to which all their operational data is bound. | P0 | 
| **TEN-02** | Any user belonging to a teacher must be prevented from reading or modifying data of another `Tenant`. | P0 | 
| **TEN-03** | Tenant scope must be enforced server-side on all read, write, and export operations. | P0 | 
| **TEN-04** | Student records are not shared across teachers; each teacher has an independent record even for the same student. | P0 | 
| **TEN-05** | Any administrative access to Tenant data for support purposes requires explicit, temporary approval from the teacher and must be fully logged. | P0 | 

### 7.3 Students (STD)

| ID | Requirement | Priority | 
| ----- | ----- | ----- | 
| **STD-01** | System must allow creating, editing, deactivating, and reactivating a student. | P0 | 
| **STD-02** | Student name is required; student mobile, optional guardian details/mobile, stage/grade, registration date, and notes are optional. If registration date is omitted, the system persists the creation date. | P0 | 
| **STD-03** | A student can be created without being enrolled in a group, and assigned later. | P0 | 
| **STD-04** | System generates a unique internal code for the student within the `Tenant`. The code is stable and never reused. | P0 | 
| **STD-05** | Must support searching by name, code, or mobile number, with filters for stage, grade, group, and status. | P0 | 
| **STD-06** | Must support manual entry and Excel import, with a downloadable template and a preview step before confirmation. | P0 | 
| **STD-07** | Import must accept valid rows and clearly explain invalid rows before committing the operation. | P0 | 
| **STD-08** | System supports pasting a list of names to add multiple students without filling out a separate form for each. | P1 | 
| **STD-09** | System uses mobile number (if available) and normalized Arabic name to display a duplicate warning; no auto-merging occurs. | P0 | 
| **STD-10** | Deactivating a student is an explicit action: the status changes to `Inactive`, active Enrollments end at the effective date, Enrollment and Attendance history is preserved, and actor, date, and reason are recorded. Reactivation does not reopen old Enrollments. | P0 | 
| **STD-11** | Permanent deletion of a student is allowed only when no operational or history records exist (Enrollments, Attendance, payment statuses, QR token history). Audit history is retained by value (`entity_type` + `entity_id`) and does not block a permitted hard delete. Otherwise use `Inactive`. | P0 | 
| **STD-12** | Student lifecycle statuses are `Active` and `Inactive` only. `Archived` is not a Release 1 Student status. | P0 | 

### 7.4 Groups and Enrollments (GRP / ENR)

| ID | Requirement | Priority | 
| ----- | ----- | ----- | 
| **GRP-01** | Creating a group requires educational stage, grade, AcademicYear, TenantSubject, and `PaymentCycle`. A group may be `Draft` without a schedule; a valid schedule is required before recurring Session generation. | P0 | 
| **GRP-02** | Group name, location, and maximum capacity are optional fields. A display label may be generated. | P0 | 
| **GRP-03** | Group types are `Main`, `Review`, and `Makeup`, with `Main` as the default. | P0 | 
| **GRP-04** | A group can be created with zero students. | P0 | 
| **GRP-05** | A group can be paused and resumed while retaining historical sessions and attendance records. | P0 | 
| **GRP-06** | A group can be archived to hide it from active lists while retaining its data. Historical groups are archived when an academic year ends, not deleted. | P0 | 
| **GRP-07** | When maximum capacity is reached, a warning is displayed, but the teacher remains able to exceed it. | P0 | 
| **GRP-08** | A Group's subject or AcademicYear may be changed only while the Group has no Enrollments and no Sessions. Once used, a new Group is required for a different subject/year. | P0 | 
| **GRP-09** | `PaymentCycle` is required (`Monthly` or `PerSession`; no `None`) and may be changed only while no student payment status exists for the Group. | P0 | 
| **ENR-01** | A student is allowed multiple active enrollments under the same teacher when needed (e.g., Main + Review/Makeup). | P0 | 
| **ENR-02** | Upon transfer, the old enrollment is ended and a new enrollment is created, preserving transfer history. | P0 | 
| **ENR-03** | Allows specifying a backdated enrollment date by entering an edit reason and logging the actor and timestamp. | P0 | 
| **ENR-04** | When enrolling a student in two groups of the same subject, the system displays a warning and allows proceeding. | P0 | 
| **ENR-05** | Overlapping active Enrollments in the same Group are rejected at the database level. Multiple active Enrollments in different Groups remain allowed. | P0 | 

#### Academic Year and Subject Requirements (AY)

| ID | Requirement | Priority | 
| ----- | ----- | ----- | 
| **AY-01** | `AcademicYear` is Tenant-scoped and has a name and start/end dates. At most one AcademicYear per Tenant is marked current. | P0 | 
| **AY-02** | Each Group belongs to exactly one AcademicYear. Historical Groups are archived, not deleted, when an academic year ends. | P0 | 
| **AY-03** | Students persist across academic years; a new academic year does not duplicate Student profiles. | P0 | 
| **AY-04** | A Tenant has one primary subject by default. `TenantSubject.IsPrimary` is enforced so at most one primary subject exists per Tenant. | P0 | 
| **AY-05** | Teachers may add additional subjects from the shared `SubjectCatalog` or as custom Tenant subjects. Each Group references exactly one `TenantSubject`. | P0 | 

### 7.5 Scheduling and Sessions (SES)

| ID | Requirement | Priority | 
| ----- | ----- | ----- | 
| **SES-01** | System supports a recurring schedule for a group with multiple weekly meetings. | P0 | 
| **SES-02** | Future `Sessions` are generated from the recurring schedule according to the approved generation mechanism, idempotently. | P0 | 
| **SES-03** | Modifying a group's schedule affects future sessions only and does not alter historical records. | P0 | 
| **SES-04** | Allows creating a standalone extra session. | P0 | 
| **SES-05** | Allows editing, rescheduling, or canceling a single Session without altering the recurring schedule. Cancellation and rescheduling are allowed only while the Session is `Scheduled`. | P0 | 
| **SES-06** | Canceling a session changes its status to `Cancelled` while keeping its record, and excludes it from held sessions in attendance reports and payment-status generation. | P0 | 
| **SES-07** | Session statuses are `Scheduled`, `OpenAttendance`, `Closed`, and `Cancelled`. Display labels may contain spaces; code/DB/API values do not. | P0 | 
| **SES-08** | `StartsAtUtc` and `EndsAtUtc` represent the planned schedule; the Teacher records the planned start and duration, and the system calculates the planned end. `AttendanceOpenedAtUtc` records the actual open time and is not the late baseline. | P0 | 
| **SES-09** | Once attendance opens, a Session cannot be cancelled through the normal flow. Time changes after opening require an audited operation recording before/after times, actor, timestamp, and reason; existing attendance is not recalculated. | P0 | 
| **SES-10** | Closing attendance is transactional, idempotent, and protected by a Session concurrency token. A second close returns a safe "already closed" result rather than duplicating records. | P0 | 
| **SES-11** | Do not add `ActualStartedAtUtc` without a concrete product requirement. | P0 | 

### 7.6 QR and Attendance (QR / ATT)

| ID | Requirement | Priority | 
| ----- | ----- | ----- | 
| **QR-01** | System generates a personal QR for each student based on an unguessable random `Token`, not the direct `Student ID`. QR tokens are never stored in plaintext; hash-only versus encrypted storage/reprinting is pending the security design (DEF-02). | P0 | 
| **QR-02** | Allows printing an entire group's cards in a single PDF or generating an individual card. | P0 | 
| **QR-03** | Card includes student name, teacher name, group/grade, QR code, and human-readable code; student photo is optional. | P0 | 
| **QR-04** | A lost/compromised `Token` can always be revoked and replaced. Reprinting the same QR for a lost card is available only if the approved security design permits reprint; otherwise a replacement token is issued (DEF-02). | P0 | 
| **QR-05** | Supports scanning via mobile phone camera in the browser and external HID QR scanners (acting as keyboard input). | P0 | 
| **QR-06** | QR is not an identity proof; the student's name must be displayed clearly before confirming attendance check-in. | P0 | 
| **ATT-01** | Every attendance record must be linked to a specific session; no general unlinked attendance exists. | P0 | 
| **ATT-02** | Check-in methods are QR scan, search by name/code, and manual check-in from the student list. | P0 | 
| **ATT-03** | Session must be in `OpenAttendance` status to accept QR scans. | P0 | 
| **ATT-04** | System rejects checking in the same student twice in the same session with a message stating they are already recorded. The uniqueness is enforced at the database level. | P0 | 
| **ATT-05** | Attendance statuses are `Present`, `Late`, `Absent`, and `Excused`. Display labels may contain spaces; code/DB/API values do not. | P0 | 
| **ATT-06** | The Tenant defines `DefaultLateGraceMinutes`; a Group may override it with `LateGraceMinutesOverride`. | P0 | 
| **ATT-07** | System calculates `Late` from the planned Session start (`StartsAtUtc`) plus the applicable grace period, while allowing an auditable manual status override. `AttendanceOpenedAtUtc` is not the late baseline. | P0 | 
| **ATT-08** | Upon closing attendance, the system displays checked-in and unchecked expected students, proposes `Absent` for unchecked students, and requires review and confirmation. Closing is idempotent and concurrency-protected. | P0 | 
| **ATT-09** | After closing, QR scanning stops, while authorized manual edits remain available and require audit history plus a reason for post-close changes. | P0 | 
| **ATT-10** | Allows correcting a student's status from `Absent` to `Present`/`Late` upon late arrival by an authorized user. | P0 | 
| **ATT-11** | When session times change, old start/end, new start/end, reason, and actor are logged. Existing attendance statuses are not recalculated automatically. | P0 | 
| **ATT-12** | Attendance edit history must be visible to the teacher, filterable by session, student, and user. | P0 | 
| **ATT-13** | System supports concurrent operation by the teacher and assistants on the same session across multiple devices, preventing duplicates and conflicting closes at the database level. | P0 | 
| **ATT-14** | If attendance is left open, the system sends an in-app reminder only and does not auto-close it. | P1 | 
| **ATT-15** | Makeup attendance allows a Student from Group A to attend a Session in Group B while the original Enrollment remains the academic source. Attendance references the original Enrollment and the host Session, with `AttendanceType` = `Makeup`. | P0 | 
| **ATT-16** | Makeup attendance requires the same Tenant and same Subject. `OriginalSessionId` is optional and, if supplied, must belong to the original Enrollment's Group. `Regular` attendance requires the Enrollment's Group to match the Session's Group. No unrestricted cross-subject or cross-tenant attendance is allowed. | P0 | 
| **ATT-17** | Makeup records in Release 1 are created by check-in and may be `Present` or `Late`. `Absent`/`Excused` makeup requires an expected-makeup booking model, which is not in Release 1. | P0 | 

### 7.7 Student Payment Tracking (PAY)

| ID | Requirement | Priority | 
| ----- | ----- | ----- | 
| **PAY-01** | Release 1 includes student payment tracking limited to `Paid`/`Unpaid` status. No amounts, balances, installments, partial payments, arrears, receipts, expenses, accounting, or financial transactions. | P0 | 
| **PAY-02** | Every Group has a required `PaymentCycle`: `Monthly` or `PerSession`. There is no `None` cycle and no implicit default. | P0 | 
| **PAY-03** | Monthly cycle: one status per Student + Group + calendar month. Include a Student when their Enrollment overlaps the month. New status defaults to `Unpaid`. No prorating. Transfer preserves the old Group's history and creates the new Group's status. Rejoining the same Group in the same month reuses the existing status. | P0 | 
| **PAY-04** | PerSession cycle: one status per Student + Group + Session. Include Students expected to attend based on Enrollment dates. Statuses are generated when attendance opens for the Session. Cancelled Sessions generate no statuses. New status defaults to `Unpaid`. | P0 | 
| **PAY-05** | `StudentPaymentStatusHistory` records previous status, new status, responsible `TenantMembership`, timestamp, and optional reason. | P0 | 
| **PAY-06** | The Owner can manage payment statuses. Assistants need explicit `student_payments.manage`. Attendance Assistant has no payment access by default. | P0 | 
| **PAY-07** | Read-only accounts can view and export payment statuses but cannot modify them. Automatic payment-status generation pauses during ReadOnly and reconciles only current/future periods after renewal. | P0 | 
| **PAY-08** | Payment status never gates attendance, academic access, reports, or promotion. Payment status is visible in reports and exports subject to permissions. | P0 | 
| **PAY-09** | Cross-group makeup payment behaviour is outside Release 1. Do not create a payment status in the host Group for a makeup attendance until a product decision defines the rule. | P0 | 

### 7.8 Dashboard and Reports (DASH / RPT)

| ID | Requirement | Priority | 
| ----- | ----- | ----- | 
| **DASH-01** | Teacher dashboard displays total active students and active groups. | P0 | 
| **DASH-02** | Displays today's sessions, their timings, and attendance status. | P0 | 
| **DASH-03** | Displays today's attendance summary and attendance rate when sufficient data is available. | P0 | 
| **DASH-04** | Provides quick actions: Add Student, Create Group, and Start Attendance. | P0 | 
| **RPT-01** | Per-session attendance report displaying `Present / Absent / Late / Excused`. | P0 | 
| **RPT-02** | Per-student attendance report over a specified date range. | P0 | 
| **RPT-03** | Per-group attendance report over a specified date range. | P0 | 
| **RPT-04** | Export common data and reports to Excel and PDF, prioritizing Excel during implementation sequencing. | P0 | 

### 7.9 Assistants and Invitations (AST)

| ID | Requirement | Priority | 
| ----- | ----- | ----- | 
| **AST-01** | Only the teacher (Owner) can generate an assistant invitation. | P0 | 
| **AST-02** | Assistant invitation is bound to a teacher and a specific mobile number, with a single-use code valid for 24 hours. Only a hash of the invite code is stored. | P0 | 
| **AST-03** | Rate Limiting is applied to invitation generation and redemption attempts. | P0 | 
| **AST-04** | Assistant has a separate login/activation UI flow backed by a unified authentication system. A Teacher account cannot redeem an invitation, and an Assistant cannot create or own a Tenant through the invitation flow. | P0 | 
| **AST-05** | Teacher can select a default role template and customize assistant permissions. | P0 | 
| **AST-06** | Assistants cannot permanently delete students, manage other assistants, or alter their permissions. | P0 | 
| **AST-07** | Revoking an assistant immediately terminates their access while preserving logs of their operations. Refresh tokens are revoked immediately. | P0 | 
| **AST-08** | Attendance Assistants are scoped by `AssistantGroupAssignment` records with effective dates and an assigning membership controlled by the Teacher. Assignments scope access but do not grant permissions by themselves. | P0 | 
| **AST-09** | General Assistants follow explicit permissions and are not automatically scoped to assigned Groups. | P0 | 
| **AST-10** | Assignments never override Tenant isolation. An Attendance Assistant can access only assigned Groups and relevant Sessions within the same Tenant. | P0 | 

### 7.10 Subscriptions and Platform Administration (SUB / ADM)

| ID | Requirement | Priority | 
| ----- | ----- | ----- | 
| **SUB-01** | Teacher's 14-day trial begins at account creation, granting immediate access. | P0 | 
| **SUB-02** | Trial expires on its scheduled date even if unused; Admin can manually extend it with a logged reason. | P0 | 
| **SUB-03** | Following trial or subscription expiration, a 7-day `GracePeriod` applies. | P0 | 
| **SUB-04** | After the `GracePeriod`, the account transitions to `ReadOnly`: data and reports can be viewed without making operational edits. | P0 | 
| **SUB-05** | Early renewal adds the new month's duration onto the current expiration date rather than forfeiting remaining days. | P0 | 
| **SUB-06** | Every manual renewal payment is recorded with amount, date, period, verification status, and actor. Only `Verified` payments activate or extend a subscription. | P0 | 
| **SUB-07** | Subscription statuses are `Trial`, `Active`, `GracePeriod`, and `ReadOnly`. Do not add a `Cancelled` status in Release 1; no cancellation workflow is approved. | P0 | 
| **SUB-08** | Platform Admin can activate or extend a Trial/Subscription with a logged reason, duration, actor, and timestamp. | P0 | 
| **SUB-09** | Subscription/billing lifecycle, Tenant access state (`Full`, `ReadOnly`, `Suspended`), and Tenant suspension records (`Admin`, `OwnerPause`) are separate dimensions and must not be overloaded into one status. Effective access precedence: `Suspended` > `ReadOnly` > `Full`. | P0 | 
| **SUB-10** | Renewal rules: during `GracePeriod`, early renewal extends from the existing expiry date; after `ReadOnly`, a new period starts from the payment verification date. | P0 | 
| **SUB-11** | Read-only allowed: login, dashboard, view students/groups/sessions/attendance history, view reports, export data, view student payment statuses, view subscription/platform payment history, renew subscription, contact support. Blocked: create/edit/delete students; create/edit/archive groups; create/modify enrollments; create/reschedule/edit sessions; open/modify attendance; issue/revoke/reissue QR tokens; modify student payment statuses; add/remove/modify assistants; change operational settings. Assistants inherit the restrictions within their permissions. | P0 | 
| **SUB-12** | Automatic Session generation and payment-status generation pause during ReadOnly. On renewal, reconcile only current/future periods; never backfill historical read-only periods and never create duplicate Sessions. | P0 | 
| **SUB-13** | A Teacher may self-pause the account as a `TenantSuspension` of type `OwnerPause`: login is denied, data is retained, and reactivation requires support after an ownership check. | P0 | 
| **ADM-01** | Platform Admin dashboard displays teacher count, total active students, Active subscriptions, Trials, expiring subscriptions, recent payments, and accounts needing intervention. | P0 | 
| **ADM-02** | Platform Admin can activate/suspend a teacher account and manually manage renewals or extensions. | P0 | 
| **ADM-03** | An account can be suspended for abuse with a logged reason while retaining data. Admin suspension is separate from billing and access state. | P0 | 
| **ADM-04** | Sensitive administrative actions are recorded in the `Audit Log`. | P0 | 
| **ADM-05** | Administrative access to Tenant content data for support requires explicit Teacher authorization, a purpose-bound, time-limited `SupportAccessGrant`, and audit logging. No silent support access. `Support Operator` is outside Release 1. | P0 | 
| **ADM-06** | Platform Admin uses the same Identity store but a separate platform-level principal/role, never a TenantMembership role. Separate routes and policies apply. MFA is required. | P0 | 
| **ADM-07** | Release 1 default for suspension: a suspended Tenant is denied login for all Tenant members; data is retained; only Platform Admin can lift the suspension. Per-reason feature-restriction policies are deferred. | P0 | 

### 7.11 Support and Data Management (SUP / DATA)

| ID | Requirement | Priority | 
| ----- | ----- | ----- | 
| **SUP-01** | Initial support channels are WhatsApp and a simple in-app contact form. | P1 | 
| **DATA-01** | Teacher can export their account data in a structured format, in addition to available Excel/PDF reports. | P0 | 
| **DATA-02** | Teacher can request account deletion via a separate flow requiring ownership verification and explanation of consequences. The deletion/retention procedure is subject to the mandatory pre-pilot legal gate; no retention duration is invented by engineering. | P0 | 
| **DATA-03** | Data of suspended or deactivated accounts is retained; it is not deleted automatically. The retention duration and deletion procedure are pending legal/privacy approval. | P0 | 
| **DATA-04** | Daily backups and periodic additional backups must be created, with restoration tested regularly. Backup retention and RPO/RTO are pending operations/legal decisions. | P0 | 

## 8. Business Rules

The following rules summarize expected product behavior and serve as a reference when building the Domain Model, API, and test suites.

### 8.1 Students and Group Enrollments

* A student record is unique within a teacher's account, not globally across the entire platform.

* Student name must be provided before saving; other contact details, guardian details, and registration date are optional. If registration date is omitted, the creation date is used.

* Enrolling a student in multiple active groups is permitted when needed, though duplication within the same subject triggers a warning only. Overlapping active Enrollments in the same Group are rejected.

* Transferring a student means ending the old `Enrollment` and creating a new `Enrollment`; past history is never overwritten.

* Normalized Arabic names and mobile numbers are used to detect potential duplicates, not as unique identifiers or triggers for auto-merging.

* Student lifecycle statuses are `Active` and `Inactive`; `Archived` is not a Release 1 status. Deactivating a Student is an explicit workflow that ends active Enrollments at the effective date, preserves history, and records actor, date, and reason. Reactivation does not reopen old Enrollments.

* Permanent deletion of a student is disallowed when operational or history records exist (Enrollments, Attendance, payment statuses, QR token history); deactivating the student is the standard workflow. Audit history is retained by value and does not block a permitted hard delete.

* Students persist across AcademicYears. Historical Groups are archived, not deleted.

### 8.2 Groups and Sessions

* A group can exist with zero students and be populated later. A `Draft` Group may have no schedule; recurring Session generation requires a valid schedule.

* A Group belongs to exactly one AcademicYear and one TenantSubject. Its subject or AcademicYear may change only before any Enrollment or Session exists.

* Every Group has a required `PaymentCycle` (`Monthly` or `PerSession`; no `None`). It may change only before any student payment status exists.

* Reaching `Max Students` triggers a warning without blocking the teacher from proceeding.

* Archiving a group hides it from active lists without deleting its data. Historical Groups are archived when an academic year ends, not deleted.

* Editing a recurring schedule does not rewrite past sessions.

* Session lifecycle is `Scheduled` → `OpenAttendance` → `Closed`, or `Scheduled` → `Cancelled`. Cancellation and rescheduling are allowed only while `Scheduled`. Once attendance opens, the Session cannot be cancelled through the normal flow and time changes are audited.

* A canceled session remains preserved and is excluded from held sessions in attendance reports and payment-status generation.

* Every attendance record must belong to a specific `Session`. Closing attendance is idempotent and concurrency-protected.

### 8.3 Attendance and QR

* QR scans are accepted only while attendance is open for the session.

* Each student has at most one attendance record per session; the database must enforce uniqueness even across concurrent devices.

* Duplicate scans are rejected and do not automatically alter the current status.

* System displays the student identity read from the QR and requires user confirmation before recording attendance.

* Attendance statuses are `Present`, `Late`, `Absent`, and `Excused`. `Late` is calculated from the planned Session start (`StartsAtUtc`) plus the applicable grace period (Tenant `DefaultLateGraceMinutes`, overridable by Group `LateGraceMinutesOverride`). `AttendanceOpenedAtUtc` is not the late baseline. Manual override is auditable.

* Makeup attendance allows a Student from Group A to attend a same-Tenant, same-Subject Session in Group B. Attendance references the original Enrollment and host Session, with `AttendanceType` = `Makeup`. `OriginalSessionId` is optional and must belong to the original Enrollment's Group. Makeup records are created by check-in and are `Present` or `Late` in Release 1; no unrestricted cross-subject or cross-tenant attendance.

* Upon closing attendance, unchecked expected names transition to `Absent` following user review and confirmation. Closing is idempotent and concurrency-protected.

* Post-closure, QR scanning stops and manual edits remain restricted to authorized users; post-close edits require audit history and a reason.

* Edits to attendance status or session time must log who made the change, when, previous and new values, and the edit reason in designated cases. Session time edits do not automatically recalculate existing attendance.

* A `QR Token` is not identity proof; if suspected of being copied, it is revoked and a replacement is issued. QR tokens are never stored in plaintext; hash-only vs encrypted storage/reprinting is pending security design.

### 8.4 Accounts and Subscriptions

* Registration does not wait for human approval; the trial starts the instant the account is created.

* Release 1 does not require Email, SMS, or WhatsApp OTP verification.

* Registration and login accept an email address, a mobile number, or both; at least one identifier is required. Email is trimmed and normalized to uppercase for lookup. Egyptian mobile numbers entered in common formats are validated for Egyptian mobile format and length and normalized to digits-only international form with country code `20` and no `+` (e.g. `201012345678`). Login input containing `@` is classified as email; otherwise it becomes a phone lookup. Uniqueness is enforced on the normalized values, and duplicate/conflict responses are stable and non-enumerating (they do not reveal whether email or phone matched). Contact changes require current-password confirmation and do not introduce a new refresh-token revocation reason. (DEF-07 / DEF-T05)

* Manual account recovery is a support SOP only (DEF-08 / DEF-T06): after ownership verification, support resets the password only and revokes all active refresh tokens. The recovery action must be attributable to an individual Platform Admin/support operator via `audit_logs.platform_admin_user_id`; anonymous or shared actors are prohibited. No contact restoration, OTP, automated reset, messaging automation, public recovery endpoint, or new internal recovery tooling is included in Release 1. Public registration remains gated until the approved SOP and required individually attributable identity are available.

* Trial expiration does not shift automatically due to inactivity; extensions are manual administrative decisions.

* A 7-day `GracePeriod` follows expiration, after which the Tenant enters `ReadOnly`.

* Early renewal during `Active` appends time to the current expiration date. Renewal during `GracePeriod` extends from the prior expiry date. After `ReadOnly`, a new period starts from the payment verification date.

* Billing lifecycle (`Trial`, `Active`, `GracePeriod`, `ReadOnly`), Tenant access state (`Full`, `ReadOnly`, `Suspended`), and suspension records (`Admin`, `OwnerPause`) are separate dimensions. There is no `Cancelled` subscription status in Release 1.

* Non-payment or account suspension alone does not result in immediate data deletion.

* The ReadOnly allowed/blocked matrix is defined in SUB-11 and in the Domain Model. ReadOnly is an entitlement/access state, not a subscription payment status. Automatic Session and payment-status generation pause during ReadOnly and reconcile only current/future periods after renewal, without creating duplicates.

* Release 1 default for suspension: a suspended Tenant is denied login for all Tenant members; data is retained; only Platform Admin can lift an `Admin` suspension. `OwnerPause` requires support reactivation after an ownership check.

### 8.5 Student Payment Tracking

* Student payment tracking is limited to `Paid`/`Unpaid`. It does not record money, amounts, balances, installments, partial payments, arrears, receipts, expenses, or accounting entries.

* `PaymentCycle` is a required Group attribute: `Monthly` or `PerSession`. There is no `None`.

* Monthly: one status per Student + Group + calendar month. Include a Student when their Enrollment overlaps the month. Default `Unpaid`. No prorating. Transfer preserves the old Group's history and creates the new Group's status. Rejoining the same Group in the same month reuses the existing status.

* PerSession: one status per Student + Group + Session. Include Students expected to attend based on Enrollment dates. Generate when attendance opens. Cancelled Sessions generate none. Default `Unpaid`.

* Every status change appends to `StudentPaymentStatusHistory` with previous status, new status, actor membership, timestamp, and optional reason.

* Owner manages payment statuses. Assistants need explicit `student_payments.manage`; Attendance Assistant has no payment access by default. Read-only accounts can view/export but not modify.

* Payment status never gates attendance, academic access, reports, or promotion. Cross-group makeup payment rules are outside Release 1.

### 8.6 Permissions and Privacy

* Every data request must be scoped to the current `Tenant`, authenticated user, and their permissions. Tenant context is resolved from the authenticated User's single active `TenantMembership`; a client-supplied `TenantId` is never trusted.

* A User has at most one active `TenantMembership` and owns at most one Tenant. Historical memberships may be retained, but there is no multi-tenant switching in Release 1.

* An assistant cannot use their invitation to create a `Teacher Owner` account. A Teacher account cannot redeem an Assistant invitation.

* An assistant linked to one teacher cannot switch to another `Tenant` in Release 1.

* Attendance Assistants can access only assigned Groups and relevant Sessions; assignments have effective dates and an assigning membership controlled by the Teacher. General Assistants follow explicit permissions.

* Revoking an assistant's link immediately revokes access without deleting their historical audit trail.

* Platform Admin is a separate platform-level principal with MFA and separate routes/policies; it is never a Tenant role.

* Administrative access to teacher data is not global; it requires explicit, purpose-bound, time-limited Teacher authorization (`SupportAccessGrant`) and auditing. `Support Operator` is outside Release 1.

## 9. Conceptual Data Model

This section defines expected logical entities only. It does not represent a final ERD or enforce exact table names/relationships; granular details are finalized during Domain Modeling and ERD design.

| Conceptual Entity | Purpose and Responsibility | 
| ----- | ----- | 
| **Tenant** | Teacher workspace, data-ownership boundary, access state, time zone, and late-grace default. | 
| **User / Credential** | Login identity, password hash, contact information, and user status. | 
| **TenantMembership** | Grants a User access to one Tenant; membership type and status. At most one active membership per User. | 
| **AssistantInvitation** | Assistant invite linked to a teacher, mobile number, invite code hash, expiration, and redemption status. | 
| **AssistantGroupAssignment** | Time-bounded assignment of an Attendance Assistant to a Group, with effective dates and assigning membership. | 
| **PlatformAdmin** | Separate platform-level principal/role with MFA; never a TenantMembership role. | 
| **Student** | Student profile within a `Tenant`, basic info, internal code, and `Active`/`Inactive` status. | 
| **StudentGuardian** | Optional guardian/contact details for one Student; no guardian login. | 
| **SubjectCatalog** | Platform-managed predefined subjects. | 
| **TenantSubject** | A subject available to a Tenant, with `IsPrimary`; referenced by Groups. | 
| **AcademicYear** | Tenant-scoped academic period; each Group belongs to one AcademicYear. | 
| **Group** | Study group, its attributes, capacity, type, AcademicYear, subject, `PaymentCycle`, and status. | 
| **Enrollment** | History of a student's association with a group, including start date, end date, and status. | 
| **GroupSchedule** | Recurring schedule rules for a group. | 
| **Session** | Specific meeting session with planned times, status, and linked group. | 
| **SessionTimeChange** | Audited record of a Session time edit: old/new times, actor, timestamp, reason. | 
| **AttendanceRecord** | Student's attendance status in a single `Session`, `AttendanceType` (`Regular`/`Makeup`), academic source Enrollment, check-in source, and modification timestamps. | 
| **AttendanceAuditLog** | Append-only history of attendance status changes with actor, timestamp, before/after, and reason. | 
| **QrToken** | Random QR token capable of revocation and replacement issuance; never stored plaintext. | 
| **StudentPaymentStatus** | `Paid`/`Unpaid` tracking status for a Student + Group + calendar month or Session. | 
| **StudentPaymentStatusHistory** | Append-only history of payment-status changes with actor membership, timestamp, and optional reason. | 
| **Subscription** | Teacher's platform subscription plan, `Trial`/`Active`/`GracePeriod`/`ReadOnly` lifecycle, and period dates. | 
| **TenantAccessState** | Effective access state (`Full`, `ReadOnly`, `Suspended`) derived from subscription and suspension. | 
| **TenantSuspension** | Separate account-level suspension record (`Admin`, `OwnerPause`) with reason and audit. | 
| **PlatformPaymentRecord** | Record of a manual teacher-to-platform transfer or renewal, verification metadata, and covered period. | 
| **AuditLog** | Append-only log of sensitive operations detailing actor, timestamp, entity, and relevant redacted before/after values. | 
| **SupportAccessGrant** | Purpose-bound, time-limited Teacher authorization permitting a Platform Admin to access `Tenant` data. | 

`ConsentRecord` is not a Release 1 entity; it is deferred pending legal/privacy review.

### 9.1 Core Data Constraints and Consistency

* Unique constraint on `(Session, Student)` to prevent duplicate attendance records.

* Unique constraint on `(Tenant, Student, Group, calendar month)` for Monthly payment statuses and `(Tenant, Student, Group, Session)` for PerSession statuses.

* At most one active `TenantMembership` per User; at most one owned Tenant per User; one owner membership per Tenant.

* At most one primary `TenantSubject` per Tenant; unique `StudentCode` within a Tenant; one active QR token per Student.

* Indexing of search fields within a `Tenant`, such as name, internal code, and mobile number.

* Storing `QR Token` separately from the student's internal ID, avoiding exposing guessable IDs inside QR codes. QR tokens are never stored plaintext.

* Preserving `Enrollment`, `Attendance`, and `Audit` records when deactivating a student or archiving a group.

* Enforcing `Tenant Scope` across all data relationships, queries, reports, and exports.

* Audit records are append-only; application roles cannot update or delete them.

## 10. Non-Functional Requirements

| Domain | Requirement | 
| ----- | ----- | 
| **Security** | HTTPS for all communications, strong password hashing algorithm, Rate Limiting, brute-force protection, and server-side permission checks. | 
| **Authentication** | Cookie-based SPA authentication: short-lived access token held in memory, rotating refresh token in an `HttpOnly`, `Secure`, appropriately configured `SameSite` cookie; never tokens in `localStorage`; CSRF protection; strict CORS; MFA required for Platform Admin. | 
| **Data Isolation** | Strict isolation between Tenants with automated tests preventing horizontal privilege escalation to another teacher's data. | 
| **Data Integrity** | Database constraints for critical operations and safe concurrency handling, especially during simultaneous QR scans. | 
| **Auditing** | Logging critical modifications: actor, timestamp, operation type, entity, and before/after values where required. | 
| **Backups** | Daily backups and periodic supplementary backups with regular restoration drills. Backup retention durations and RPO/RTO remain pending the legal/operations gate (`LEGAL-12`, `DEF-13`). | 
| **Availability** | Platform must be accessible online with a clear connection indicator if network drops. No Offline Sync in MVP. | 
| **Compatibility** | Desktop-first responsive UI on mobile and tablet, supporting modern browsers and mobile cameras for QR scanning. | 
| **PWA** | Frontend must be installable as a PWA (does not imply offline execution support). | 
| **Language & Direction** | Arabic and RTL support in core interfaces, reports, and cards, while displaying technical terms/codes properly. Dates/times displayed in local Egypt timezone (`Africa/Cairo`) and pricing in EGP. | 
| **Performance** | Numerical performance targets to be set after selecting hosting, building a prototype, and testing realistic datasets; prioritize search speed and QR scan responsiveness. | 
| **Scalability** | Architecture allowing growth in teachers and students without data leakage or radical Domain Model refactoring. | 
| **Maintainability** | Decoupling subscription, authentication, permission, enrollment, and attendance logic into clear services/boundaries for ease of scaling. | 
| **Observability** | Application Logs, Health Checks, error monitoring, and backup monitoring without logging unnecessary sensitive data. | 

### 10.1 Mandatory Security Principles

* Never rely on hiding UI elements as an access control mechanism; all checks occur server-side.

* Never log passwords, QR tokens, invitation codes, access tokens, refresh tokens, cookies, or temporary passwords in application logs.

* Access tokens and refresh tokens are never stored in `localStorage` or `sessionStorage`. Refresh tokens are held in an `HttpOnly`, `Secure`, appropriately configured `SameSite` cookie, rotate on use, and are revoked on logout, password change, account/assistant revocation, and Platform Admin revocation.

* Sensitive tokens must be stored securely (hashed or encrypted, never plaintext) and must support revocation and expiration. The QR hash-only vs encrypted/reprint decision is pending security design.

* Rate limits must be enforced on registration, login, invitations, QR lookup, and sensitive operations.

* Platform Admin actions—especially account suspensions and customer data access—must be reviewed and audited. Platform Admin requires MFA.

* Support access is purpose-bound, time-limited, explicitly authorized by the Teacher, and audited. There is no silent support access.

* Student and guardian data are children's personal data. A legal/privacy review and the pre-pilot gates in `docs/governance/DEFERRED-AND-LEGAL.md` must be complete before processing real data.

## 11. Subscriptions, Operations, and Support

### 11.1 Initial Subscription Policy

| Element | Approved Policy | 
| ----- | ----- | 
| **Plan** | Single plan in MVP with no multiple tiers. | 
| **Price** | 99 EGP/month. Founding customers preserve the 99 EGP/month rate while continuously subscribed. | 
| **Founding Customers** | Target 15 founding customers; white-glove onboarding and the 99 EGP/month rate while continuously subscribed, subject to launch terms. | 
| **Usage Limit** | Proposed precautionary operational limit of up to 1,000 students per account (not a paid tier); exact counting rules are deferred (DEF-11) and must be approved before enforcement. | 
| **Trial** | 14 days from account creation with immediate access. | 
| **Grace Period** | 7 days following trial/subscription expiration; full access continues. | 
| **ReadOnly** | Post-grace period: view/export only per the approved read-only matrix (SUB-11); operational writes blocked. ReadOnly is an access state, not a billing status. | 
| **Renewal during Active** | Adds the new period onto the current expiration date. | 
| **Renewal during GracePeriod** | Extends from the existing expiry date. | 
| **Renewal after ReadOnly** | New period starts from the payment verification date. | 
| **Initial Payment** | Vodafone Cash transfer, sending proof via WhatsApp, followed by manual review and activation by Platform Admin. | 
| **Payment Gateway** | Out of scope for Release 1; architecture must not preclude adding it later. | 
| **Suspension** | Separate from billing and access state. Types: `Admin`, `OwnerPause`. Reason and audit required. Release 1 default: login denied for all Tenant members; data retained. | 

### 11.2 Subscription, Access, and Suspension States

Three dimensions are tracked separately and must never be overloaded into one status enum.

**Subscription/billing lifecycle (`TenantSubscription.status`):**

| State | Description | Effective access |
| ----- | ----- | ----- | 
| **Trial** | Free trial is active. | Full product functionality. | 
| **Active** | Paid subscription is active. | Full product functionality. | 
| **GracePeriod** | Trial/period expired; within the 7-day grace window. | Full access continues during the 7 days. | 
| **ReadOnly** | Grace period expired without renewal. | View/export only per the read-only matrix. | 

There is no `Cancelled` subscription status in Release 1.

**Tenant access state (`TenantAccessState`):**

| Access state | Description |
| ----- | ----- | 
| **Full** | Normal operation; subject to role permissions and assistant assignments. |
| **ReadOnly** | Entitlement expired after grace; operations limited to the approved read-only matrix. |
| **Suspended** | A Tenant suspension is active; Release 1 default denies login for all Tenant members and retains data. |

Effective access precedence: `Suspended` > `ReadOnly` > `Full`. Lifting a suspension recomputes access from the subscription.

**Tenant suspension records (`TenantSuspension.suspension_type`):**

| Type | Description |
| ----- | ----- | 
| **Admin** | Platform-initiated suspension for abuse/violation or operational necessity. Requires reason, actor, and audit. Lifted only by Platform Admin. |
| **OwnerPause** | Teacher-initiated self-pause. Requires reason and audit. Login denied; data retained; reactivation via support after an ownership check. |

Per-reason feature-restriction policies are deferred. A suspension never changes the subscription status, and `ReadOnly` never creates a suspension.

### 11.3 Platform Admin Panel

* View teachers, total students, `Trial`/`Active` statuses, and subscriptions nearing expiration.

* Manage subscription activations, renewals, extensions, and manual payment logging/verification.

* Extend `Trial` or `Subscription` with a logged reason, duration, and actor.

* Manage teacher account suspensions with logged reasons and data preservation. Admin suspension and `OwnerPause` are separate from billing.

* View recent administrative actions and audit logs.

* Track support requests and accounts requiring intervention.

* Platform Admin is a separate platform-level principal with MFA, separate routes, and separate policies. It is never a Tenant role.

* Support data access requires an explicit, purpose-bound, time-limited `SupportAccessGrant` from the Teacher and is fully audited. No silent access. `Support Operator` is outside Release 1.

### 11.4 Recovery, Deletion, and Support Policy

* Password recovery is manual in Release 1 via WhatsApp support after support verifies account ownership. The approved policy (`DEF-08` / `DEF-T06`) is SOP only: reset the password only and revoke all active refresh tokens after reset. The action is logged in the `Audit Log` with an individually attributable Platform Admin/support operator identity in `audit_logs.platform_admin_user_id`; anonymous or shared actors are prohibited. No contact restoration, OTP, automated reset, messaging automation, public recovery endpoint, or new internal recovery tooling is included in Release 1. Public registration remains gated until the approved manual-recovery SOP and that individually attributable operator identity are available.

* No full ticketing system in MVP; support runs via WhatsApp and a simple in-app contact form.

* Teachers can pause their account usage (`OwnerPause` TenantSuspension) while preserving data and request reactivation via support after an ownership check.

* Teachers can request a structured export of their account data.

* Account deletion requests follow a separate workflow requiring ownership verification and explanation of deletion impacts and legal obligations.

* A proposed 90-day retention period after deletion/termination is **not** an approved rule. Retention, legal deletion, backup retention, DPIA, data residency, and children's-data safeguards are mandatory pre-pilot legal gates (`docs/governance/DEFERRED-AND-LEGAL.md`). Engineering must not invent them.

* Until the pre-pilot legal gates are complete, do not onboard real Students or guardians, do not import real student lists, do not issue real QR cards, and use synthetic/anonymized data for demos and testing. Do not claim legal compliance in product copy.

### 11.5 Initial Launch Plan

* Registration opens to interested teachers immediately upon passing Release 1 readiness criteria; no minimum waitlist threshold is required.

* Initial customer acquisition via direct outreach, personal networks, Facebook groups, and relevant teacher channels.

* Initial target is acquiring 15 active, engaged teachers, recognizing this target is a hypothesis/goal rather than a guaranteed outcome.

* Product founder handles personal onboarding for initial customers: setting up groups, students, importing data, issuing QR cards, and assisting with the first attendance session. Real student data is used only after the pre-pilot legal gates are complete.

* Feedback is collected systematically, and explicit permission is obtained before using any testimonial for marketing.

* The 15 founding customers receive the agreed founding offer (99 EGP/month while continuously subscribed) subject to continuity terms clearly announced at launch.

## 12. Measurement and Analytics

The product needs to measure usage behavior without over-collecting personal data. Analytics should clarify whether teachers reach core value and sustain ongoing usage.

| Proposed Event | When Logged? | Purpose | 
| ----- | ----- | ----- | 
| `AccountCreated` | Upon teacher account creation. | Measure sign-ups and acquisition source (when available). | 
| `OnboardingStepCompleted` | Upon completing an initial setup step. | Identify onboarding drop-off points. | 
| `FirstGroupCreated` | Upon creating the first group. | Measure account activation. | 
| `FirstStudentAdded` / `ImportCompleted` | Upon adding the first student or completing an import. | Measure database setup. | 
| `FirstSessionOpened` | Upon opening attendance for the first session. | Measure arrival at core value. | 
| `AttendanceRecorded` | Upon recording attendance (avoiding student PII in analytics tools). | Measure usage intensity. | 
| `QrScanSucceeded` / `Failed` | Upon QR scan success or failure. | Measure attendance experience reliability. | 
| `SubscriptionConverted` / `Renewed` | Upon trial conversion or renewal. | Measure revenue and retention. | 
| `SupportRequestCreated` | Upon submitting a support request. | Identify recurring issues. | 

## 13. Risks, Assumptions, and Open Points

### 13.1 Key Risks

| Risk | Potential Impact | Proposed Mitigation | 
| ----- | ----- | ----- | 
| **Difficulty acquiring initial customers** | Lack of real-world usage despite product completion. | Direct outreach, explanatory content, white-glove onboarding for initial teachers, and tracking rejection reasons. | 
| **Competitors already offer QR** | Weak differentiation if the product is merely a QR scanner. | Focus on ease of use, speed, simplicity, and smooth onboarding UX. | 
| **99 EGP price fails to cover ops/support** | Financial strain or pressure to raise prices prematurely. | Measure actual cost per Tenant, support volume, and retention before scaling. | 
| **QR abuse risks** | Recording attendance using a copied/shared QR card. | Unguessable revocable `Token`, student name confirmation prompt, and manual review flow. | 
| **Cross-teacher data leakage** | Severe damage to trust and user privacy. | Tenant isolation across all queries and exports, plus dedicated security testing. | 
| **Data loss** | Loss of student and attendance records. | Automated backups and regular restoration drills. | 
| **Single-person operational dependency** | Delays in support or manual subscription activation. | Documented SOPs, robust Admin panel, and auditable logs. | 

### 13.2 Assumptions to Validate

* A segment of independent teachers is willing to pay 99 EGP/month for simplicity and speed.

* QR scanning paired with manual search will cover most initial attendance recording needs.

* 10 to 15 customers can be serviced manually for activation, support, and payment collection.

* A 1,000-student soft limit per account is sufficient initially without introducing commercial tier complexity.

* Focusing on Preparatory and Secondary teachers across all subjects is an appropriate starting wedge.

### 13.3 Open Points to Resolve Before Affected Design/Implementation

| ID | Open Point | Resolution / Tracking | Target Milestone | 
| ----- | ----- | ----- | ----- | 
| **OPEN-01** | Subject representation. | **Resolved** by ACA-03: `TenantSubject` is Tenant-scoped with `IsPrimary`; each Group references exactly one `TenantSubject`. | Closed. | 
| **OPEN-02** | Definition of the 1,000-student operational cap counting rules. | Deferred: `DEF-11` in the Decision Register / `DEF-T09` in Deferred and Legal Register. | Before enforcing any cap. | 
| **OPEN-03** | Data retention and backup retention durations. | Deferred legal/operations gate: `LEGAL-04`, `LEGAL-12`, `DEF-13`, `DEF-T17`. | Before any real-data pilot / production launch. | 
| **OPEN-04** | Manual verification details for account recovery. | **Resolved policy** by `DEF-08` / `DEF-T06`: manual SOP only; ownership verification, password reset only, revoke all active refresh tokens, individual Platform Admin/support operator attribution in `audit_logs.platform_admin_user_id`; no contact restoration, OTP, automation, public endpoint, or new internal tooling. Public registration remains gated until the approved SOP and operator identity are available. | Before opening public registration (operational prerequisites). |
| **OPEN-05** | Schedule conflict rules across groups and sessions. | Deferred: `DEF-05` / `DEF-T03`. | Before scheduling UX/implementation. | 
| **OPEN-06** | Additional fees, taxes, or terms on the Founding Customers offer. | Deferred commercial/legal: `DEF-12` / `DEF-T10`. | Before announcing pricing & terms. | 
| **OPEN-07** | Numerical performance and availability targets. | Deferred: `DEF-10` / `DEF-T08`. | After infrastructure selection & before launch. | 

> The authoritative deferred/unresolved list is `docs/governance/DEFERRED-AND-LEGAL.md`. Once an item is deferred there, it does not block unrelated Release 1 work but does block the feature that depends on it.

> **Principle for Handling Open Points:** These open points do not block PRD preparation or high-level architectural design, but they do block locking in specific granular decisions prior to resolution. Assumptions must never be promoted to confirmed requirements without review.

## 14. Release 1 Acceptance Criteria

The release is not considered launch-ready merely because UI screens render. The following core scenarios must pass in a production-like staging environment:

* A new teacher can register via email or phone number and log in immediately, starting their 14-day trial without Admin intervention or OTP verification.

* A teacher cannot access another teacher's data via the UI, API, or exports, including direct object reference (IDOR) tampering attempts.

* A teacher can create an empty group and add students later, as well as create a student without a group.

* AcademicYears are Tenant-scoped; each Group references one AcademicYear; one primary TenantSubject exists by default and at most one is enforced; historical Groups are archived rather than deleted.

* A teacher can deactivate a student; active Enrollments end at the effective date, history is preserved, and the Student becomes `Inactive` (not `Archived`).

* A student can be checked in as makeup attendance in a same-Tenant, same-Subject Session of another Group; cross-subject or cross-tenant attendance is rejected.

* Monthly and PerSession payment statuses are generated with the correct inclusion rules, default to `Unpaid`, reject duplicates, and append history on change. Cancelled Sessions generate no PerSession statuses.

* An Attendance Assistant cannot access payment statuses or unassigned Groups; payment changes require `student_payments.manage`.

* A teacher can add students manually and via Excel import, reviewing invalid rows before confirming.

* A teacher can create a recurring schedule and future sessions, and edit a single session without altering the recurring schedule or historical records.

* A teacher or authorized assistant can open attendance and check students in via QR scan, search, or manual list.

* A student cannot be checked in twice in the same session, even during simultaneous scans from two devices.

* QR operations halt after attendance is closed, while authorized manual edits remain functional with audit logging.

* The student list is reviewed before confirming default `Absent` statuses upon closing a session.

* Session, student, and group reports render accurately, and common data can be exported to Excel/PDF.

* Assistant invitation, permission scoping, and revocation flows work properly, preventing assistants from accessing owner-only privileges.

* `Trial`, `Active`, `GracePeriod`, and `ReadOnly` subscription states transition accurately per agreed dates, supporting audited administrative extensions. Subscription status, Tenant access state, and suspension records remain separate.

* After GracePeriod, the ReadOnly matrix is enforced server-side: allowed view/export/renew/support actions work, while every blocked operation is rejected. Automatic Session and payment-status generation pause and reconcile only current/future periods after renewal without duplicates.

* A suspended Tenant is denied login for all Tenant members, data is retained, and only Platform Admin can lift an `Admin` suspension; `OwnerPause` reactivation requires support after an ownership check.

* Platform Admin is a separate principal with MFA; support data access requires an explicit, unexpired `SupportAccessGrant` and is audited.

* Platform Admin can log manual payments, activate subscriptions, and review administrative audit logs.

* Database restoration from a recent backup has been successfully executed and verified (not just checking backup file existence).

* Core interfaces operate smoothly in Arabic and RTL across desktop and mobile, and mobile cameras successfully scan QR codes in supported browsers.

## 15. Next Phase Deliverables After PRD Approval

| Phase | Deliverable | Notes | 
| ----- | ----- | ----- | 
| **Sprint 0 (complete)** | Decision Register, Glossary, Deferred/Legal Register, Module Ownership Map, PostgreSQL ERD, reconciled PRD/Domain Model/Architecture, ratified Constitution. | Baseline is consistent and approved; no application code. | 
| **Sprint 1** | Solution foundation: repository/solution scaffolding, module projects, PostgreSQL/EF Core setup, migration orchestration, authentication skeleton, CI, test harness, and architecture tests. | Must follow the Decision Register, Module Ownership Map, and Constitution. Do not implement product features yet. | 
| **Sprint 2+** | Vertical slices for academic setup, scheduling, attendance, payments, subscriptions, and platform administration. | Each slice must include tests, authorization, audit, and documentation. | 
| **UX/UI** | Information Architecture, User Flows, and responsive RTL Wireframes. | Prioritize registration, students, groups, attendance, and payment status. | 
| **API & Security** | API contracts, permissions, validation, Rate Limiting, CSRF/CORS, and Auditing. | Includes Tenant isolation, authentication, and concurrency test suites. | 
| **Delivery Plan** | Epics, User Stories, Backlog, Sprints, and QA/Launch plan. | Sequence execution around the primary value journey: Group → Students → Attendance → Payment Status. |

## Appendix A: Glossary

| Term | Meaning in This Product | 
| ----- | ----- | 
| **Tenant** | A teacher's account and its isolated data boundaries. | 
| **Multi-Tenancy** | Hosting multiple teacher accounts within a single platform instance while strictly isolating each account's data. | 
| **Enrollment** | The period of a student's association with a group, including start and end dates. | 
| **Session** | An actual or scheduled meeting for a group on a specific date and time. | 
| **Attendance Record** | A record of a single student's attendance status in a single session. | 
| **PWA** | Progressive Web App; a web application installable onto a device from the browser. | 
| **Read-only** | A mode permitting data and report viewing without making modifications. | 
| **Grace Period** | A buffer period following subscription expiration before transitioning to `ReadOnly`. | 
| **Audit Log** | A non-operational log documenting who made a significant change, when, and what changed. | 
| **HID QR Reader** | An external hardware QR scanner emulating a keyboard that inputs scanned codes directly into text fields. | 
| **Founding Customers** | The initial cohort of 15 customers receiving white-glove onboarding and the 99 EGP/month founding rate while continuously subscribed. | 
| **AcademicYear** | A Tenant-scoped academic period. Each Group belongs to one AcademicYear; Students persist across years. | 
| **TenantSubject / Primary Subject** | A subject available to a Tenant; one is marked primary by default, and at most one primary exists per Tenant. | 
| **PaymentCycle** | The Group-level student payment tracking mode: `Monthly` or `PerSession`. No `None`. | 
| **StudentPaymentStatus** | A `Paid`/`Unpaid` tracking flag per Student + Group + month or Session. Not a money ledger. | 
| **AttendanceType** | `Regular` or `Makeup`; makeup requires the same Tenant and Subject and references the original Enrollment. | 
| **Makeup Attendance** | Attendance by a Student in a same-Tenant, same-Subject Session of another Group without transferring Enrollment. | 
| **TenantAccessState** | Effective access state: `Full`, `ReadOnly`, or `Suspended`; separate from subscription status. | 
| **TenantSuspension** | Separate account-level suspension record: `Admin` or `OwnerPause`. | 
| **PlatformPaymentRecord** | A teacher-to-platform payment record, distinct from student payment status. | 
| **StudentGuardian** | Optional contact details for one parent/guardian; no guardian login. | 

Canonical entity names, status values, and naming conventions are maintained in `docs/governance/GLOSSARY.md`.

## Appendix B: Post-MVP Backlog Priorities

| Feature | Reason for Deferral | 
| ----- | ----- | 
| **OTP / Email Verification & Reset** | Avoid messaging/email provider costs and integration complexity initially; recovery is manual. | 
| **Online Payment Gateway** | Requires integration overhead, compliance, and transaction fees; collection starts manually. | 
| **Student Financial Management (beyond status tracking)** | Larger scope requiring separate analysis for amounts, balances, installments, arrears, receipts, and accounting. | 
| **Student & Parent Portal** | Not essential for solving the teacher's core daily operational bottleneck in Release 1. | 
| **Video & E-Learning** | High hosting costs, DRM/content protection overhead, and a different subscription model. | 
| **Automated Notifications & WhatsApp API** | Ongoing operational cost; support/communication starts manually alongside in-app alerts. | 
| **Offline Mode & Sync** | High complexity around data synchronization and conflict resolution; Release 1 is online-only. | 
| **Branch & Center Management** | Initial focus is strictly on the independent teacher. | 
| **Geofenced Attendance & Advanced Anti-Sharing** | Deferred to avoid complicating the check-in UX before validating actual market need. | 

## Conclusion

This document defines a tightly scoped initial release aimed at solving a clear operational problem: organizing students, academic years, groups, sessions, attendance recording, and payment-status tracking for the independent teacher. The success of Release 1 should remain tied to ease of use, reliability, recurring usage, and willingness to pay—not the sheer count of implemented features. The Sprint 0 baseline resolves the priority open points or tracks them explicitly in the Deferred and Legal Register.

### Approval Decision

This version (`PRD v2.0`) is the approved **Release 1 Baseline**. It supersedes PRD v1.0 and is consistent with the Decision Register, Domain Model v2.0, ERD v2.0, Architecture v1.0, and Constitution v1.0. Subsequent changes must be recorded explicitly in the Decision Register with rationale and affected documents.