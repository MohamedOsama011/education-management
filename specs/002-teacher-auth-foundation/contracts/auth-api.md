# Contract: Authentication and Account API

**Feature**: `specs/002-teacher-auth-foundation/spec.md` | **Date**: 2026-12-25

**Status**: Design contract only; no endpoint is implemented by this plan. The approved Sprint 2 policies (`DEF-07` / `DEF-T05`, `DEF-08` / `DEF-T06`, `DEF-15` / `DEF-T13`) are reflected below. Implementation requires explicit authorization, and public registration exposure/launch remains gated until the approved manual-recovery SOP and required individually attributable Platform Admin/support operator identity are available. All routes use `/api/v1` and follow `specs/001-solution-foundation/contracts/api-conventions.md` (camelCase JSON, ISO 8601 UTC instants with `Z`/offset, stable RFC 9457 ProblemDetails with extension `code`, correlation header `X-Correlation-ID`). Persistence entities are never returned; all request/response fields below are DTOs. Auth responses carry `Cache-Control: no-store`.

## Common security headers and cookies

| Item | Contract |
| :--- | :--- |
| `Authorization` | Access token is accepted only as `Authorization: Bearer <token>`. Access token is returned only in login/refresh responses for SPA in-memory use; never in cookies, URLs, logs, or browser storage. Plan default lifetime 15 minutes (configurable); expired/tampered/unknown token → `401 AUTHENTICATION_REQUIRED`. |
| `em_refresh` cookie | Delivered only on successful login/refresh; `HttpOnly`, `Secure` outside explicit local Development, `SameSite=Strict` default (configurable only through approved deployment security config), `Path=/api/v1/auth`, no `Domain`, max-age plan default 7 days. Raw refresh token never appears in JSON, URL, or logs. Cleared by setting expired cookie on logout, refresh reuse/invalid token, and password change. Contact changes do not introduce a new refresh-token revocation reason. |
| Antiforgery cookie | `HttpOnly`, `Secure` outside local Development, `SameSite=Strict`, `Path=/api/v1/auth`, no `Domain`; paired with request token returned as `csrfToken` (login/refresh JSON) or by `GET /api/v1/auth/csrf`. SPA sends `X-CSRF-TOKEN`. Required on cookie-authenticated mutations (`refresh`, `logout`). |
| `X-CSRF-TOKEN` | Required header for `POST /api/v1/auth/refresh` and `POST /api/v1/auth/logout`; missing/invalid → `403 CSRF_VALIDATION_FAILED` with zero state change. |
| `X-Correlation-ID` | Accepted/generated/echoed per Sprint 1 contract. Never contains credentials; audit correlation UUID bridging is defined in `security-controls.md`. |
| Transport | HTTPS required outside local Development; no token/refresh token/CSRF secret in query string or URL path. |

## Identifier policy (approved `DEF-07` / `DEF-T05`)

- **Email**: trimmed and validated for syntax/length; normalized to uppercase in `users.normalized_email`; paired stored `users.email` is trimmed.
- **Phone**: accepts common Egyptian mobile formats (leading `0`, `+20`, `0020`, spaces, hyphens); validates Egyptian mobile format and length; normalizes to digits-only international form with country code `20` and no `+` (e.g. `201012345678`) in `users.normalized_phone`.
- **Registration/contact combination**: email, phone, or both may be supplied, but at least one identifier is required. Neither identifier, or an empty/whitespace-only or malformed identifier, returns `400 VALIDATION_FAILED`.
- **Login classification**: for the single `identifier` value, input containing `@` is classified as email and normalized as email; otherwise it is normalized as an Egyptian mobile number. Unknown or malformed identifiers still receive the uniform non-enumerating `401 INVALID_CREDENTIALS`.
- **Uniqueness and conflicts**: enforced by the approved partial unique indexes on normalized values (`uq_users_normalized_email`, `uq_users_normalized_phone`). Equivalent canonicalized values collide. Duplicate/matching registration or contact-change identifiers return the stable non-enumerating `409 IDENTIFIER_CONFLICT` response, which does not reveal whether email or phone matched and leaves no partial records/account changes.
- **Contact changes**: always require the current password; add no new refresh-token revocation reason and do not revoke refresh tokens merely because contact details changed; never send OTP/verification and never mark an identifier verified.

## Error envelope and stable codes

All errors use ProblemDetails: `type` = `https://education-management/errors/<slug>`, `title`, `status`, `detail` (safe, no exception/SQL/credential/account-existence detail), `instance`, and extension `code`. Rate-limit failures may include `Retry-After`.

| `code` | HTTP | Use |
| :--- | :--- | :--- |
| `VALIDATION_FAILED` | 400 | Missing/malformed request fields, missing/empty/malformed identifiers, unsupported body; field details are safe and do not echo passwords. |
| `IDENTIFIER_CONFLICT` | 409 | Normalized email and/or phone conflicts with an existing identifier on registration or contact change. Stable and non-enumerating: never reveals whether email or phone matched; no partial or modified records. |
| `CURRENT_PASSWORD_INVALID` | 400 | Authenticated password/contact change supplied wrong or missing current password; no state change/revocation. |
| `PASSWORD_POLICY_VIOLATION` | 400 | New/current replacement password fails configured policy; no state change. |
| `AUTHENTICATION_REQUIRED` | 401 | Missing/invalid/expired/tampered access token on protected route; no data. |
| `INVALID_CREDENTIALS` | 401 | Uniform login failure for unknown/malformed identifier, wrong password, inactive User, missing/revoked membership, or `Suspended` Tenant; issues no tokens; reveals no existence/status distinction. |
| `REFRESH_TOKEN_INVALID` | 401 | Missing, malformed, expired, unknown, or revoked refresh token; no new tokens. |
| `REFRESH_TOKEN_REUSED` | 401 | Previously rotated/revoked refresh token presented; family revoked `ReuseDetected`, cookie cleared, no new tokens. |
| `TENANT_ACCESS_DENIED` | 403 | Authenticated User lacks an eligible active membership or Tenant is `Suspended`; no Tenant data/metadata. |
| `CSRF_VALIDATION_FAILED` | 403 | Missing/invalid CSRF token pair on cookie-authenticated mutation; zero state change. |
| `RATE_LIMIT_EXCEEDED` | 429 | Configured auth endpoint limit exceeded; no account/token created; includes `Retry-After` when applicable. |
| `RESOURCE_NOT_FOUND` | 404 | Fallback/disabled route; use to avoid exposing unimplemented or launch-gated endpoints where applicable. |

`500` uses the Sprint 1 generic problem shape with no internals.

## Endpoints

### 1. `POST /api/v1/auth/register` — design defined; implementation and public exposure gated

- **Status**: Contract defined and policy-resolved, but **not implemented by this plan**, and must **not be exposed, enabled, or launched** until the approved manual-recovery SOP and the required individually attributable Platform Admin/support operator identity are actually available. No application code/migration exists now.
- **Auth/CSRF**: unauthenticated; no access/refresh token issued by registration (the account is immediately usable via login with no approval/OTP/verification).
- **Request JSON**: `{ "email"?: string, "phone"?: string, "password": string, "tenantName": string }`. Email, phone, or both may be supplied; at least one identifier is required and canonicalized/validated per the approved identifier policy; empty/whitespace-only or malformed identifier is `400 VALIDATION_FAILED`. `tenantName` is required for `tenants.name`.
- **Success `201 Created`**:
```json
{
  "user": { "id": "uuid", "email": "string|null", "phone": "string|null" },
  "tenant": { "id": "uuid", "name": "string", "accessState": "Full", "timeZoneId": "Africa/Cairo", "defaultLateGraceMinutes": 0 },
  "membership": { "id": "uuid", "membershipType": "Owner", "status": "Active", "joinedAtUtc": "ISO-8601Z" },
  "subscription": { "status": "Trial", "trialStartsAtUtc": "ISO-8601Z", "trialEndsAtUtc": "ISO-8601Z" }
}
```
  The subscription references the single approved plan and `trialEndsAtUtc` is exactly 14 days after `trialStartsAtUtc` (creation instant). No password/hash/token/cookie appears in the body. No session cookies are set; client calls login for tokens.
- **Errors**: `400 VALIDATION_FAILED`; duplicate/matching normalized identifier `409 IDENTIFIER_CONFLICT` (stable, non-enumerating; no indication whether email or phone matched); `429 RATE_LIMIT_EXCEEDED`; plan missing/inactive -> safe failure (no partial rows, no plan detail). On any failure zero User/Tenant/membership/subscription/audit rows remain.

### 2. `POST /api/v1/auth/login`

- **Auth/CSRF**: unauthenticated. Body: `{ "identifier": string, "password": string }`. `identifier` is classified deterministically: contains `@` → email (trimmed/uppercase-normalized); otherwise → Egyptian mobile number normalized to digits-only international form with country code `20` and no `+`. Lookup uses `users.normalized_email` or `users.normalized_phone` and the approved partial unique indexes. Malformed/unknown identifiers fail with the same uniform error.
- **Eligibility**: active User, active `TenantMembership`, Tenant `access_state` not `Suspended`; subscription `Trial`/`Active`/`GracePeriod`/`ReadOnly` all allowed unless Tenant suspended. No multi-Tenant switch.
- **Success `200 OK`**:
```json
{
  "accessToken": "jwt",
  "accessTokenExpiresAtUtc": "ISO-8601Z",
  "csrfToken": "opaque",
  "user": { "id": "uuid", "email": "string|null", "phone": "string|null" },
  "tenant": { "id": "uuid", "name": "string", "accessState": "Full|ReadOnly", "timeZoneId": "string" },
  "membership": { "id": "uuid", "membershipType": "Owner|Assistant", "status": "Active" }
}
```
  Sets `em_refresh` and antiforgery cookies (see common table). Updates `users.last_login_at_utc`; appends success audit in shared transaction. No password/hash/refresh token in body/logs.
- **Failures**: `400 VALIDATION_FAILED` for missing/malformed request fields (including empty identifier); unknown/malformed identifier, wrong password, inactive User, missing/revoked membership, suspended Tenant -> uniform `401 INVALID_CREDENTIALS`, no tokens, no cookies set; `429 RATE_LIMIT_EXCEEDED`. Suspended Tenant/inactive User/revoked membership are never distinguished from wrong credentials.

### 3. `GET /api/v1/auth/csrf`

- **Auth/CSRF**: unauthenticated; issues/refreshes antiforgery cookie and request token for SPA reload bootstrap. Does not issue access/refresh tokens or authenticate a User.
- **Success `200 OK`**: `{ "csrfToken": "opaque" }` with `Cache-Control: no-store`, antiforgery cookie set. No secret in URL/logs.
- **Errors**: `429 RATE_LIMIT_EXCEEDED` possible; no other sensitive behavior.

### 4. `POST /api/v1/auth/refresh`

- **Auth/CSRF**: cookie-authenticated via `em_refresh`; `X-CSRF-TOKEN` required. No request body.
- **Success `200 OK`**: `{ "accessToken": "jwt", "accessTokenExpiresAtUtc": "ISO-8601Z", "csrfToken": "opaque" }`. Rotates: new `em_refresh` cookie/token in same family, old token row marked replaced and unusable, new access token issued. No refresh token in body; no other user data returned.
- **Failures**: missing/invalid CSRF -> `403 CSRF_VALIDATION_FAILED` **before** any rotation/revocation, no state change; missing/malformed/expired/unknown/revoked token -> `401 REFRESH_TOKEN_INVALID`, clear cookie, no new tokens; reuse of replaced/revoked token -> `401 REFRESH_TOKEN_REUSED`, revoke entire family with `ReuseDetected`, clear cookie, audit, issue no tokens; User inactive/membership missing/revoked/Tenant suspended -> uniform `401 INVALID_CREDENTIALS` for all post-token eligibility failures, clear cookie, no new tokens; `429 RATE_LIMIT_EXCEEDED`.
- **Concurrency**: row-locked rotation; concurrent replay of the same token may let one request rotate and the other trigger reuse detection/family revocation per strict rotation (SPA multi-tab coordination is later dependency).

### 5. `POST /api/v1/auth/logout`

- **Auth/CSRF**: cookie-authenticated via `em_refresh`; `X-CSRF-TOKEN` required. Access token is not required (allows logout with expired access token). No request body.
- **Success `204 No Content`**: if a valid active refresh token/family is presented, revoke family with `Logout`, clear `em_refresh`, append logout audit; if cookie absent/invalid/already revoked, return `204` safely without revealing validity, clear cookie idempotently, no new session/tokens.
- **Failures**: missing/invalid CSRF -> `403 CSRF_VALIDATION_FAILED` before state change; `429 RATE_LIMIT_EXCEEDED`. Never logs token/cookie; response body has no token validity detail.

### 6. `GET /api/v1/auth/session`

- **Auth/CSRF**: protected; requires valid access token and server-resolved active Tenant context (active User, active membership, Tenant not `Suspended`). No CSRF (Bearer-authenticated GET). Client `TenantId`/headers cannot change context.
- **Success `200 OK`**: `{ "user": { "id": "uuid", "email": "string|null", "phone": "string|null" }, "tenant": { "id": "uuid", "name": "string", "accessState": "Full|ReadOnly", "timeZoneId": "string", "defaultLateGraceMinutes": 0 }, "membership": { "id": "uuid", "membershipType": "Owner|Assistant", "joinedAtUtc": "ISO-8601Z" } }`. No tokens/cookies/secrets.
- **Failures**: `401 AUTHENTICATION_REQUIRED` for missing/invalid/expired token; `403 TENANT_ACCESS_DENIED` for inactive User/missing/revoked membership or suspended Tenant; no Tenant data/metadata; `429 RATE_LIMIT_EXCEEDED` if policy applies.

### 7. `POST /api/v1/auth/password/change`

- **Auth/CSRF**: protected; valid access token + active Tenant context. Bearer-authenticated, so no CSRF requirement; no refresh cookie dependency required to call, though response clears it if present.
- **Request JSON**: `{ "currentPassword": string, "newPassword": string }`.
- **Success `204 No Content`**: verify current password via Identity; enforce password policy server-side; replace `password_hash`; revoke all active refresh tokens for the User with `PasswordChanged`; clear `em_refresh` cookie on response; append password-change audit without secrets. Old password fails, new password succeeds. No tokens in body.
- **Failures**: wrong/missing current password -> `400 CURRENT_PASSWORD_INVALID`, no change/revocation; policy failure -> `400 PASSWORD_POLICY_VIOLATION`/`400 VALIDATION_FAILED`, no change/revocation; `401 AUTHENTICATION_REQUIRED`; `403 TENANT_ACCESS_DENIED`; `429 RATE_LIMIT_EXCEEDED`. Failed attempts do not revoke tokens.

### 8. `PATCH /api/v1/account/contact-details`

- **Status**: Design defined under approved `DEF-07` / `DEF-T05`; not implemented by this plan (implementation requires authorization). Public registration exposure remains separately gated by `DEF-08` / `DEF-T06`.
- **Auth/CSRF**: protected; valid access token + active Tenant context. Bearer-authenticated (no CSRF requirement); no OTP/email/SMS/WhatsApp action or verification side effect.
- **Request JSON**: `{ "currentPassword": string, "email"?: string, "phone"?: string }`. At least one of `email`/`phone` must be supplied and at least one identifier must remain on the account; supplied values are validated and canonicalized per the approved identifier policy (trimmed/uppercase email; Egyptian mobile formats normalized to digits-only international form with country code `20` and no `+`). Empty/whitespace-only or malformed values -> `400 VALIDATION_FAILED`. Omitted fields are unchanged.
- **Success `200 OK`**: `{ "email": "string|null", "phone": "string|null" }` (safe contact summary; canonical/approved stored values only; no hashes/tokens). Appends `AuthContactChanged` audit with redacted before/after (no secrets/unnecessary PII); never sets a verified flag; adds no new refresh-token revocation reason and does not revoke refresh tokens merely for a contact change.
- **Failures**: wrong/missing current password -> `400 CURRENT_PASSWORD_INVALID`, no change/audit; missing/invalid identifiers or no identifiers -> `400 VALIDATION_FAILED`, no change; normalized value already in use -> stable non-enumerating `409 IDENTIFIER_CONFLICT` without revealing whether email or phone matched and without modifying the account; `401 AUTHENTICATION_REQUIRED`; `403 TENANT_ACCESS_DENIED`; `429 RATE_LIMIT_EXCEEDED`. CSRF not required for this Bearer endpoint.

## Explicit exclusions from this contract

- No register/login OTP, email/phone verification, forgot-password, reset-link, public recovery endpoint, contact restoration, messaging automation, automated recovery, or new internal recovery tooling in this slice. Manual account recovery is an approved support SOP only with attribution via `audit_logs.platform_admin_user_id`.
- Public registration is not exposed or launched until the approved manual-recovery SOP and the required individually attributable Platform Admin/support operator identity are available.
- No Platform Admin/MFA, support-access grant, assistant invitation, RBAC/permission, subscription renewal/suspension/payment endpoint, or any Tenant-owned business resource endpoint.
- No Angular integration, browser storage of tokens, or multi-tab coordination implementation in this slice.
- No endpoint may accept or trust a client-supplied `TenantId` to select a Tenant.
