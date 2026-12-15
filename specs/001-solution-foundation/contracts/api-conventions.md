# Contract: API Conventions

**Feature**: `specs/001-solution-foundation/spec.md` (FR-019, FR-020, FR-021, SC-010) | **Date**: 2026-12-15

Applies to every API route added in this sprint and to every later feature slice. No business resource exists yet, so this contract defines the shared envelope that later slices inherit.

## Base path and versioning

- All API routes use the `/api/v1` prefix. A breaking contract change requires a new version segment; the existing segment must not be silently repurposed.
- Health probes follow the same rule: `/api/v1/health/live` and `/api/v1/health/ready` (see `health-endpoints.md`). No route is exempt from the prefix.
- The OpenAPI document is generated at `/openapi/v1.json` and exposed only in Development. It must never be exposed in a deployed environment without an explicit decision.

## Correlation

Request and response header: `X-Correlation-ID`.

| Case | Behavior |
| :--- | :--- |
| Client supplies a value of 1–64 characters matching `[A-Za-z0-9._-]` | Value is accepted, echoed on the response, and attached to every log line for the request |
| Header absent | A new identifier is generated, echoed, and logged |
| Header invalid (too long, wrong characters, multiple values) | A new identifier is generated; the request is not rejected |
| Any response, including errors | The header is always present |

Correlation values must never be used as an authorization signal.

## JSON representation

- Property naming: camelCase.
- Dates: ISO 8601. Instants include an offset or `Z`; date-only values are `yyyy-MM-dd`.
- Enumerations: canonical PascalCase string values as defined in `docs/governance/GLOSSARY.md`; numeric enum values are not exposed.
- Persistence entities are never serialized directly; requests and responses use separate DTOs.

## Error response shape

All errors use RFC 9457 problem details:

```json
{
  "type": "https://education-management/errors/not-found",
  "title": "Resource not found",
  "status": 404,
  "detail": "The requested resource does not exist.",
  "instance": "/api/v1/example/42",
  "code": "RESOURCE_NOT_FOUND"
}
```

| Field | Required | Rule |
| :--- | :--- | :--- |
| `type` | Yes | Stable URI identifying the problem category |
| `title` | Yes | Short human-readable summary, no sensitive detail |
| `status` | Yes | Must equal the HTTP status code |
| `detail` | No | Safe explanation; never includes exception text, SQL, host, or connection data |
| `instance` | Yes | Request path |
| `code` | Yes | Stable machine-readable code, uppercase with underscores; the client-facing contract |

Rules:

- `500` responses use a generic `detail`. Stack traces, exception types, and inner messages are never returned.
- Validation failures use `400` with `code: VALIDATION_FAILED` and a safe field-level summary when validation exists; no business validation exists this sprint.
- `401`/`403` behavior is defined by the future authentication slice; this sprint does not fabricate an auth contract.
- Unknown routes still return the problem-details shape where the pipeline allows it.

## Logging interaction

Every request produces at least one structured log entry containing: timestamp, level, correlation identifier, method, path, status code, and duration. Logs exclude request bodies, credentials, cookies, tokens, connection strings, and personal data.

## Out of scope for this contract

- Pagination, filtering, sorting, and idempotency-key conventions (no collection or critical POST endpoint exists yet).
- Rate limiting, CSRF, CORS, and authentication behavior (feature-slice concerns).
- API versioning policy beyond the `/api/v1` prefix.
