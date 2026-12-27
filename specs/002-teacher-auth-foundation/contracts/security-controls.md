# Contract: Security Controls, Audit, and Verification

**Feature**: `specs/002-teacher-auth-foundation/spec.md` (FR-010–FR-019, FR-023–FR-031) | **Date**: 2026-12-25

**Status**: Design contract only; not implemented by this plan. The approved 25 December 2026 resolutions (`DEF-07` / `DEF-T05`, `DEF-08` / `DEF-T06`, `DEF-15` / `DEF-T13`) are incorporated. Implementation requires explicit authorization; public registration exposure/launch remains gated until the approved manual-recovery SOP and required individually attributable Platform Admin/support operator identity are available. No secret values are committed. All configuration values below are planning defaults within approved ADR-001/Constitution constraints and remain configurable by deployment.

## 1. Cookie and transport settings

| Control | Contract |
| :--- | :--- |
| Refresh cookie | Name `em_refresh`; `HttpOnly`; `Secure` outside explicit local Development; `SameSite=Strict` default; `Path=/api/v1/auth`; no `Domain`; max-age plan default 7 days; `IsEssential=true`. Raw token never in URL/body/logs; cleared with expired cookie on logout, invalid/reuse refresh, and password change. |
| Antiforgery cookie | `HttpOnly`; `Secure` outside explicit local Development; `SameSite=Strict`; `Path=/api/v1/auth`; no `Domain`. Request token delivered only in login/refresh `csrfToken` and `GET /api/v1/auth/csrf`; sent as `X-CSRF-TOKEN`. |
| HTTPS | Required outside local Development; no bearer/refresh/CSRF/secret in URLs or query strings. Local Development HTTP exception is explicit and limited to that environment/configured local origin. |
| Startup validation | Fail clearly (without echoing values) on missing/short JWT signing key, invalid token lifetimes (must be positive; access short-lived), invalid cookie settings outside Development, malformed/duplicate/wildcard/`null` CORS origins, or missing required connection string. |
| Headers | `Cache-Control: no-store` on auth/account responses; `X-Correlation-ID` always echoed/generated per Sprint 1; safe ProblemDetails on errors. No `Set-Cookie` on failed login or rejected CSRF; no token in response body on logout/password change/session. |

## 2. CSRF validation

- Applies to every cookie-authenticated state-changing operation: `POST /api/v1/auth/refresh`, `POST /api/v1/auth/logout` (future cookie-auth mutations must opt in).
- Server validates the ASP.NET Core antiforgery cookie/request-token pair using constant-time framework validation (`IAntiforgery`) before any token rotation, revocation, cookie clear, or audit state change.
- Missing, mismatched, malformed, or replayed token -> `403 CSRF_VALIDATION_FAILED`; zero state change; CSRF secret never logged.
- `GET /api/v1/auth/csrf` issues only the antiforgery pair (no access/refresh/user credential); `GET` requires no CSRF; response is non-cacheable and protected by CORS/SOP.
- Bearer-only endpoints (`session` GET, `password/change`, `contact-details`) do not require CSRF because browsers do not ambiently attach `Authorization`; they still require a valid access token and active Tenant context.
- Tests: remove header, wrong header, wrong cookie, replay old token after refresh, request without cookie; assert failure/no state change and successful op with valid pair.

## 3. CORS allow-list

- Configuration key `Cors:AllowedOrigins`: explicit absolute origins `scheme://host[:port]`; Development may include configured local SPA origin (e.g. `http://localhost:4200`); deployed origins must be HTTPS. No wildcard `*`, no `null`, no subdomain/regex matching, no origin reflection.
- Policy allows credentials only for listed origins; exact origin echoed; `Access-Control-Allow-Credentials: true`. Allowed methods: `GET`, `POST`, `PATCH` (plus framework-required preflight handling). Allowed headers: `Authorization`, `Content-Type`, `X-CSRF-TOKEN`, `X-Correlation-ID`. Exposed response header: `X-Correlation-ID`. Preflight max-age bounded (plan default 600 seconds).
- Unlisted origins (including lookalike/subdomain/`null`) receive no `Access-Control-Allow-Origin`/credential permission and cannot read responses; startup rejects invalid config. Tests verify allow-listed success, unlisted preflight/request denial, no wildcard-with-credentials, and exact-origin behavior.

## 4. Rate limiting and anti-brute-force

| Policy | Endpoints | Default window/limit (configurable) |
| :--- | :--- | :--- |
| `register` | `POST /api/v1/auth/register` | 5 requests / 10 minutes per partition |
| `login` | `POST /api/v1/auth/login` | 10 requests / 5 minutes per partition |
| `auth-cookie` | `POST /api/v1/auth/refresh`, `POST /api/v1/auth/logout` | 30 requests / 5 minutes each |
| `auth-sensitive` | `POST /api/v1/auth/password/change`, `PATCH /api/v1/account/contact-details` | 30 requests / 5 minutes per partition |
| `csrf` | `GET /api/v1/auth/csrf` | 30 requests / 5 minutes per partition |

- Implementation: ASP.NET Core built-in rate limiter, in-process single-instance store; partition key from connection client IP (trusted proxy configuration required before honoring `X-Forwarded-For`; arbitrary forwarding headers must not bypass). Optional account-key HMAC from canonicalized identifiers may be added only if it stores no raw identifier in logs. No Redis; multi-instance store deferred (`DEF-T23`).
- Rejection: `429 RATE_LIMIT_EXCEEDED` ProblemDetails and `Retry-After` where supported; no account creation, token issuance, or state change; no credential/token logging. Limits apply before expensive password hashing where practical.
- Login anti-enumeration: uniform `401 INVALID_CREDENTIALS` for unknown/malformed identifier, wrong password, inactive User, missing-or-revoked membership, suspended Tenant; dummy `PasswordHasher` verification path when no User exists; no distinct messages/timings intentionally leaked. No lockout columns added; account lockout via schema is not used because ERD `users` has no lockout fields.
- Tests: burst above each default limit with configurable test values; concurrent limit races; spoofed `X-Forwarded-For` does not reset partition; `429` has stable shape; failed logins do not create tokens/accounts or leak existence; CSRF/body secrets absent from logs.

## 5. Authentication, token, identifier, and Tenant-context rules

- Password storage/verification only through ASP.NET Core Identity `PasswordHasher`/custom stores mapped to approved `users`; password policy defaults (min 12, upper/lower/digit/non-alphanumeric, max 128) configurable; hashes never returned/logged/audited.
- Access token: signed short-lived JWT (plan default 15 minutes); validated issuer/audience/signature/lifetime; subject resolves to User; never accepted from cookies, query, or storage; `401 AUTHENTICATION_REQUIRED` on failure. Token does not carry authoritative Tenant authorization; Tenant context is always resolved server-side.
- Refresh: raw 256-bit token only in `em_refresh`; stored only as unique SHA-256 hash; new family per login; row-locked rotation with old token replaced/unusable; reuse/revoked token triggers whole-family revocation `ReuseDetected`; expired/unknown/malformed -> `REFRESH_TOKEN_INVALID`; approved reasons only `Logout`, `PasswordChanged`, `ReuseDetected`, `MembershipRevoked`, `AdminRevoked`.
- Revocation mapping: logout -> `Logout`; password change -> all User tokens `PasswordChanged`; membership revocation -> `MembershipRevoked`; administrative User deactivation/platform revocation -> `AdminRevoked`; contact changes add no new refresh-token revocation reason and do not revoke tokens merely for a contact change; no new reason value.
- Identifier policy (approved `DEF-07` / `DEF-T05`): trim and uppercase-normalize email in `normalized_email`; accept common Egyptian mobile formats (leading `0`, `+20`, `0020`, spaces, hyphens), validate Egyptian mobile format and length, and normalize to digits-only international form with country code `20` and no `+` (e.g. `201012345678`) in `normalized_phone`. Both identifiers may be supplied, but at least one is required. Login input containing `@` is email, otherwise normalized as phone. Uniqueness uses approved partial unique indexes on normalized values; duplicate/conflict responses are stable, non-enumerating `409 IDENTIFIER_CONFLICT` and do not reveal whether email or phone matched. Contact changes require the current password and no OTP/verification; entering a contact value never marks it verified.
- Tenant context: on every authenticated request resolve active membership + Tenant state from authoritative server-side contracts (`MembershipDirectory`/`TenantDirectory`); reject inactive User, missing/revoked active membership, or `Suspended` Tenant with `403 TENANT_ACCESS_DENIED`; no authorization cache in this slice (if later added, max 60s and invalidated on revocation). Client `TenantId` in header/route/query/body ignored. Login/refresh allow subscription statuses `Trial`/`Active`/`GracePeriod`/`ReadOnly` only when Tenant not `Suspended`. `ReadOnly` feature restrictions are outside this slice except default suspension denial.
- No multi-Tenant switching; no cross-Tenant record access; every protected route introduced by this feature gets cross-Tenant tests.

## 6. Logging and secret leakage

- Reuse Serilog + correlation middleware. Log only structured safe fields (timestamp, level, correlation ID, method, path template, status, duration, event name, actor id where appropriate). Never log request/response bodies, `Authorization` headers, cookies, passwords, hashes, refresh tokens, access tokens, CSRF tokens/cookies, connection strings, or unnecessary PII. User agent/client IP if stored are optional/privacy-reviewed/redacted.
- Errors never include exception text, stack traces, SQL, host, or credentials. `500` generic ProblemDetails.
- Tests capture logs (custom test logger/sink), response headers/body, error pages, and audit rows across all auth flows and injected failures; assert zero password/hash/token/cookie/CSRF/Authorization/connection-string occurrences outside the single intended token body/cookie transport; assert correlation IDs present; assert refresh token absent from all JSON bodies and URLs.

## 7. Audit event contract (`audit_logs`, Platform Operations)

- Append-only via `IAuditWriter`; insert/select only grants; ERD `trg_audit_logs_no_update` blocks UPDATE/DELETE. Audit write participates in the same shared transaction for attributable security mutations where feasible; failure rolls back the security action (no unlogged critical mutation).
- Minimum required columns per row: at least one actor reference per `ck_audit_logs_actor` — `actor_user_id`, `actor_membership_id`, or `platform_admin_user_id`; `action`, `entity_type`, optional `entity_id` by value, `occurred_at_utc`, `correlation_id` UUID; optional `tenant_id`, `reason`, `before_json`, `after_json`, `client_ip`. Secrets/hashes/tokens/cookies/CSRF/unnecessary PII never in JSON payloads or reason.
- Audit correlation UUID bridge: if request `X-Correlation-ID` is a valid UUID use it; otherwise generate a request-scoped audit UUID and include it in structured logs alongside the correlation ID so both the Sprint 1 header contract and ERD `uuid` column remain satisfied without schema change.

| Action | When | Actor / target | Payload/redaction |
| :--- | :--- | :--- | :--- |
| `AuthAccountCreated` | Atomic signup success | actor_user_id = new User, actor_membership_id = owner membership, tenant_id | entity_type `User`/`Tenant`, no password/hash; no plan secret |
| `AuthLoginSucceeded` | Successful login | actor_user_id, actor_membership_id, tenant_id | entity_type `User`; no token/cookie/password; last-login update in same transaction |
| `AuthLogout` | Logout revoking family | actor_user_id/actor_membership_id when token/user known, tenant_id | entity_type `RefreshToken`, no token hash/raw value; reason `Logout` |
| `AuthRefreshTokenReuseDetected` | Reused/replaced/revoked token presented | actor_user_id (from token row) and membership/tenant if resolved | entity_type `RefreshToken`/family, reason `ReuseDetected`; no token values |
| `AuthPasswordChanged` | Successful password change | actor_user_id, actor_membership_id, tenant_id | entity_type `User`; no passwords/hashes; reason/action only |
| `AuthContactChanged` | Successful contact change | actor_user_id, actor_membership_id, tenant_id | redacted before/after contact values per privacy review; no verification claim; no new refresh-token reason |
| `AuthRefreshTokenRevoked` | Proactive revocation on membership revocation/deactivation/admin | actor_user_id/membership/tenant if known | entity_type `RefreshToken`, canonical reason from approved set; no hashes/raw tokens |
| Manual recovery password reset under approved support SOP (outside this slice; operational/tooling not implemented here) | Performed by support after ownership verification | **Must** record an individually attributable Platform Admin/support operator in `platform_admin_user_id`; anonymous or shared actors prohibited; actor user/membership/tenant as applicable | Password reset only; all active refresh tokens revoked after reset using only approved reasons; no contact restoration, OTP, automation, or unnecessary PII; redacted payload. No application endpoint implements this action in this slice. |

- Events without an identifiable actor (e.g. failed login with unknown identifier) are not inserted with null actor; they may be structured-logged safely without PII and are rate-limited/uniformly answered. No audit update/delete path exists.
- Tests: append succeeds for attributable events; direct UPDATE/DELETE fails via trigger; payloads contain no secrets/PII; audit row rolls back with failed signup/transaction; correlation UUID present. Manual-recovery launch-gate checks verify no recovery endpoint/tooling exists and that public registration remains disabled until the approved SOP and required attributable operator identity are available.

## 8. Remaining gates and out-of-scope security controls

- No automated forgot-password/reset/OTP/email/SMS/WhatsApp verification, no public recovery endpoint, no contact restoration, no messaging automation, and no new internal recovery tooling. Manual recovery is the approved support SOP only: ownership verification, password reset only, revoke all active refresh tokens after reset, individual attribution via `audit_logs.platform_admin_user_id`. **Public registration must not be exposed or launched** until the approved SOP and required individually attributable Platform Admin/support operator identity are actually available.
- Contact-detail change canonicalization/uniqueness/conflict behavior follows approved `DEF-07` / `DEF-T05`; current-password confirmation is mandatory and adds no new refresh-token revocation reason.
- No Platform Admin/MFA/support-access authentication or per-reason suspension restriction matrix in this slice; default suspended-Tenant login/access denial is enforced.
- No multi-instance limiter/Redis; no token storage in browser storage; no Angular implementation.
- No schema/migrations/application code/seeds/dependencies are generated by this planning step. Migration implementation, when authorized, must follow the approved `DEF-15` / `DEF-T13` dedicated deployment-time runner (per-module histories in shared `public`, ownership-map order, shared advisory lock, no API-startup migrations, no runtime DDL); implementation requires explicit authorization.
