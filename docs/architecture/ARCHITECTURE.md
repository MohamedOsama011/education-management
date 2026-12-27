# Education Management SaaS — Architecture

**Document Version:** 1.0\
**Architecture Baseline:** v1.0\
**Status:** Approved — Release 1 baseline\
**Product:** Education Business Management SaaS\
**Release:** Release 1 — Core MVP\
**Date:** 14 December 2026

---

## 1. Purpose

This document describes the technical architecture and engineering constraints for the Education Management SaaS.

It is the architectural reference for developers and AI coding agents working on the project.

It complements, but does not replace:

- `docs/product/PRD.md` — Product requirements and scope.
- `docs/product/DOMAIN-MODEL.md` — Business concepts and rules.
- `docs/product/ERD.md` — PostgreSQL logical data model and relationships.
- `docs/governance/DECISION-REGISTER.md` — Approved/deferred decisions.
- `docs/governance/GLOSSARY.md` — Canonical terminology and status values.
- `docs/architecture/MODULE-OWNERSHIP-MAP.md` — Module-to-table ownership and cross-module policy.
- `.specify/memory/constitution.md` — Engineering principles and quality gates.

If a technical implementation conflicts with an approved business rule, the business rule must not be silently changed. The conflict must be reported and resolved explicitly.

Precedence: PRD (product scope/requirements) → Domain Model (vocabulary/entities/invariants) → ERD (logical data model) → Architecture (technical implementation). A newer approved decision supersedes older text only after it is propagated to every affected document.

## 2. Architecture Overview

### 2.1 Architectural Style

The application uses a **Modular Monolith** architecture with Clean Architecture principles applied inside each module.

The system will be deployed as one application initially, with independently organized business modules.

Each module:

- Owns its business logic.
- Owns its data access and persistence configuration.
- Exposes explicit contracts for other modules.
- Must not expose internal domain entities or its DbContext to other modules.

### 2.2 Why Modular Monolith?

This approach is selected because:

- The project is initially maintained by one developer.
- The MVP requires low operational and infrastructure costs.
- Independent module boundaries improve maintainability.
- It avoids the deployment and distributed-systems complexity of microservices.
- Future extraction of a module into a separate service remains possible if justified by real requirements.

Microservices, distributed databases, and external message brokers are out of scope for Release 1.

## 3. Technology Stack

| Area                | Technology                             |
| ------------------- | -------------------------------------- |
| Backend             | ASP.NET Core / .NET                    |
| Frontend            | Angular + TypeScript                   |
| Database            | PostgreSQL 16+                        |
| ORM                 | Entity Framework Core                  |
| PostgreSQL Provider | Npgsql                                 |
| Application Pattern | Pragmatic CQRS                         |
| Mediator            | MediatR (approved; licence tier verified before use — ADR-002) |
| Validation          | FluentValidation                       |
| Authentication      | ASP.NET Core Identity                  |
| API Style           | REST                                   |
| API Documentation   | OpenAPI / Swagger                      |
| Logging             | Serilog                                |
| Backend Tests       | xUnit                                  |
| Local Environment   | Docker Compose                         |
| CI                  | GitHub Actions                         |

Use supported stable versions at implementation time. Do not hard-code package versions in this document.

## 4. Solution Structure

Each business module is an independent .NET project (`.csproj`).

Clean Architecture layers are folders inside each module project, not separate projects.

```text
backend/
  EducationManagement.sln
  src/
    EducationManagement.API/

    EducationManagement.Modules.IdentityAccess/
      Domain/
      Application/
      Infrastructure/

    EducationManagement.Modules.TenantWorkspace/
      Domain/
      Application/
      Infrastructure/

    EducationManagement.Modules.AcademicManagement/
      Domain/
      Application/
      Infrastructure/

    EducationManagement.Modules.Scheduling/
      Domain/
      Application/
      Infrastructure/

    EducationManagement.Modules.Attendance/
      Domain/
      Application/
      Infrastructure/

    EducationManagement.Modules.StudentPayments/
      Domain/
      Application/
      Infrastructure/

    EducationManagement.Modules.PlatformOperations/
      Domain/
      Application/
      Infrastructure/

    EducationManagement.BuildingBlocks/

  tests/
    EducationManagement.UnitTests/
    EducationManagement.IntegrationTests/
    EducationManagement.ArchitectureTests/

frontend/
  (Angular workspace — created during Sprint 1 or the first frontend slice)
```

The `backend/` and `frontend/` directories are intentionally empty in Sprint 0. The exact project names may be adjusted during scaffolding, but the module boundaries and ownership rules must be preserved.

## 5. Module Boundaries and Responsibilities

### 5.1 Identity & Access

Owns:

- User authentication identities and refresh-token families.
- Password management.
- Tenant memberships (one active membership per User; one owner per Tenant).
- Roles and permissions.
- Assistant invitations and redemption rules.
- AssistantGroupAssignment records (effective-dated Group scoping for Attendance Assistants).
- PlatformAdmin identity (separate platform-level principal, MFA required).
- Authorization-related policies and contracts.

### 5.2 Tenant Workspace

Owns:

- Teacher workspace profile and Tenant ownership.
- Tenant-level settings: time zone (`Africa/Cairo` default), default late-grace minutes.
- Tenant access state (`Full`, `ReadOnly`, `Suspended`).
- Tenant-scoped sequence allocation.
- Workspace lifecycle and configuration.

### 5.3 Academic Management

Owns:

- Students and optional guardian contact records (`StudentGuardian`).
- Subject catalog references and Tenant subjects (including `IsPrimary`).
- Academic years.
- Groups (including `PaymentCycle`, status, optional name).
- Enrollments and group participation history.

### 5.4 Scheduling

Owns:

- Group schedules.
- Recurrence rules.
- Schedule versions.
- Sessions and their lifecycle timestamps.
- Session generation, rescheduling, cancellation, and audited Session-time changes.

### 5.5 Attendance

Owns:

- Attendance records, including `Regular` and `Makeup` attendance.
- Attendance eligibility validation through public contracts.
- QR token lifecycle.
- QR scanning workflows.
- Manual attendance.
- Attendance close/review and concurrency protection.
- Attendance correction history.

### 5.6 Student Payments

Owns the basic student payment tracking feature only:

- `Paid` / `Unpaid` status.
- Group-level `PaymentCycle`: `Monthly` or `PerSession`.
- Monthly and per-session status generation.
- Payment status update history.
- Payment-status permissions (`student_payments.manage`) and read-only behavior.

No monetary amounts, balances, installments, arrears, receipts, expenses, or accounting features are included in Release 1. Cross-group makeup payment rules are outside Release 1.

### 5.7 Platform Operations

Owns:

- SaaS subscriptions (`Trial`, `Active`, `GracePeriod`, `ReadOnly`).
- Platform payment records and manual verification.
- Trial and renewal lifecycle.
- Grace period and read-only entitlement.
- Tenant suspension records (`Admin`, `OwnerPause`).
- Platform administration and support access grants.
- Platform-level audit operations.
- Background jobs and execution records.
- API idempotency keys.

## 6. Clean Architecture Layer Responsibilities

Each module follows these dependency rules.

### Domain

Contains:

- Domain entities and value objects.
- Business rules and invariants.
- Domain services where necessary.
- Domain events.
- Domain-level abstractions only when justified.

Must not depend on Application, Infrastructure, API, or other business modules.

### Application

Contains:

- Use cases.
- Commands and queries.
- Handlers.
- Application services and orchestration.
- Validation.
- Contracts and interfaces required by the use cases.
- Application-level event handling abstractions.

Depends on its own Domain layer.

### Infrastructure

Contains:

- EF Core DbContext.
- Entity configurations.
- Migrations.
- Repository implementations when needed.
- External service integrations.
- Persistence implementations.
- Technical implementations of Application interfaces.

Depends on its own Application and Domain layers.

### API

Contains:

- HTTP endpoints and controllers.
- Authentication and authorization configuration.
- Request/response DTOs.
- Middleware and API composition.
- Dependency injection and module registration.
- OpenAPI configuration.

Controllers must not contain business logic.

## 7. Module Dependency Rules

1. Modules must not reference another module's Domain or Infrastructure implementation directly.
2. Modules communicate through explicit public contracts.
3. No module may access another module's DbContext.
4. No module may directly query or modify another module's tables through its internal persistence implementation.
5. Do not expose internal domain entities as public contracts.
6. No circular module dependencies are allowed.
7. BuildingBlocks must not reference business modules.
8. BuildingBlocks must contain only genuinely shared technical abstractions.
9. API acts as the composition root and wires module dependencies.
10. Shared abstractions must not become a dumping ground for business logic.
11. Every table MUST have exactly one owning module, recorded in `docs/architecture/MODULE-OWNERSHIP-MAP.md`.
12. Cross-module foreign keys are permitted only when they enforce a hard invariant, must be documented in the ownership map, and do not grant code-level table access.
13. Cross-module reads use public query contracts or dedicated read models. Cross-module reporting must not join across module DbContexts.

## 8. Inter-Module Communication

The application uses a hybrid communication strategy.

### 8.1 Synchronous Contracts

Use explicit module contracts when a use case requires an immediate response or validation from another module.

Communication is in-process. Do not use HTTP between modules.

### 8.2 Internal Events

Use internal application/domain events when other modules need to react to an important state change.

Examples:

- Student deactivated.
- Enrollment transferred.
- Session created.
- Attendance finalized.
- Subscription changed.

Events must be handled safely and must not assume that delivery automatically guarantees successful processing.

### 8.3 Event Processing Requirements

- Handlers must be idempotent where duplicate execution is possible.
- Failures must be observable and recoverable.
- Retry behavior must be explicit.
- Event payloads must contain only the information required by consumers.
- Do not introduce RabbitMQ, Kafka, or another external broker in Release 1.

## 9. Cross-Module Transactions

Some business operations require coordinated changes across modules.

### 9.1 Approved mechanism (AD-003, ADR-003)

- Keep invariants and transactional workflows inside the owning module whenever possible.
- Prefer avoiding cross-module write transactions through correct ownership and workflow design.
- Use public module contracts for synchronous communication.
- Modules must never access another module's DbContext or tables directly.
- For a genuinely necessary immediate-consistency workflow, use an explicit application-level transaction coordinator with a shared PostgreSQL connection/transaction and EF Core `UseTransaction` where appropriate.
- Each participating DbContext enlists in the same transaction; do not open a second connection.
- Rollback behavior, failure handling, and idempotency must be tested.
- Do not introduce distributed transactions, RabbitMQ, Kafka, or unnecessary microservices.
- Do not introduce an Outbox by default; propose it only if a concrete reliability requirement justifies it.
- Operations that do not require immediate consistency may use internal events.

### 9.2 Workflows requiring the coordinator

The following workflows may require immediate consistency and must use the approved coordinator when they do:

| Workflow | Participating modules |
| :--- | :--- |
| Teacher signup | Identity & Access, Tenant Workspace, Platform Operations |
| Assistant invitation redemption | Identity & Access, Tenant Workspace |
| Student deactivation | Academic Management, Attendance (read), Student Payments (read) |
| Enrollment transfer | Academic Management |
| Attendance close | Scheduling, Attendance, Student Payments |
| Subscription renewal | Platform Operations, Tenant Workspace |
| Suspension/lift | Platform Operations, Tenant Workspace |
| Support access grant | Platform Operations |

See `docs/architecture/MODULE-OWNERSHIP-MAP.md` §8 for the canonical list.

Do not implement cross-module transactions by bypassing module contracts.

## 10. CQRS

Use pragmatic CQRS within modules.

- Commands represent state-changing use cases.
- Queries represent read use cases.
- Handlers contain application orchestration.
- Read and write operations may use the same PostgreSQL database.
- No separate read database or event sourcing is required.

Do not introduce unnecessary abstractions for trivial operations.

MediatR is approved for Release 1 (ADR-002). Verify the applicable licence tier before adding the package and do not commit licence keys or licence files. Keep handlers module-local; do not use MediatR to hide cross-module table access.

## 11. Database Architecture

### 11.1 Database Strategy

- One PostgreSQL 16+ database with the Npgsql EF Core provider.
- One shared schema.
- Independent DbContext per module.
- Independent migrations per module, applied at deployment by the approved migration runner (§11.3); migrations are not run on API startup.
- Each module owns its persistence configuration.
- Every table has exactly one owning module, recorded in `docs/architecture/MODULE-OWNERSHIP-MAP.md`.

### 11.2 Database Conventions

Approved conventions (ADR-005):

- UUID primary keys (`uuid`), default `gen_random_uuid()`.
- Instants use `timestamptz` and `_at_utc` naming; date-only values use `date`; local schedule times use `time`.
- `text` or bounded `varchar(n)` for strings; `numeric(12,2)` only for platform money; `jsonb` for redacted audit payloads; `boolean` instead of `bit`.
- `snake_case` database naming; plural tables, singular columns.
- Explicit primary keys, foreign keys, unique constraints, check constraints, and indexes with `pk_`, `fk_`, `uq_`, `ck_`, `ix_` prefixes.
- Enum-like values use `text` + named `CHECK` constraints with canonical PascalCase values.
- Partial unique indexes for conditional uniqueness (one active membership per User, one active QR token per Student, at most one primary subject per Tenant).
- `btree_gist` exclusion constraints for date-range overlap (Enrollment overlap in the same Group; AssistantGroupAssignment overlap).
- Optimistic concurrency through PostgreSQL `xmin`, mapped by EF Core `UseXminAsConcurrencyToken()` on concurrency-sensitive aggregates.
- Restrict deletion by default unless the business lifecycle explicitly requires another behavior. `CASCADE` only for owned link/child tables; never across a module boundary.
- Preserve historical records where required by domain rules.
- No SQL Server types (`datetime2`, `uniqueidentifier`, `rowversion`, `nvarchar`, `bit`), filtered-index syntax, or SQL Server-specific assumptions.

### 11.3 Migration Ownership

Each module owns its migrations. The orchestration mechanism approved under `DEF-15` / `DEF-T13` (25 December 2026) is a dedicated deployment-time migration runner:

- Each module keeps its own migration history in the shared `public` schema; no module may edit another module's migration history.
- The runner applies migrations in the dependency order defined in `docs/architecture/MODULE-OWNERSHIP-MAP.md` §6. Within the Sprint 2 slice, the order is Identity & Access (`users`, `refresh_tokens`) → Tenant Workspace (`tenants`) → Identity & Access (`tenant_memberships`) → Platform Operations (`plans`, `tenant_subscriptions`, `audit_logs`).
- A shared PostgreSQL advisory lock serializes concurrent deployments.
- Migrations do not run on API startup, and runtime DDL is prohibited.
- The single approved `plans` row is provisioned through the approved migration/seed step once defined, not by API startup or runtime code.
- Steps remain repeatable in a clean environment and idempotent at the orchestration level; a migration that cannot be applied must fail visibly and stop the deployment with no partial schema.

Each table has exactly one owning module, and the approved ownership map remains binding.

## 12. Multi-Tenancy Architecture

Use **Shared Database + Shared Schema + TenantId-based isolation**.

### 12.1 Tenant Resolution

Tenant context must be resolved from the authenticated User's single active `TenantMembership`.

A User has at most one active membership and owns at most one Tenant. There is no multi-tenant switching in Release 1.

Never trust a client-supplied `TenantId` without validating the user's membership and access; in the normal Tenant flow the client does not select the Tenant at all.

### 12.2 Isolation Requirements

- Tenant-scoped queries must apply the authorized tenant context.
- Writes must validate tenant ownership.
- EF Core global query filters provide additional protection, not the only protection.
- Composite tenant-aware foreign keys `(tenant_id, <entity>_id)` reinforce critical tenant relationships.
- Background jobs, exports, reports, QR lookups, read models, and support operations must enforce the same isolation rules.
- Platform-level support access must follow its separate explicit authorization path (`SupportAccessGrant`).
- Assistant assignments never override Tenant isolation; an Attendance Assistant is further scoped to assigned Groups.
- Suspended Tenants are denied login for all Tenant members in Release 1.
- ReadOnly enforcement is server-side; hiding UI controls is not authorization.

### 12.3 Required Tests

Integration tests must verify that a user from one Tenant cannot read or modify another Tenant's data.

## 13. API Design

Use RESTful ASP.NET Core Controllers.

Initial conventions:

- Versioned routes beginning with `/api/v1`.
- Request and response DTOs separate from Domain entities.
- Consistent error responses using ProblemDetails with a stable error code.
- Server-side validation using FluentValidation.
- Pagination, filtering, and sorting for collection endpoints, with a maximum page size.
- Idempotency keys for critical POSTs such as attendance close, subscription renewal, and payment verification.
- OpenAPI documentation.
- Authentication and authorization enforced server-side.
- No persistence entities exposed directly through API responses.

Do not expose persistence entities directly through API responses.

## 14. Authentication & Authorization

Use one authentication system for Teachers and Assistants; Platform Admin uses the same Identity store but a separate platform-level principal.

ASP.NET Core Identity is the identity-management solution.

### 14.1 Authentication (AD-001, ADR-001)

- Cookie-based authentication for the Angular SPA + ASP.NET Core API.
- The refresh token is stored in an `HttpOnly`, `Secure`, appropriately configured `SameSite` cookie. It is never stored in `localStorage` or `sessionStorage`.
- The access token is short-lived and held in memory in the SPA; it is sent in the `Authorization` header.
- Refresh tokens rotate on every use. A reused/revoked token invalidates the token family.
- Revoke refresh tokens on logout, password change, account deactivation, assistant revocation, and Platform Admin revocation.
- Registration and login identifiers follow approved `DEF-07`: email is trimmed and uppercase-normalized; Egyptian mobile numbers are accepted in common formats and normalized to digits-only international form with country code `20` and no `+`; both identifiers may be supplied with at least one required; login input containing `@` is classified as email, otherwise as a phone number. Uniqueness uses the approved partial unique indexes on normalized values, and duplicate/conflict responses are stable and non-enumerating (they do not reveal whether email or phone matched). Contact changes require current-password confirmation and add no new refresh-token revocation reason.
- Manual account recovery is a support SOP only (`DEF-08` / `DEF-T06`): ownership verification, password reset only, and revocation of all active refresh tokens after reset. The SOP must require an individually attributable Platform Admin/support operator identity recorded in `audit_logs.platform_admin_user_id`; anonymous or shared actors are prohibited. No contact restoration, OTP, automated reset, messaging automation, public recovery endpoint, or new internal tooling is part of the Sprint 2 slice, and public registration remains gated until the approved SOP and required identity are available.
- Assistant revocation takes effect immediately. If an authorization cache is used, its maximum lifetime is 60 seconds and it must be invalidated on revocation.
- Implement CSRF protection for cookie-authenticated operations and strict CORS with an explicit frontend-origin allow-list.
- Use HTTPS everywhere outside local development; set `Secure` cookies outside local development.
- Never log access tokens, refresh tokens, cookies, or CSRF secrets.

### 14.2 Authorization

- Tenant Owner.
- Preset Assistant Roles.
- Custom Assistant Permissions.
- Platform Admin permissions (separate platform-level principal).
- Attendance Assistants require both attendance permission and an active `AssistantGroupAssignment` for the target Group.
- General Assistants follow explicit permissions and are not automatically scoped by assignments.

Effective tenant permissions = role permissions + explicit grants - explicit denies. Explicit deny wins.

Effective tenant access state is `Suspended` > `ReadOnly` > `Full`. ReadOnly blocks the approved write operations while allowing view/export/renew/support.

The frontend may hide unauthorized actions for usability, but backend authorization is mandatory. Platform Admin routes and policies are separate from Tenant routes and policies.

## 15. Frontend Architecture

Use Angular with TypeScript and Standalone Components.

Organize the frontend by business features rather than by technical file type alone.

Initial conventions:

- Feature-based folders.
- Lazy-loaded feature areas.
- Angular Signals for local and straightforward state.
- RxJS for asynchronous streams and reactive workflows.
- Reactive Forms.
- HTTP interceptors for common request concerns.
- Shared UI components without business-specific responsibilities.
- No NgRx initially unless actual complexity justifies it.

Frontend authorization and route guards are usability measures, not security boundaries.

## 16. Background Jobs

Background processing is required for operations such as:

- Generating future sessions.
- Subscription lifecycle transitions.
- Monthly student payment-status generation.
- Periodic maintenance tasks.

### 16.1 Approved approach (AD-004, ADR-004)

- Use ASP.NET Core Hosted Services with PostgreSQL-backed job/lease tables (`background_jobs`, `background_job_runs`).
- Lease jobs with `FOR UPDATE SKIP LOCKED` and a lease expiry; a crashed instance's lease expires and the job becomes claimable.
- Jobs must be idempotent. Use natural idempotency keys where possible (for example, `group_schedule_id` + `starts_at_utc` for generated Sessions).
- Retry with bounded exponential backoff. Record attempts, last error, and terminal failure.
- Make Tenant context explicit for Tenant-specific jobs; never infer it from ambient state.
- Pause session generation and payment-status generation while a Tenant is ReadOnly. On renewal, reconcile only current/future periods without duplicates.
- Session generation and subscription transitions must be recoverable after a crash.
- Do not add Hangfire, Quartz, or another scheduler unless a concrete requirement justifies the dependency and operational cost.
- Expose job health (pending count, oldest pending age, failure rate) through logs/health checks.
- Job payloads must be versioned and must not contain secrets.

## 17. Validation, Logging & Error Handling

Use:

- FluentValidation for application input validation.
- Serilog for structured application logs.
- ProblemDetails for API errors.
- Correlation IDs for request tracing.
- Health checks for critical application dependencies.
- A separate AuditLog capability for business-sensitive actions.

Never log passwords, access tokens, refresh tokens, invitation codes, raw QR secrets, or unnecessary personal data.

Audit records must capture relevant actor, timestamp, action, target, and appropriate before/after information without storing secrets.

## 18. Security Requirements

- HTTPS in deployed environments; `Secure` cookies outside local development.
- Secure password handling through the identity framework.
- Cookie-based token strategy per AD-001: rotating refresh tokens in `HttpOnly`/`Secure`/`SameSite` cookies, short-lived access token in memory, never in `localStorage`.
- CSRF protection and explicit, strict CORS allow-list.
- Registration/login identifier canonicalization, uniqueness, and non-enumerating conflict responses follow `DEF-07` / `DEF-T05`.
- Manual account recovery is an ownership-verified support SOP only (`DEF-08` / `DEF-T06`); any recovery action must be attributable to an individual via `audit_logs.platform_admin_user_id`, and public registration launch remains gated until the approved SOP and required operator identity are available.
- MFA required for Platform Admin.
- Rate limiting on sensitive endpoints (registration, login, invitations, QR lookup, payment verification).
- Secure secret management outside source control.
- Data Protection configuration appropriate for deployment.
- Tenant isolation across every access path.
- QR and invitation tokens must be unpredictable and never stored in plaintext; the QR hash-only vs encrypted/reprint strategy is pending security design (DEF-02).
- Authorization must be enforced on the backend.
- Support access must be explicit, purpose-bound, time-limited, authorized by the Teacher, and audited.
- Audit records are append-only; application roles have insert/select access, not update/delete, with a database trigger preventing mutation.
- Audit before/after payloads are redacted; secrets and unnecessary PII are never stored.

Student and guardian data are children's personal data. The pre-pilot legal gates in `docs/governance/DEFERRED-AND-LEGAL.md` must be complete before processing real data. Technical controls do not replace legal compliance.

## 19. Testing Strategy

Use xUnit.

### Unit Tests

Test domain rules and application use cases.

### Integration Tests

Test API behavior, EF Core persistence, migrations, and PostgreSQL-specific constraints.

### Architecture Tests

Verify module dependency rules and prevent circular dependencies or unauthorized references.

### Security Tests

Verify authentication, authorization, identifier canonicalization/uniqueness and non-enumerating conflict responses, token rotation/revocation, manual-recovery attribution and launch gating, CSRF/CORS, rate limiting, secret redaction, and sensitive workflows.

### Tenant Isolation Tests

Verify that tenant boundaries cannot be bypassed.

### Concurrency Tests

Verify duplicate attendance prevention, conflicting attendance closes, payment-status upserts, and safe concurrent updates.

### Payment Tests

Verify Monthly and PerSession inclusion rules, default `Unpaid`, duplicate rejection, no statuses for Cancelled Sessions, transfer/rejoin behavior, history append, permission enforcement, and read-only behavior.

### Background Job Tests

Verify idempotency, lease expiry/recovery, retry/backoff, Tenant-context scoping, and no duplicate Session or payment-status generation.

### Read-Only and Suspension Tests

Verify the full read-only matrix server-side, assistant inheritance, renewal reconciliation without duplicates, and suspended-Tenant login denial.

Use a real PostgreSQL test environment for behavior that depends on PostgreSQL or EF Core provider semantics. Do not rely exclusively on EF Core InMemory for persistence tests.

## 20. DevOps & Deployment

Initial approach:

- Docker for reproducible environments.
- Docker Compose for local development.
- Database migrations run as a dedicated deployment step through the approved migration runner (§11.3), never on API startup.
- GitHub Actions for build and test automation.
- Separate Development, Staging, and Production configuration.
- Secrets stored outside the repository.
- Automated or scheduled database backups.
- Periodic backup restoration tests.
- Lightweight monitoring and error tracking.
- Simple hosting appropriate to the MVP budget.

Kubernetes and complex distributed infrastructure are out of scope for Release 1.

## 21. Explicitly Out of Scope

Unless separately approved, do not introduce:

- Microservices.
- Separate databases per module.
- External message brokers.
- Event sourcing.
- CQRS read replicas.
- Kubernetes.
- Redis as a mandatory infrastructure dependency.
- Online learning/video hosting.
- Student or parent portals.
- Student installment or accounting systems.
- Automated payment gateway integration.

## 22. Resolved Architecture Decisions

The previously open architecture decisions are approved for Release 1. Each has an ADR and a Decision Register entry.

### AD-001: Token Storage and Transport

**Approved.** Cookie-based authentication: short-lived access token in memory; rotating refresh token in an `HttpOnly`, `Secure`, appropriately configured `SameSite` cookie; never in `localStorage`; CSRF and strict CORS; immediate assistant revocation. See `docs/architecture/decisions/ADR-001-authentication-token-strategy.md` and `ARCH-03`.

### AD-002: MediatR Licensing

**Approved.** Use MediatR in Release 1. Verify the applicable licence tier before adding the package; do not commit licence keys. See `docs/architecture/decisions/ADR-002-mediatr.md` and `ARCH-04`.

### AD-003: Cross-Module Transaction Implementation

**Approved.** Keep invariants inside the owning module; use public contracts; for genuinely necessary immediate consistency, use an application-level transaction coordinator with a shared PostgreSQL connection/transaction and EF Core `UseTransaction`. No distributed transactions, brokers, or Outbox by default. See `docs/architecture/decisions/ADR-003-cross-module-transactions.md` and `ARCH-05`.

### AD-004: Background Job Infrastructure

**Approved.** ASP.NET Core Hosted Services with PostgreSQL-backed job/lease tables; idempotent jobs; explicit Tenant context; retry/backoff; duplicate-execution prevention; recoverable session generation and subscription transitions. See `docs/architecture/decisions/ADR-004-background-jobs.md` and `ARCH-06`.

### AD-005: PostgreSQL

**Approved.** PostgreSQL 16+ with Npgsql, UUID keys, `timestamptz`, `date`, `time`, `text`, `numeric` for platform money, `jsonb`, `snake_case`, explicit constraints, `RESTRICT` by default, and `xmin` concurrency. See `docs/architecture/decisions/ADR-005-postgresql-database.md` and `ARCH-01`/`ARCH-02`.

## 23. Architecture Governance

- This document is the technical architecture baseline for Release 1.
- Changes must be explicit and justified.
- AI coding agents must not silently change approved architecture decisions.
- Proposed architectural changes must include rationale, impact, alternatives, and affected modules.
- Significant changes must be recorded as Architecture Decision Records under `docs/architecture/decisions/` and in `docs/governance/DECISION-REGISTER.md`.
- Business requirements remain governed by the PRD, Domain Model, and ERD.
- Canonical terminology and status values are governed by `docs/governance/GLOSSARY.md`.
- Module-to-table ownership and cross-module FK policy are governed by `docs/architecture/MODULE-OWNERSHIP-MAP.md`.
- Deferred features, unresolved technical items, and mandatory pre-pilot legal gates are tracked in `docs/governance/DEFERRED-AND-LEGAL.md`.
- Engineering principles and quality gates are governed by `.specify/memory/constitution.md`.

Before implementing a feature, the agent must inspect the relevant product requirements, domain rules, module ownership, decision register, glossary, and architecture constraints.

---

**End of Architecture Document**
