# ADR-004: Background Job Infrastructure

- **Status:** Approved
- **Date:** 14 December 2026
- **Decision owner:** Product Owner / Architecture
- **Supersedes:** AD-004 in `docs/architecture/ARCHITECTURE.md` (open decision)
- **Related:** `docs/governance/DECISION-REGISTER.md` ARCH-06

## Context

Release 1 needs reliable background work for session generation, subscription lifecycle transitions, and periodic maintenance. The architecture previously left the implementation open and warned that duplicate or missed jobs could corrupt attendance or subscription state.

## Decision

Use ASP.NET Core Hosted Services with PostgreSQL-backed job/lease tables.

1. Persist jobs in `background_jobs`; record each attempt in `background_job_runs`.
2. Lease jobs with `FOR UPDATE SKIP LOCKED` and a lease expiry. A crashed instance's lease expires and the job becomes claimable.
3. Jobs must be idempotent. Use natural idempotency keys where possible (for example, `group_schedule_id` + `starts_at_utc` for generated Sessions).
4. Retry with bounded exponential backoff. Record attempts, last error, and terminal failure.
5. Make Tenant context explicit for Tenant-specific jobs; never infer it from ambient state.
6. Session generation and subscription transitions must be recoverable after a crash.
7. Do not add Hangfire, Quartz, or another scheduler unless a concrete requirement justifies the dependency and operational cost.
8. Expose job health (pending count, oldest pending age, failure rate) through logs/health checks.

## Consequences

- The team owns the job/lease implementation and its tests.
- Multi-instance deployments are safe without Redis.
- There is no built-in dashboard; operational visibility comes from logs, metrics, and the job tables.
- Job payloads must be versioned and must not contain secrets.

## Alternatives considered

- **Hangfire/Quartz:** richer dashboards and scheduling, but an extra dependency and operational surface not justified for the MVP.
- **In-memory timers only:** rejected; no durability or multi-instance safety.
- **External scheduler/queue:** rejected for Release 1; adds infrastructure.

## References

- `docs/architecture/ARCHITECTURE.md` §16
- `docs/product/ERD.md` `background_jobs`, `background_job_runs`
- `docs/governance/DECISION-REGISTER.md` ARCH-06
