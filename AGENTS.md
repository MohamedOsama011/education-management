# AGENTS.md

## Repository state

- Sprint 0 (documentation reconciliation) is complete. The repository contains
  approved product/architecture governance documents and an empty application
  scaffold location.
- `backend/` and `frontend/` are still empty. There is no solution, package
  manifest, build/test/lint config, CI, or runnable code.
- Do not invent commands or scaffold applications unless explicitly asked.
- Application implementation has not started. Do not begin Sprint 1 automatically.
- Git is initialized on branch `main` with no commits yet. Do not rely on prior
  history or diff; all current work is uncommitted.
- Spec Kit is partially initialized: the constitution exists; there are no
  `specs/`, templates, or scripts yet.

## Read first

Read in this order before proposing or changing anything:

1. `docs/product/PRD.md` — product scope and requirements.
2. `docs/product/DOMAIN-MODEL.md` — terminology, entities, and business invariants.
3. `docs/product/ERD.md` — PostgreSQL logical data model.
4. `docs/architecture/ARCHITECTURE.md` — technical baseline and approved ADRs.
5. `docs/governance/DECISION-REGISTER.md` — approved and deferred decisions.
6. `docs/governance/GLOSSARY.md` — canonical entity names and status values.
7. `docs/governance/DEFERRED-AND-LEGAL.md` — deferred features, unresolved items,
   and mandatory pre-pilot legal gates.
8. `docs/architecture/MODULE-OWNERSHIP-MAP.md` — module-to-table ownership,
   cross-module FK policy, migration order.
9. `.specify/memory/constitution.md` — engineering rules and quality gates.

## Precedence and conflict handling

- **PRD** governs product scope and requirements.
- **Domain Model** governs vocabulary, entities, and invariants.
- **ERD** governs the logical data model within the approved product/domain.
- **Architecture** governs technical implementation within those constraints.
- An approved decision is binding only after it is propagated to every affected
  document. A document that still contradicts an approved decision is a defect.
- No document silently overrides another. If documents conflict, stop and report
  the conflict; do not resolve it by guessing.
- Do not edit source-of-truth documents without explicit approval.

## Current status and blockers

- No blocker to documentation work.
- Application implementation remains intentionally not started. It requires an
  explicit user instruction to begin Sprint 1.
- The following items block only the feature that depends on them; they are not
  permission to invent behavior:
  - **QR token storage** (hash-only vs encrypted/reprint) — security design `DEF-02`.
  - **ConsentRecord and children's-data consent** — legal/privacy review `DEF-01`,
    `LEGAL-01`–`LEGAL-12`.
  - **Retention/deletion/DPIA/data residency** — legal/privacy review.
  - **Per-reason suspension feature restrictions** — `DEF-03`.
  - **Schedule conflict rules** — `DEF-05`.
  - **Session generation horizon/holidays/DST** — `DEF-06`.
  - **System actor attribution** for automatically generated Sessions and Monthly
    payment statuses — `DEF-24` / `DEF-T25`.
  - **Migration orchestration mechanism** — `DEF-T13`.
- Do not process real children's data, import real student lists, or issue real QR
  cards until the pre-pilot legal gates are complete. Use synthetic/anonymized data.

## Non-obvious invariants

- Tenant isolation is server-side on every read, write, export, background job,
  report, read model, and QR lookup. Resolve Tenant context from the authenticated
  User's single active `TenantMembership`. Never trust a client-supplied `TenantId`.
- A User has at most one active membership and owns at most one Tenant. No
  multi-tenant switching. Assistants belong to one Teacher/Tenant.
- Attendance is unique per student per session at the database level. QR is accepted
  only while attendance is open; duplicate scans return a safe "already recorded"
  result. Closing attendance is idempotent and concurrency-protected.
- QR tokens are random, revocable, and never stored plaintext. QR is not identity
  proof. Hash-only vs encrypted/reprint is unresolved until security design.
- A Student is a long-lived profile per Tenant. Status is `Active`/`Inactive`; there
  is no Student `Archived`. Each Group participation is a separate `Enrollment`;
  transfers end the old Enrollment. `StudentCode` is stable and never reused.
- Student payment tracking is `Paid`/`Unpaid` only: no amounts, balances,
  installments, arrears, receipts, accounting, payment gateway, or student/parent
  portal. `PaymentCycle` is `Monthly` or `PerSession`; no `None`.
- Payment status must never gate attendance, academic access, reports, or promotion.
  Cross-group makeup payment rules are outside Release 1.
- Subscription lifecycle (`Trial`, `Active`, `GracePeriod`, `ReadOnly`), Tenant
  access state (`Full`, `ReadOnly`, `Suspended`), and suspension records (`Admin`,
  `OwnerPause`) are separate. There is no `Cancelled` subscription status.
- ReadOnly is enforced server-side per the approved matrix. Automatic Session and
  payment-status generation pause during ReadOnly and reconcile only current/future
  periods after renewal, without duplicates.
- Makeup attendance requires the same Tenant and same Subject. It references the
  original Enrollment and host Session; `AttendanceType` is `Regular`/`Makeup`.
  No unrestricted cross-subject or cross-tenant attendance.
- Platform Admin is a separate platform-level principal with MFA, never a Tenant
  role. Support access is purpose-bound, time-limited, explicitly authorized by the
  Teacher, and audited. Support Operator is outside Release 1.
- Audit records are append-only; secrets and unnecessary PII are redacted.
- Release 1 excludes microservices, external brokers, event sourcing, Kubernetes,
  and mandatory Redis. Use the modular-monolith direction in the constitution.

## Document map

| Area | Canonical document |
| :--- | :--- |
| Product scope and requirements | `docs/product/PRD.md` |
| Domain vocabulary and invariants | `docs/product/DOMAIN-MODEL.md` |
| PostgreSQL logical data model | `docs/product/ERD.md` |
| Technical architecture | `docs/architecture/ARCHITECTURE.md` |
| Approved/deferred decisions | `docs/governance/DECISION-REGISTER.md` |
| Canonical terms and statuses | `docs/governance/GLOSSARY.md` |
| Deferred/legal gates | `docs/governance/DEFERRED-AND-LEGAL.md` |
| Module/table ownership | `docs/architecture/MODULE-OWNERSHIP-MAP.md` |
| Architecture decisions | `docs/architecture/decisions/ADR-*.md` |
| Sprint 0 completion record | `docs/governance/SPRINT-0-VERIFICATION-REPORT.md` |
| Engineering constitution | `.specify/memory/constitution.md` |

## Working rules

- For docs-only work, propose changes separately with rationale/impact; do not apply
  them to source-of-truth files without approval.
- For implementation requests, first check the deferred/legal gates and approved
  decisions. If a gate affects the request, stop and report it instead of guessing.
- No application code, migrations, or scaffolding until the user explicitly asks.
- Do not add dependencies, MCP servers, plugins, or OpenCode config without approval.
- Do not run destructive commands.
- Once scaffolding exists, add exact build/test commands and package boundaries here.

## Build/test status

No commands exist yet. `backend/` and `frontend/` are empty. Do not document
commands that have not been created.
