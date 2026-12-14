# ADR-005: PostgreSQL as the Release 1 Database

- **Status:** Approved
- **Date:** 14 December 2026
- **Decision owner:** Product Owner / Architecture
- **Supersedes:** The SQL Server assumption in ERD v1.0 and the open database conflict
- **Related:** `docs/governance/DECISION-REGISTER.md` ARCH-01, ARCH-02

## Context

The architecture selected PostgreSQL with Npgsql, while ERD v1.0 was written for SQL Server and used `datetime2`, `uniqueidentifier`, `rowversion`, filtered indexes, and SQL Server-specific assumptions. The conflict blocked persistence work.

## Decision

Adopt PostgreSQL 16+ with EF Core and the Npgsql provider.

### Data types

| Concern | PostgreSQL type | Notes |
| :--- | :--- | :--- |
| Primary/foreign keys | `uuid` | Default `gen_random_uuid()` (built-in on PostgreSQL 13+). |
| Instants | `timestamptz` | Store UTC; display in `Africa/Cairo`. |
| Date-only values | `date` | Enrollments, periods, effective dates. |
| Local schedule time | `time` | `GroupSchedule.local_start_time`, no time zone. |
| Durations | `integer` | Minutes. |
| Money (platform only) | `numeric(12,2)` | EGP; not used for student payment amounts. |
| Strings | `text` or bounded `varchar(n)` | Use `text` unless a hard bound is meaningful. |
| Booleans | `boolean` | No `bit`. |
| JSON payloads | `jsonb` | Audit before/after; redacted. |
| Token hashes | `text` | Hex/base64; never plaintext. |
| Encrypted token (optional) | `bytea` | Only if encrypted reprint is approved. |
| Network address | `inet` | Optional audit/client address. |
| Concurrency | `xmin` system column | EF Core `UseXminAsConcurrencyToken()` on concurrency-sensitive aggregates. |

### Conventions

1. `snake_case` for tables, columns, indexes, and constraints.
2. Plural table names; singular column names.
3. Explicit primary keys, foreign keys, unique constraints, check constraints, and indexes.
4. `RESTRICT` delete behavior by default. `CASCADE` only for owned link/child tables where the domain explicitly allows parent deletion.
5. Partial unique indexes for conditional uniqueness (for example, one active QR token per Student, one active membership per User, one primary subject per Tenant).
6. `btree_gist` exclusion constraints for date-range overlap where feasible (Enrollment overlap in the same Group; AssistantGroupAssignment overlap).
7. Enum-like values use `text` + named `CHECK` constraints with canonical PascalCase values.
8. Use `CREATE EXTENSION IF NOT EXISTS btree_gist;` where exclusion constraints are used.
9. Do not use SQL Server types, `rowversion`, filtered-index syntax, or `datetime2`.

## Consequences

- ERD v1.0 must be rewritten (completed in ERD v2.0).
- Integration tests must run against real PostgreSQL, not EF Core InMemory.
- Local development uses PostgreSQL via Docker Compose.
- `xmin` is PostgreSQL-specific; document it and test concurrency behavior.
- Native PostgreSQL enums are not used in Release 1; `text` + `CHECK` keeps migrations simpler.

## Alternatives considered

- **SQL Server:** would preserve ERD v1.0, but adds licensing/hosting cost and conflicts with the approved architecture.
- **Native PostgreSQL enums:** type-safe, but more migration friction; deferred (DEF-F17).

## References

- `docs/product/ERD.md` v2.0
- `docs/architecture/ARCHITECTURE.md` §3, §11
- `docs/governance/DECISION-REGISTER.md` ARCH-01, ARCH-02
