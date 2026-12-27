# Deferred Features, Unresolved Decisions, and Legal Gates

**Document:** Release 1 Deferred and Legal Register  
**Version:** 1.0  
**Date:** 14 December 2026  
**Amended:** 25 December 2026 — `DEF-T05`, `DEF-T06`, and `DEF-T13` resolved by approved decisions
**Status:** Approved — Release 1 boundary  
**Companion to:** `docs/governance/DECISION-REGISTER.md`

---

## 1. Purpose

This register makes the Release 1 boundary explicit. It prevents three failure modes:

1. Building a deferred feature because an older design document mentioned it.
2. Treating an unresolved technical question as if it had been decided.
3. Processing children's personal data before the required legal and privacy safeguards exist.

Nothing in this register is an implementation instruction. A deferred item requires a new explicit decision before work starts.

---

## 2. Deferred features

| ID | Deferred feature | Why deferred | Re-entry gate |
| :--- | :--- | :--- | :--- |
| **DEF-F01** | `ConsentRecord` and consent workflow | The current ERD proposal is not legally approved. A technical table does not establish consent sufficiency. | Egyptian legal/privacy review defines the consent policy and evidence requirements. |
| **DEF-F02** | Student payment amounts, balances, installments, partial payments, arrears, receipts, expenses, accounting, profit/loss | Release 1 tracks `Paid`/`Unpaid` only. | A new product decision and a separate financial data model. |
| **DEF-F03** | Cross-group makeup payment rules | No approved rule exists for charging/collecting makeup visits. | A specific product decision covering host Group, original Group, and payment cycle. |
| **DEF-F04** | `Cancelled` subscription status and cancellation workflow | No approved cancellation workflow. Adding a terminal status would conflate billing and access. | A product decision defining cancellation, data retention, refunds, and reactivation. |
| **DEF-F05** | Support Operator role and support ticketing | Outside Release 1. Support access is handled by Platform Admin grants. | A security/product decision and a permission model. |
| **DEF-F06** | Multi-tenant switching and multiple active memberships | Release 1 enforces one active membership and one owned Tenant per User. | A product/security decision plus a Tenant chooser and per-Tenant authorization design. |
| **DEF-F07** | Student/parent portal and student login | No student-facing identity in Release 1. | A new product scope decision. |
| **DEF-F08** | Online learning, video hosting, live streaming, exams, homework | Different product and cost model. | A new product scope decision. |
| **DEF-F09** | Automated payment gateway | Manual proof and admin verification only. | Commercial/legal decision and integration design. |
| **DEF-F10** | Automated WhatsApp/SMS/email notifications | Manual support and in-app notifications only. | Provider/cost decision and consent/opt-out design. |
| **DEF-F11** | Offline mode and sync | Online-only in Release 1. | A conflict-resolution and sync design. |
| **DEF-F12** | Branches, rooms, and center hierarchy | Initial focus is the independent Teacher. | A new tenancy/resource model. |
| **DEF-F13** | Geofenced attendance and advanced anti-sharing | Not needed to validate the core attendance workflow. | A product/security decision. |
| **DEF-F14** | Multiple guardians per Student | One optional guardian record in Release 1. | A domain model change. |
| **DEF-F15** | Student `Archived` status | Removed; `Active`/`Inactive` is sufficient. | A product decision if a distinct archive lifecycle becomes necessary. |
| **DEF-F16** | `ActualStartedAtUtc` on Session | No concrete product requirement. Planned start and attendance-open time are sufficient. | A product decision requiring actual teaching-start reporting. |
| **DEF-F17** | Native PostgreSQL enum types | Use `text` + `CHECK` constraints for simpler migrations. | A technical decision if native enums become preferable. |
| **DEF-F18** | Outbox pattern, external brokers, distributed transactions | Not justified by Release 1 reliability requirements. | A concrete reliability requirement and an architecture decision. |
| **DEF-F19** | Redis as a mandatory dependency | Not required for the single-instance MVP. | A scaling/performance requirement. |
| **DEF-F20** | Microservices, Kubernetes, event sourcing, CQRS read replicas | Out of scope for Release 1. | A new architecture decision. |

---

## 3. Unresolved technical and product decisions

These are not legal gates. They are design details that must be settled before the affected feature is implemented. They do not block Sprint 1 solution foundation unless explicitly noted.

| ID | Unresolved decision | Affected area | Target stage |
| :--- | :--- | :--- | :--- |
| **DEF-T01** | QR token hash-only vs encrypted/reprint strategy | Attendance, security | Security design, before QR implementation |
| **DEF-T02** | Per-reason suspension feature-restriction matrix | Authorization | Before implementing suspension variants |
| **DEF-T03** | Schedule conflict rules across Groups and Sessions | Scheduling | Before scheduling UX/implementation |
| **DEF-T04** | Session generation horizon, holidays, and DST reconciliation | Scheduling/background jobs | Sprint 1/2 technical design |
| **DEF-T07** | Reporting read models and cross-module query strategy | Reporting/architecture | Before reporting implementation |
| **DEF-T08** | Numerical performance and availability targets | Non-functional | After hosting selection/prototype |
| **DEF-T09** | 1,000-student operational cap counting rules | Commercial/product | Before subscription limit enforcement |
| **DEF-T10** | Tax, currency, and detailed founding-customer terms | Commercial/legal | Before announcing pricing |
| **DEF-T11** | Backup RPO/RTO and restore-drill schedule | Operations | Before production launch |
| **DEF-T12** | Observability targets and alert thresholds | Operations | Before production launch |
| **DEF-T14** | PWA/service-worker and offline-indicator details | Frontend | Sprint 2/3 |
| **DEF-T15** | Arabic/RTL implementation and font/localization details | Frontend | Sprint 2/3 |
| **DEF-T16** | Platform support-access UX and evidence capture | Security/UX | Before support access implementation |
| **DEF-T17** | Audit retention duration and legal-hold rules | Audit/legal | Legal review |
| **DEF-T18** | Subject-catalog maintenance and alias policy | Product/admin | Before subject administration |
| **DEF-T19** | Enrollment overlap/backdating validation details | Academic data | Sprint 2 |
| **DEF-T20** | StudentCode allocation mechanism | Academic data | Sprint 1/2 |
| **DEF-T21** | Tenant time-zone UI (default `Africa/Cairo`) | Tenant settings | Post-MVP unless approved |
| **DEF-T22** | Idempotency-key retention and storage details | API/infrastructure | Sprint 1 |
| **DEF-T23** | Rate-limiting store for multi-instance deployment | Security/infrastructure | Before scaling out |
| **DEF-T24** | Platform Admin MFA recovery procedure | Security/operations | Before production launch |
| **DEF-T25** | Actor attribution for automatically generated Sessions and Monthly payment statuses (system actor vs accountable membership); Decision Register `DEF-24` | Data model/audit | Before automatic generation implementation |

### 3.1 Resolved decisions (approved 25 December 2026)

These IDs remain stable for traceability and are no longer deferred. Each resolution is binding in Release 1 once propagated; see `docs/governance/DECISION-REGISTER.md` for the full register entries.

| ID | Resolved decision | Resolution (approved) |
| :--- | :--- | :--- |
| **DEF-T05** | Email/phone normalization and uniqueness policy (Decision Register `DEF-07`) | Trim email and normalize to uppercase in `normalized_email`; validate syntax and length. Accept common Egyptian mobile formats (leading `0`, `+20`, `0020`, spaces, hyphens), validate Egyptian mobile numbers and length, and normalize to digits-only international form with country code `20` and no `+` (for example `201012345678`) in `normalized_phone`. Both email and phone may be supplied, but at least one is required. Login input containing `@` is classified as email; otherwise it is normalized as a phone number. Uniqueness uses the approved partial unique indexes on normalized values. Duplicate/conflict responses are stable and non-enumerating and do not reveal whether email or phone matched. Contact changes still require current-password confirmation and do not add a new refresh-token revocation reason. |
| **DEF-T06** | Manual account-recovery verification SOP (Decision Register `DEF-08`) | Manual account recovery is a support SOP only: verify ownership, reset the password only, and revoke all active refresh tokens after reset. The SOP must require an individually attributable Platform Admin/support operator identity recorded in `audit_logs.platform_admin_user_id`; no anonymous or shared actor. No contact restoration, OTP, automated reset, messaging automation, public recovery endpoint, or new internal tooling is in the Sprint 2 slice. Public registration remains gated until the approved SOP and required attributable identity are available. |
| **DEF-T13** | Migration orchestration mechanism across module-owned migrations (Decision Register `DEF-15`) | Use a dedicated deployment-time migration runner with per-module migration histories in the shared `public` schema. Apply migrations in the approved ownership-map order: Identity & Access (`users`, `refresh_tokens`) → Tenant Workspace (`tenants`) → Identity & Access (`tenant_memberships`) → Platform Operations (`plans`, `tenant_subscriptions`, `audit_logs`). A shared PostgreSQL advisory lock serializes concurrent deployments. Do not run migrations on API startup; runtime DDL is prohibited. The single approved `plans` row is provisioned through the approved migration/seed step once defined. |

---

## 4. Mandatory legal and privacy gates before a real-data pilot

The following are **pre-pilot gates**, not engineering preferences. Do not process real children's personal data until they are completed and approved.

| ID | Gate | Why it matters | Evidence required |
| :--- | :--- | :--- | :--- |
| **LEGAL-01** | Egyptian legal review of the product's controller/processor roles | Determines who is responsible for children's data and what the Teacher/platform must do. | Written legal opinion or approved policy. |
| **LEGAL-02** | Children's-data protection and parental/guardian consent policy | The platform processes minors' data; consent and notice requirements must be defined. | Approved consent policy, notice text, and evidence model. |
| **LEGAL-03** | DPIA or equivalent privacy risk assessment | Identifies risks from attendance, QR cards, guardian contact data, and support access. | Completed DPIA with mitigations. |
| **LEGAL-04** | Retention and deletion policy | The current 90-day proposal is not legally approved. | Approved retention schedule and deletion procedure. |
| **LEGAL-05** | Data residency and hosting-region decision | Cross-border transfer may create legal obligations. | Approved hosting region and transfer basis. |
| **LEGAL-06** | Privacy notice and terms of service | Teachers and guardians must be informed of data use. | Approved public documents. |
| **LEGAL-07** | Data subject request procedure (access, correction, deletion) | Children/guardians may have rights that must be operable. | Documented SOP and ownership. |
| **LEGAL-08** | Breach notification and incident-response procedure | Legal notification duties may apply. | Approved incident-response plan. |
| **LEGAL-09** | Vendor/data-processor agreements | Hosting, backups, monitoring, and messaging vendors may process personal data. | Signed or approved agreements. |
| **LEGAL-10** | Consent/evidence model for `ConsentRecord` | The current ERD table is not legally sufficient by itself. | Legal-approved technical requirements. |
| **LEGAL-11** | Children's-data safeguards in support access | Platform support must not become an uncontrolled data-access path. | Approved support-access policy, purpose limitation, audit, and training. |
| **LEGAL-12** | Backup retention and legal hold | Backups may retain deleted data beyond the deletion request. | Approved backup-retention and legal-hold policy. |

### 4.1 Pilot guardrail

Until LEGAL-01 through LEGAL-12 are complete:

- Do not onboard real Students or guardians.
- Do not import real student lists.
- Do not issue real QR cards.
- Use synthetic or anonymized data for demos and testing.
- Do not claim legal compliance in product copy.

---

## 5. Release 1 boundary summary

### 5.1 Included

- Teacher Tenant, one owner, assistants, one active membership per User.
- Students, optional guardian contact, subjects, primary subject, AcademicYear, Groups, Enrollments.
- Group schedules, Sessions, extra Sessions, cancellation/rescheduling under the approved lifecycle.
- QR and manual attendance, late calculation, attendance close/review, audit history.
- Makeup attendance across same-Tenant, same-Subject Groups.
- AssistantGroupAssignment for Attendance Assistants.
- Student payment tracking: `Paid`/`Unpaid`, Monthly or PerSession.
- Platform subscription: Trial, Active, GracePeriod, ReadOnly, manual payment verification.
- Read-only access matrix.
- Platform Admin with MFA, support access grants, suspension records, audit logs.
- Reports and Excel/PDF exports.

### 5.2 Excluded

- Student payment amounts, balances, installments, arrears, receipts, accounting.
- Student/parent portal, online learning, automated messaging, offline sync, branches.
- Multi-tenant switching, multiple active memberships, Support Operator.
- ConsentRecord technical model until legal review.
- Payment gateway, microservices, brokers, event sourcing, Kubernetes, mandatory Redis.

---

## 6. Change control

1. A deferred item cannot enter Release 1 through an implementation shortcut.
2. A new decision must be added to `docs/governance/DECISION-REGISTER.md` with rationale and affected documents.
3. Legal gates must be evidenced, not asserted. "Legal reviewed" without a written artifact is not sufficient.
4. If an implementation task depends on a deferred item, stop and report the dependency.

---

**End of Deferred and Legal Register**
