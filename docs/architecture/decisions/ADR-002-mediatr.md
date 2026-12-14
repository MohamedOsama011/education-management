# ADR-002: Use MediatR in Release 1

- **Status:** Approved
- **Date:** 14 December 2026
- **Decision owner:** Product Owner / Architecture
- **Supersedes:** AD-002 in `docs/architecture/ARCHITECTURE.md` (open decision)
- **Related:** `docs/governance/DECISION-REGISTER.md` ARCH-04

## Context

The architecture uses pragmatic CQRS. MediatR is a common in-process mediator for commands, queries, and pipeline behaviors. MediatR 13+ is dual-licensed (RPL-1.5 or a commercial licence), while 12.5.0 and earlier remain Apache-2.0. The project needs a clear decision before adding the dependency.

## Decision

Use MediatR in Release 1.

1. Add MediatR only after confirming the applicable licence tier for the organisation.
2. Do not commit licence keys or licence files to the repository.
3. Keep handlers small and module-local. Do not use MediatR to hide cross-module table access.
4. Pipeline behaviors are limited to cross-cutting concerns (validation, logging, transaction boundary, performance). Business logic stays in handlers/domain.
5. If licensing terms become unacceptable, revisit with a new ADR; do not silently swap the mediator.

## Consequences

- The project accepts a third-party dependency and its licence administration.
- Pipeline behaviors must be tested and ordered deliberately.
- The mediator must not become a service locator or a substitute for explicit module contracts.
- A licence review is a release checklist item.

## Alternatives considered

- **MediatR 12.5.0 (Apache-2.0):** free but frozen; no security updates or new features.
- **In-house dispatcher:** no licence cost, but maintenance and pipeline behavior work.
- **Another mediator library:** possible, but adds migration risk without a concrete benefit.

## References

- `docs/architecture/ARCHITECTURE.md` §10
- `docs/governance/DECISION-REGISTER.md` ARCH-04
- Lucky Penny Software licensing FAQ (verify current terms before purchase)
