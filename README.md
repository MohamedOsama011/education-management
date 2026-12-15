# Education Management SaaS — Release 1 Baseline

Multi-tenant SaaS for independent teachers in Egypt: students, academic years, groups, sessions, QR/manual attendance, optional same-subject makeup attendance, and status-only student payment tracking (`Paid`/`Unpaid`).

**Status:** Sprint 0 (documentation reconciliation) complete. GitHub Spec Kit is initialized for feature-level Spec-Driven Development. Application implementation has not started. `backend/` and `frontend/` are intentionally empty.

**Baseline date:** 14 December 2026

## Start here

Read the documents in this order:

| Order | Document | Authority |
| :--- | :--- | :--- |
| 1 | [`docs/product/PRD.md`](docs/product/PRD.md) | Product scope and requirements |
| 2 | [`docs/product/DOMAIN-MODEL.md`](docs/product/DOMAIN-MODEL.md) | Vocabulary, entities, and business invariants |
| 3 | [`docs/product/ERD.md`](docs/product/ERD.md) | PostgreSQL logical data model |
| 4 | [`docs/architecture/ARCHITECTURE.md`](docs/architecture/ARCHITECTURE.md) | Technical baseline and approved ADRs |
| 5 | [`docs/governance/DECISION-REGISTER.md`](docs/governance/DECISION-REGISTER.md) | Approved and deferred decisions |
| 6 | [`docs/governance/GLOSSARY.md`](docs/governance/GLOSSARY.md) | Canonical entities, statuses, and naming |
| 7 | [`docs/governance/DEFERRED-AND-LEGAL.md`](docs/governance/DEFERRED-AND-LEGAL.md) | Deferred features, unresolved items, and legal gates |
| 8 | [`docs/architecture/MODULE-OWNERSHIP-MAP.md`](docs/architecture/MODULE-OWNERSHIP-MAP.md) | Module-to-table ownership and cross-module policy |
| 9 | [`.specify/memory/constitution.md`](.specify/memory/constitution.md) | Engineering principles and quality gates |
| 10 | [`AGENTS.md`](AGENTS.md) | Working rules for human and AI contributors |

Architecture Decision Records live in [`docs/architecture/decisions/`](docs/architecture/decisions/).

The Sprint 0 completion record and recommended Sprint 1 plan are in [`docs/governance/SPRINT-0-VERIFICATION-REPORT.md`](docs/governance/SPRINT-0-VERIFICATION-REPORT.md).

## Spec-Driven Development with Spec Kit

The repository is initialized with [GitHub Spec Kit](https://github.com/github/spec-kit) 1.5.0 using the `opencode` integration and PowerShell scripts. The ratified engineering constitution remains at [`.specify/memory/constitution.md`](.specify/memory/constitution.md); Spec Kit templates, scripts, integration metadata, and the bundled SDD workflow live under `.specify/`.

Run Spec Kit commands inside OpenCode using dotted notation:

| Command | Purpose |
| :--- | :--- |
| `/speckit.constitution` | Create or amend project principles. Only an approved amendment may replace the ratified constitution. |
| `/speckit.specify` | Create or update a feature specification from a natural-language description. |
| `/speckit.clarify` | Resolve ambiguous requirements before planning. |
| `/speckit.plan` | Produce the implementation plan and design artifacts. |
| `/speckit.tasks` | Break the plan into actionable tasks. |
| `/speckit.analyze` | Check consistency across spec, plan, and tasks. |
| `/speckit.checklist` | Generate a feature-specific quality checklist. |
| `/speckit.implement` | Execute the task list. |
| `/speckit.converge` | Compare implementation with the artifacts and append remaining work. |

The first feature is [`specs/001-solution-foundation/`](specs/001-solution-foundation/spec.md) for the Sprint 1 solution foundation. It contains the specification, a requirements checklist, the implementation plan, research decisions, the persistence design, API contracts, a quickstart validation guide, and an ordered task list. No application code exists yet. Spec Kit artifacts do not override the PRD, Domain Model, ERD, Architecture, Decision Register, or Constitution. If a generated artifact conflicts with the approved baseline or requests a deferred/legally blocked feature, stop and report it.

The Specify CLI is installed with `uv tool`:

```powershell
uv tool install specify-cli==1.5.0
& "$env:USERPROFILE\.local\bin\specify.exe" version
& "$env:USERPROFILE\.local\bin\specify.exe" integration status
```

If `%USERPROFILE%\.local\bin` is already on `PATH`, the shorter `specify` command works.

## Precedence

1. **PRD** governs product scope and requirements.
2. **Domain Model** governs vocabulary, entities, and invariants.
3. **ERD** governs the logical data model within the approved product/domain.
4. **Architecture** governs technical implementation within those constraints.
5. An approved decision is binding only after it is propagated to every affected document.

No document silently overrides another. Report conflicts instead of guessing.

## Repository layout

```text
.
├── AGENTS.md
├── README.md
├── .ignore               # Re-includes .specify/ for OpenCode file discovery
├── .specify/             # Constitution, Spec Kit templates, scripts, workflow
│   └── memory/constitution.md
├── .opencode/commands/   # Spec Kit slash commands for OpenCode
├── docs/
│   ├── product/          # PRD, Domain Model, ERD
│   ├── architecture/     # Architecture, module ownership, ADRs
│   └── governance/       # Decision Register, Glossary, Deferred/Legal
├── specs/                # Created by the first /speckit.specify run
├── backend/              # Empty until Sprint 1 is explicitly authorized
└── frontend/             # Empty until Sprint 1 is explicitly authorized
```

## Build and test status

No build, test, lint, or migration commands exist yet. No solution, package manifest, CI workflow, or runnable code has been created. Do not document or invent commands before Sprint 1 scaffolding exists.

## Legal and privacy guardrail

Student and guardian data are children's personal data. Do not onboard real children or guardians, import real student lists, or issue real QR cards until the pre-pilot legal gates (`LEGAL-01`–`LEGAL-12`) are complete. Use synthetic or anonymized data for demos and testing. Engineering must not invent consent, retention, deletion, DPIA, or data-residency rules.

## Release 1 boundaries

- Student payment tracking is `Paid`/`Unpaid` only. No amounts, balances, installments, arrears, receipts, accounting, or payment gateway.
- `PaymentCycle` is `Monthly` or `PerSession`; there is no `None`.
- Makeup attendance requires the same Tenant and same Subject. Cross-group makeup payment rules are outside Release 1.
- Subscription lifecycle (`Trial`, `Active`, `GracePeriod`, `ReadOnly`), Tenant access state (`Full`, `ReadOnly`, `Suspended`), and suspension records (`Admin`, `OwnerPause`) are separate. There is no `Cancelled` subscription status.
- Platform Admin is a separate platform-level principal with MFA. Support access requires an explicit, purpose-bound, time-limited Teacher grant and is audited.
- Release 1 excludes microservices, external brokers, event sourcing, Kubernetes, and mandatory Redis. The approved direction is a modular monolith on PostgreSQL 16+ with EF Core/Npgsql.

## Next step

Sprint 1 begins only after explicit approval. The foundation is specified, clarified, planned, and broken into tasks at [`specs/001-solution-foundation/`](specs/001-solution-foundation/tasks.md). The next Spec Kit step is `/speckit.analyze` for cross-artifact consistency, then `/speckit.implement` once Sprint 1 is authorized. Migration generation stays blocked until `DEF-T13` is resolved, and MediatR stays out until the `ADR-002` licence tier is verified. Do not implement product features or bypass deferred/legal gates.
