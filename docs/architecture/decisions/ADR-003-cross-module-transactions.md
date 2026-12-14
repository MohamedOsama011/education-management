# ADR-003: Cross-Module Transactions and Module Ownership

- **Status:** Approved
- **Date:** 14 December 2026
- **Decision owner:** Product Owner / Architecture
- **Supersedes:** AD-003 in `docs/architecture/ARCHITECTURE.md` (open decision)
- **Related:** `docs/governance/DECISION-REGISTER.md` ARCH-05, ARCH-07; `docs/architecture/MODULE-OWNERSHIP-MAP.md`

## Context

The system is a modular monolith with module-owned DbContexts and migrations. Some workflows cross module boundaries and require immediate consistency (for example, student deactivation, attendance close, subscription renewal, and suspension). The architecture previously left the transaction mechanism open.

## Decision

1. Keep business invariants and transactional workflows inside the owning module whenever possible.
2. Do not allow one module to access another module's DbContext or tables.
3. Use public module contracts for synchronous communication.
4. Prefer avoiding cross-module write transactions through correct ownership and workflow design.
5. For a genuinely necessary immediate-consistency workflow, use an explicit application-level transaction coordinator with a shared PostgreSQL connection and transaction, using EF Core `UseTransaction` where appropriate.
6. Do not introduce distributed transactions, RabbitMQ, Kafka, or unnecessary microservice infrastructure.
7. Do not introduce an Outbox automatically. Propose it only if a concrete reliability requirement justifies it.
8. Cross-module read queries must respect module ownership. Use public query contracts or dedicated read models rather than direct DbContext access.
9. Cross-module foreign keys are allowed where they enforce a hard invariant, must be documented in the module ownership map, and do not grant code-level table access.

## Consequences

- The coordinator is a small, explicit application-layer component. It owns the connection/transaction and invokes module contracts in order.
- Each participating DbContext must enlist in the same transaction; do not open a second connection.
- Rollback behavior, failure handling, and idempotency must be tested.
- Module boundaries remain enforceable by architecture tests.
- Reporting needs read models; ad-hoc cross-module joins are prohibited.

## Alternatives considered

- **Direct cross-module DbContext access:** rejected; violates module boundaries.
- **Outbox/eventual consistency for everything:** rejected for Release 1; adds infrastructure and reconciliation without a proven need.
- **Distributed transactions:** rejected; unnecessary and operationally expensive.

## References

- `docs/architecture/ARCHITECTURE.md` §9
- `docs/architecture/MODULE-OWNERSHIP-MAP.md` §4, §8
- `docs/governance/DECISION-REGISTER.md` ARCH-05, ARCH-07
