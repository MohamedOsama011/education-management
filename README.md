# Education Management SaaS

[![CI](https://github.com/MohamedOsama011/education-management/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/MohamedOsama011/education-management/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/)
[![Angular](https://img.shields.io/badge/Angular-22-DD0031)](https://angular.dev/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-18-4169E1)](https://www.postgresql.org/)

A multi-tenant SaaS platform for independent teachers in Egypt — replacing paper registers, spreadsheets, and WhatsApp messages with one place to manage students, groups, sessions, attendance, and student payment status.

The product is being built incrementally with a **modular-monolith backend** (.NET 10 + PostgreSQL) and an **Angular 22** frontend. Sprint 1 (solution foundation) and Sprint 2 (teacher authentication & account foundation) are implemented; the remaining Release 1 modules (academics, scheduling, attendance, payments) have their bounded contexts and architecture in place and are next on the roadmap.

> **Status:** Backend foundation + auth slice complete · Angular shell only (no auth screens yet) · Public registration is intentionally **disabled by default** (see [Limitations](#limitations--design-decisions)).

## What is implemented today

### Sprint 1 — Solution foundation
- .NET 10 modular-monolith solution: API as the only composition root, `BuildingBlocks` shared kernel, and 7 module projects, each with its own `DbContext` and `Domain / Application / Infrastructure` folders
- PostgreSQL 18 via Docker Compose (`education_management` + `education_management_test`)
- Health probes: `GET /api/v1/health/live` and `GET /api/v1/health/ready` → plain-text `Healthy`/`Unhealthy` (`503` when the DB is unreachable)
- Angular 22 shell with `/api` proxied to the API
- GitHub Actions CI (backend + frontend) on every PR and push to `main`

### Sprint 2 — Teacher authentication & account foundation
- 7 approved tables (`users`, `refresh_tokens`, `tenants`, `tenant_memberships`, `plans`, `tenant_subscriptions`, `audit_logs`) with per-module EF Core migrations applied **only** by a dedicated deployment-time migration runner — never at API startup, with a shared PostgreSQL advisory lock and ownership-map ordering
- **Auth endpoints:** `POST /auth/register` (launch-gated), `POST /auth/login`, `GET /auth/csrf`, `POST /auth/refresh`, `POST /auth/logout`, `GET /auth/session`, `POST /auth/password/change`
- **Account endpoint:** `PATCH /account/contact-details` (requires the current password)
- **Secure token design:** short-lived JWT access tokens (Bearer, SPA in-memory only); refresh tokens are opaque, stored as SHA-256 hashes in httpOnly cookies, rotated on every use with **reuse detection** (presenting a replaced/revoked token revokes the whole token family)
- **Email/phone canonicalization:** emails are trimmed + upper-cased; Egyptian mobiles are normalized to digits-only international form (`20…`); at least one identifier is required; duplicate/conflict responses are stable and non-enumerating
- **Security controls:** CSRF tokens, strict exact-origin CORS allow-list, per-endpoint rate limiting, server-side tenant resolution from the authenticated user's single active membership (client-supplied `TenantId` is never trusted), append-only audit log with sensitive data redacted
- **Developer experience:** OpenAPI 3.1 document at `/openapi/v1.json` and a [Scalar](https://github.com/scalar/scalar) API reference at `/scalar/v1` — **Development only**

## Tech stack

| Area | Technology |
| :--- | :--- |
| Backend | .NET 10 (ASP.NET Core Minimal APIs), C# |
| Data access | EF Core 10 + Npgsql, PostgreSQL 18 |
| Auth | JWT Bearer + hashed rotating refresh tokens, ASP.NET Core Identity (custom store on the approved schema), FluentValidation |
| API docs | Microsoft.AspNetCore.OpenApi + Scalar (Development only) |
| Logging | Serilog |
| Frontend | Angular 22, TypeScript, RxJS |
| Testing | xUnit v3, ArchUnitNET (architecture tests), `Microsoft.AspNetCore.Mvc.Testing`, Coverlet |
| DevOps | Docker Compose (PostgreSQL), GitHub Actions CI, NuGet lock files (`--locked-mode` restore) |

## Architecture

```mermaid
flowchart LR
    subgraph Client
        SPA["Angular 22 shell<br/>(Sprint 1)"]
    end

    subgraph API["EducationManagement.API — composition root"]
        AUTH["Auth + Account endpoints<br/>/api/v1/auth · /api/v1/account"]
        HEALTH["Health probes<br/>/health/live · /health/ready"]
        SCALAR["Scalar reference<br/>/scalar/v1 (Development only)"]
    end

    subgraph Modules["Modular monolith — one DbContext per module"]
        IA["Identity & Access<br/>users · refresh_tokens · tenant_memberships"]
        TW["Tenant Workspace<br/>tenants"]
        PO["Platform Operations<br/>plans · tenant_subscriptions · audit_logs"]
        FUT["Academic Mgmt · Scheduling<br/>Attendance · Student Payments<br/>(bounded contexts ready)"]
    end

    DB[("PostgreSQL 18<br/>shared public schema<br/>per-module migration histories")]
    RUNNER["MigrationRunner<br/>(deployment-time only)"]

    SPA -->|"Bearer JWT + httpOnly refresh cookie"| AUTH
    AUTH --> IA
    HEALTH --> DB
    SCALAR -.-> AUTH
    IA --> DB
    TW --> DB
    PO --> DB
    RUNNER -->|"staged order + advisory lock"| DB
```

**Key design decisions**

- **Modular monolith, not microservices** — modules communicate through public contracts/interfaces; no module references another module's `Domain`/`Infrastructure` types (enforced by architecture tests). See [`docs/architecture/ARCHITECTURE.md`](docs/architecture/ARCHITECTURE.md).
- **Explicit module→table ownership** — every table has exactly one owning module; cross-module foreign keys are avoided in favour of references resolved through contracts. See [`docs/architecture/MODULE-OWNERSHIP-MAP.md`](docs/architecture/MODULE-OWNERSHIP-MAP.md).
- **Migrations never run at API startup** — the dedicated `tools/EducationManagement.MigrationRunner` applies per-module migrations in ownership-map order under a shared advisory lock. A guard test fails the build on `EnsureCreated(`, API-startup `Database.Migrate(`, runtime DDL, or unapproved migration locations.
- **Server-side tenant isolation** — tenant context is resolved from the authenticated user's single active `TenantMembership` on every request; a user owns at most one tenant and there is no tenant switching.
- **No deferred feature is faked** — public registration, QR storage design, children's-data consent, and retention rules stay gated until their approved decisions/legal reviews are complete (see [`docs/governance/DEFERRED-AND-LEGAL.md`](docs/governance/DEFERRED-AND-LEGAL.md)).

## Quick start

**Prerequisites:** [.NET 10 SDK](https://dotnet.microsoft.com/download) · [Node.js 24](https://nodejs.org/) (only for the frontend) · [Docker Desktop/Engine with Compose v2](https://docs.docker.com/get-started/docker-desktop/)

```powershell
# 1) Local database ------------------------------------------------------------
Copy-Item .env.example .env          # then set a local POSTGRES_PASSWORD in .env
                                     # (if port 5432 is busy, also set POSTGRES_PORT)
docker compose up -d postgres
docker compose ps                    # expect "healthy"
```

```powershell
# 2) Configure the API once (User Secrets, Development only) ------------------
cd backend\src\EducationManagement.API
dotnet user-secrets init             # once per clone

$dbPassword = "<the POSTGRES_PASSWORD from .env>"
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=education_management;Username=education;Password=$dbPassword"
dotnet user-secrets set "Auth:Jwt:Issuer" "education-management-dev"
dotnet user-secrets set "Auth:Jwt:Audience" "education-management-dev"
$key = [Convert]::ToBase64String((1..48 | ForEach-Object { [byte](Get-Random -Minimum 0 -Maximum 256) }))
dotnet user-secrets set "Auth:Jwt:SigningKey" $key
dotnet user-secrets set "Cors:AllowedOrigins:0" "http://localhost:4200"
```

> Use the **same port** from `.env` (`POSTGRES_PORT`, default `5432`) in the connection string. The signing key is a local-dev secret only (≥ 32 bytes) — never commit it; User Secrets live outside the repo.

```powershell
# 3) Apply migrations (once, or whenever migrations change) -------------------
cd ..\..                             # back to backend/
$env:ConnectionStrings__Default = "Host=localhost;Port=5432;Database=education_management;Username=education;Password=$dbPassword"
dotnet run --project tools/EducationManagement.MigrationRunner
# Expected: "Migrations applied in staged order. Deployment-time runner complete."
```

Note: the migration runner reads its connection string from the **environment** (above), not from User Secrets. Optionally set `MIGRATION_PLAN_CODE` / `MIGRATION_PLAN_NAME` to provision the single approved `plans` row — values are supplied by the deployment, never invented in code.

```powershell
# 4) Run the API ---------------------------------------------------------------
dotnet run --project src/EducationManagement.API
#   http://localhost:5080/api/v1/health/live   → Healthy
#   http://localhost:5080/api/v1/health/ready  → Healthy
#   http://localhost:5080/scalar/v1            → interactive API reference (Development only)

# 5) (Optional) Run the Angular shell ------------------------------------------
cd ..\frontend
npm ci
npm start                            # http://localhost:4200 (proxies /api to the API)
```

On subsequent runs you only need steps 1 and 4 — User Secrets and the schema persist.

## Testing & CI

206 automated tests against real PostgreSQL (no InMemory provider, no `EnsureCreated`):

| Suite | Count | Needs database? |
| :--- | :--- | :--- |
| Unit tests | 122 | No |
| Architecture tests (module boundaries, migration guard) | 18 | No |
| Integration tests (auth flows, persistence, security) | 66 | Yes |

```powershell
cd backend
dotnet restore EducationManagement.sln --locked-mode
dotnet build EducationManagement.sln --no-restore -warnaserror
dotnet format EducationManagement.sln --verify-no-changes --no-restore

dotnet test EducationManagement.sln --filter "Category!=Integration"

$env:ConnectionStrings__Test = "Host=localhost;Port=5432;Database=education_management_test;Username=education;Password=<POSTGRES_PASSWORD>"
dotnet test EducationManagement.sln --filter "Category=Integration"
```

CI (`.github/workflows/ci.yml`) runs the same gates on every PR and push to `main`: locked restore → warnings-as-errors build → format verification → all tests with coverage (backend, PostgreSQL 18 service container), plus `npm ci` → build → headless unit tests (frontend, Node 24).

Sprint 2 gate evidence from the close-out verification run is recorded in [`specs/002-teacher-auth-foundation/quickstart.md`](specs/002-teacher-auth-foundation/quickstart.md).

## Project structure

```text
backend/
|-- src/
|   |-- EducationManagement.API/              # composition root: endpoints, security, startup validation
|   |-- EducationManagement.BuildingBlocks/   # shared kernel (errors, persistence, observability)
|   `-- EducationManagement.Modules.*/        # IdentityAccess, TenantWorkspace, AcademicManagement,
|                                             # Scheduling, Attendance, StudentPayments, PlatformOperations
|-- tools/EducationManagement.MigrationRunner/# deployment-time-only migrations runner
`-- tests/                                    # UnitTests · IntegrationTests · ArchitectureTests
frontend/                                     # Angular 22 shell
docs/                                         # product, architecture, governance baseline
specs/                                        # Spec Kit feature specs (001 foundation, 002 auth)
.specify/                                     # engineering constitution + Spec Kit tooling
docker/postgres/init/                         # creates application + test databases
```

## Roadmap

| Sprint | Scope | Status |
| :--- | :--- | :--- |
| 0 | Documentation reconciliation & governance baseline | ✅ Complete |
| 1 | Solution foundation (modular monolith, health, CI, Angular shell) | ✅ Complete |
| 2 | Teacher authentication & account foundation (backend) | ✅ Complete — registration launch-gated |
| 3+ | Academics, scheduling, sessions, QR/manual attendance, payment-status tracking, Angular auth screens | 🔜 Planned, per [`docs/product/PRD.md`](docs/product/PRD.md) |

Release 1 boundaries (from the PRD): student payments are `Paid`/`Unpaid` status only (no amounts, balances, or gateways); makeup attendance needs the same tenant + subject; Platform Admin is a separate MFA-protected principal, never a tenant role; microservices, event sourcing, Kubernetes, and mandatory Redis are out of scope.

## Limitations & design decisions

- **Public registration is disabled by default** (`Auth:PublicRegistration:Enabled=false` → `404`). Launch is gated on the approved manual account-recovery SOP and an individually attributable Platform Admin/support operator identity (`DEF-08`/`DEF-T06` in [`docs/governance/DECISION-REGISTER.md`](docs/governance/DECISION-REGISTER.md)) — this is deliberate, not a bug.
- **No Angular auth screens yet** — Sprint 2 is backend-only; the frontend is still the Sprint 1 shell. Try the API through Scalar at `/scalar/v1`.
- **No seed/plan data by default** — the single `plans` row is provisioned by the migration runner only from deployment-supplied `MIGRATION_PLAN_CODE`/`MIGRATION_PLAN_NAME`.
- **Children's-data legal gates** — do not onboard real children/guardians, import real student lists, or issue real QR cards until the pre-pilot legal reviews (`LEGAL-01`–`LEGAL-12`) are complete. Use synthetic data locally. See [`docs/governance/DEFERRED-AND-LEGAL.md`](docs/governance/DEFERRED-AND-LEGAL.md).

## Documentation

| Document | Contents |
| :--- | :--- |
| [`docs/product/PRD.md`](docs/product/PRD.md) | Product scope & requirements |
| [`docs/product/DOMAIN-MODEL.md`](docs/product/DOMAIN-MODEL.md) | Vocabulary, entities, business invariants |
| [`docs/product/ERD.md`](docs/product/ERD.md) | PostgreSQL logical data model |
| [`docs/architecture/ARCHITECTURE.md`](docs/architecture/ARCHITECTURE.md) | Technical baseline & ADRs |
| [`docs/architecture/MODULE-OWNERSHIP-MAP.md`](docs/architecture/MODULE-OWNERSHIP-MAP.md) | Module→table ownership, cross-module policy |
| [`docs/governance/DECISION-REGISTER.md`](docs/governance/DECISION-REGISTER.md) | Approved & deferred decisions |
| [`docs/governance/GLOSSARY.md`](docs/governance/GLOSSARY.md) | Canonical terms & status values |
| [`docs/governance/DEFERRED-AND-LEGAL.md`](docs/governance/DEFERRED-AND-LEGAL.md) | Deferred features & legal gates |
| [`.specify/memory/constitution.md`](.specify/memory/constitution.md) | Engineering principles & quality gates |
| [`AGENTS.md`](AGENTS.md) · [`CONTRIBUTING.md`](CONTRIBUTING.md) | Working rules for contributors (human & AI) |

Features are developed with [GitHub Spec Kit](https://github.com/github/spec-kit) (spec → clarify → plan → tasks → analyze → implement → converge); see [`specs/001-solution-foundation/`](specs/001-solution-foundation/) and [`specs/002-teacher-auth-foundation/`](specs/002-teacher-auth-foundation/). Spec Kit artifacts never override the PRD, Domain Model, ERD, Architecture, Decision Register, or Constitution.

## Troubleshooting

| Symptom | Fix |
| :--- | :--- |
| `28P01: password authentication failed for user "education"` | The password in your connection string doesn't match `.env`. If you changed `.env` after the volume was created, run `docker compose down -v` then `docker compose up -d postgres` and re-run the migration runner |
| Port `5432` already in use | Set `POSTGRES_PORT` in `.env`, restart Postgres, and use the same port in both connection strings (and `ConnectionStrings__Test` for tests) |
| API exits with a configuration error | It names the missing setting (`ConnectionStrings:Default`, `Auth:Jwt:*`, `Cors:AllowedOrigins:*`) and never prints values — set it via User Secrets (Development) or env vars and restart. Note: User Secrets only load in **Development**, and only via `dotnet run` on the API project (not by double-clicking the built `.exe`) |
| Readiness returns `503` | Check `docker compose ps` and that the connection string points at the running database |
| `dotnet` cannot find SDK 10 | Run backend commands from `backend/` so `global.json` (10.0.100, `rollForward: latestMajor`) applies |
| CI cannot restore in locked mode | Regenerate and commit the lock files with `dotnet restore` |
