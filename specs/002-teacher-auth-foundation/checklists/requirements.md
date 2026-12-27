# Specification Quality Checklist: Sprint 2 - Teacher Authentication and Account Foundation

**Purpose**: Validate specification completeness and quality before proceeding to planning
**Created**: 2026-12-25
**Feature**: [spec.md](../spec.md)

## Content Quality

- [x] No implementation details (languages, frameworks, APIs)
- [x] Focused on user value and business needs
- [x] Written for non-technical stakeholders
- [x] All mandatory sections completed

## Requirement Completeness

- [x] No [NEEDS CLARIFICATION] markers remain
- [x] Requirements are testable and unambiguous
- [x] Success criteria are measurable
- [x] Success criteria are technology-agnostic (no implementation details)
- [x] All acceptance scenarios are defined
- [x] Edge cases are identified
- [x] Scope is clearly bounded
- [x] Dependencies and assumptions identified

## Feature Readiness

- [x] All functional requirements have clear acceptance criteria
- [x] User scenarios cover primary flows
- [x] Feature meets measurable outcomes defined in Success Criteria
- [x] No implementation details leak into specification

## Notes

- **Validation result (2026-12-25)**: 16 of 16 checklist items pass. The Identity schema mapping clarification (FR-029) and the three Sprint 2 policy clarifications (`DEF-T05`/`DEF-07`, `DEF-T06`/`DEF-08`, `DEF-T13`/`DEF-15`) are recorded in the specification; no `[NEEDS CLARIFICATION]` marker remains.
- **Approved constraints vs implementation details**: Technology names (ASP.NET Core, ASP.NET Core Identity, PostgreSQL/EF Core/Npgsql, Serilog, xUnit, Docker Compose, GitHub Actions, ProblemDetails) appear only as binding constraints from the approved Architecture, ADRs, ERD, and Constitution, or where the user explicitly required the approved stack. User stories and Success Criteria remain outcome-focused; no speculative design choices are introduced.
- **Resolved clarification — Identity schema mapping**: FR-029 requires ASP.NET Core Identity custom user/role stores and EF Core mappings to the approved `users`, `roles`, and related ERD tables. No `AspNet*` tables, Identity optional stores for absent tables, or approved table renames are allowed; architecture/schema tests enforce this.
- **Resolved policy — `DEF-07`/`DEF-T05` (email/phone canonicalization and uniqueness)**: Trim and uppercase-normalize email; validate Egyptian mobile numbers and normalize common formats (leading `0`, `+20`, `0020`, spaces, hyphens) to digits-only international form with country code `20` and no `+` (e.g. `201012345678`); both identifiers may be supplied with at least one required; login input containing `@` is email, otherwise phone; uniqueness uses the approved partial unique indexes; duplicate/conflict responses are stable and non-enumerating; contact changes require current-password confirmation and add no new refresh-token revocation reason.
- **Resolved policy with remaining launch gate — `DEF-T06`/`DEF-08` (manual account recovery; Decision Register `DEF-08`)**: Manual account recovery is a support SOP only: ownership verification, password reset only, and revoke all active refresh tokens after reset, with attribution to an individually attributable Platform Admin/support operator identity in `audit_logs.platform_admin_user_id` (no anonymous/shared actor). No contact restoration, OTP, automated reset, messaging automation, public recovery endpoint, or new internal recovery tooling is in the slice. Public registration remains gated until the approved SOP and required attributable operator identity are actually available.
- **Resolved decision and remaining implementation hold — `DEF-T13`/`DEF-15` (migration orchestration)**: Dedicated deployment-time migration runner with per-module migration histories in the shared `public` schema, ownership-map order, and a shared PostgreSQL advisory lock serializing concurrent deployments; migrations never run on API startup and runtime DDL is prohibited; the single approved `plans` row is provisioned via the approved migration/seed step once defined. This planning step generates/applies no migration, code, seed, or dependency, and `tasks.md` / implementation require explicit user authorization.
- **Scope boundaries verified**: Angular screens/auth integration are excluded and recorded as a later-slice dependency; assistant invitations, RBAC beyond auth needs, Platform Admin/MFA, automated recovery/OTP/messaging, student/parent accounts, payments/accounting, and other business features are excluded. Sprint 1 housekeeping is not included in this feature. Baseline governance and source-of-truth documents were updated only under explicit user approval for the three resolutions; no application code, migrations, seed data, or `tasks.md` were created.
- **Traceability summary**: 6 prioritized, independently testable user stories; 32 functional requirements; 10 measurable success criteria; 34 acceptance scenarios; 20 edge cases; Key Entities covering User, RefreshToken, Tenant, TenantMembership, TenantSubscription/Plan, and AuditLog; dedicated Automated Test Expectations table covering registration atomicity, login, token issuance/storage, rotation/reuse/revocation, tenant isolation, password/contact management, manual recovery/public-launch gating, CSRF/CORS/transport/rate limits, secret leakage/audit integrity, and schema/architecture/migration guards.
- **Requirement sources**: Approved PRD ACC-01-ACC-09 and TEN-01-TEN-05, Domain Model tenancy/identity/subscription/audit rules, ERD schema/constraints, Architecture sections 9-14/18-19, ADR-001, ADR-003, Module Ownership Map, Decision Register §8.1, Deferred and Legal Register §3.1 (and remaining deferred/legal gates), Glossary canonical terminology/statuses, Constitution, and AGENTS.md. No remaining deferred or legal gate is implemented or bypassed.
