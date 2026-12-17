# Contract: Health Endpoints

**Feature**: `specs/001-solution-foundation/spec.md` (FR-009, SC-004) | **Date**: 2026-12-15

These are operational endpoints exposed under the versioned API surface: `/api/v1/health/live` and `/api/v1/health/ready`. They follow the same prefix rule as every other route (Constitution IX.1). Neither endpoint requires authentication in this sprint.

## Common behavior

- Response is `text/plain; charset=utf-8` with exactly one of the words `Healthy` or `Unhealthy`, followed by the framework's default trailing newline behavior. No JSON, no dependency detail, no exception message.
- `Cache-Control: no-store` is set on both endpoints.
- If the request carries a valid `X-Correlation-ID`, it is echoed on the response and written to the request log. An invalid or absent value results in a generated identifier (see `api-conventions.md`).
- No connection string, host name, database name, user name, stack trace, or exception text appears in any response.

## GET /api/v1/health/live

**Purpose**: Prove the API process is running and able to serve requests.

| Condition | Status | Body |
| :--- | :--- | :--- |
| Application process started and middleware pipeline responding | `200 OK` | `Healthy` |
| Application not running | No response (connection failure) | — |

Rules:

- MUST NOT check the database, filesystem, or any external dependency.
- MUST return within 1 second under normal conditions.
- MUST remain `200 OK` while the database is unavailable.

## GET /api/v1/health/ready

**Purpose**: Prove the API can serve traffic that requires the database.

| Condition | Status | Body |
| :--- | :--- | :--- |
| Database reachable and accepting a trivial query | `200 OK` | `Healthy` |
| Database unreachable, refusing connections, or timing out | `503 Service Unavailable` | `Unhealthy` |
| Database reachable but the check exceeds the timeout | `503 Service Unavailable` | `Unhealthy` |

Rules:

- Database probe timeout is 5 seconds, satisfying SC-004.
- The probe uses the application's configured PostgreSQL connection, not a hard-coded one.
- A failure MUST be reported within the timeout window, not left pending.
- The endpoint MUST NOT retry in a way that multiplies the timeout.
- Response shape is identical for every failure cause, so the cause is not disclosed.

## Explicit non-goals

- No readiness gating of individual modules; there is no per-module health surface this sprint.
- No metric export, tracing endpoint, or diagnostics page.
- No liveness/readiness integration with a deployment platform is configured in this sprint; the endpoints exist for local verification and future use.
