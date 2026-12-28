# Phase 0 Research — Sprint 2 Teacher Authentication and Account Foundation

**Feature**: `specs/002-teacher-auth-foundation/spec.md` | **Date**: 2026-12-25

Each decision below addresses a planning-level technical choice inside the approved baseline. Product scope, ERD schema, module ownership, ADR-001, ADR-003, and Constitution rules are not reopened. The three Sprint 2 policy blockers were resolved by user-approved decisions on 2026-12-25 (`DEF-15` / `DEF-T13`, `DEF-07` / `DEF-T05`, `DEF-08` / `DEF-T06`) and are reflected here; remaining deferred/legal gates and the implementation/public-launch holds are recorded explicitly.

---

## R1. ASP.NET Core Identity mapped to approved ERD tables

**Decision**: Use ASP.NET Core Identity services (`PasswordHasher`, `UserManager` as needed) through custom stores implemented in Identity & Access and mapped with EF Core to the approved `users` table (`IdentityAccessDbContext`). Register only the store interfaces required for authentication in this slice. Do not reference `IdentityDbContext`, default EF Identity stores, or optional Identity stores for tables absent from the ERD. No `AspNet*` tables, no identity column additions to `users`, and no renames of approved tables. Role/permission tables and role APIs are not created in this slice (RBAC is out of scope); when RBAC is authorized, a custom role store must map to approved `roles`/related tables.

**Rationale**: Resolves the 2026-12-25 clarification for FR-029. `users` has the approved Identity `password_hash` but lacks optional Identity columns (security stamp, lockout counters, two-factor/claims/login/token tables), and the ownership map gives every approved table one owner. Default Identity EF stores would create unapproved `AspNet*` tables or force schema drift. Using Identity's password hashing/verification and user-management pipeline with a custom store keeps the approved schema and framework mandate intact.

**Alternatives considered**:
- Default Identity EF schema (`AspNetUsers`, `AspNetRoles`, etc.): rejected — unapproved tables and ownership violations.
- Renaming approved `users`/`roles` tables to Identity defaults: rejected — violates ERD/Glossary/ownership map.
- Reimplementing password hashing without Identity: rejected — Constitution/Architecture mandate ASP.NET Core Identity.

---

## R2. Transaction coordination and atomic signup

**Decision**: Add a small technical transaction coordinator abstraction/implementation in `BuildingBlocks.Persistence` that opens one `NpgsqlConnection` and one PostgreSQL transaction from the shared `NpgsqlDataSource` and gives participating module operations an enlisted scope. The teacher-signup orchestration lives in the API composition layer and calls public contracts in order: Identity & Access creates the `User`; Tenant Workspace creates the `Tenant`; Identity & Access creates the active `Owner` `TenantMembership`; Platform Operations creates the `Trial` `TenantSubscription` using the single active approved plan; Platform Operations appends the signup audit event. Each participating DbContext uses the same connection/transaction (`UseTransaction` where appropriate) and does not open a second connection. Any failure rolls back every participating write including audit. No Outbox, broker, MSMQ/RabbitMQ/Kafka, or distributed transaction.

**Rationale**: ADR-003 and ownership map §8 list Teacher signup as requiring the approved coordinator. Keeping the orchestration in the API composition layer avoids module-to-module code references while module contracts own their tables and invariants. One connection/transaction gives immediate consistency and clean rollback.

**Alternatives considered**:
- Sequential module writes with compensating deletes: rejected — partial states and brittle cleanup; spec FR-002 requires rollback with no orphans.
- One module directly writing another module's DbContext/tables: rejected — Constitution III/IV and ownership map.
- Outbox/eventual consistency or distributed transactions: rejected by ADR-003 and Release 1 exclusions.

**Gate**: The coordinator implementation is code and is covered by the implementation hold; no code or migration is added now. The approved migration runner (`DEF-15` / `DEF-T13`) applies per-module histories in ownership-map order (Identity & Access `users`/`refresh_tokens` → Tenant Workspace `tenants` → Identity & Access `tenant_memberships` → Platform Operations `plans`/`tenant_subscriptions`/`audit_logs`) in the shared `public` schema under a shared PostgreSQL advisory lock, never on API startup and with no runtime DDL. The staged migration order in `data-model.md` remains binding; the single approved `plans` row is provisioned via the approved migration/seed step once defined.

---

## R3. Access-token and refresh-token design and defaults

**Decision**:
- **Access token**: signed JWT (HS256 or stronger using a key supplied from configuration/secret store, never committed; issuer/audience validated) with `sub` = user id, short lifetime (plan default **15 minutes**, configuration-bound), returned only in the login/refresh JSON response for in-memory SPA use and accepted only via `Authorization: Bearer`. Never persisted in a cookie, URL, or browser storage.
- **Refresh token**: 256-bit cryptographically random value (base64url); raw value delivered only in cookie `em_refresh` (`HttpOnly`, `Secure` outside local development, `SameSite=Strict` default, `Path=/api/v1/auth`, no `Domain`, max-age plan default **7 days**, configuration-bound). Persist only its SHA-256 hash in `refresh_tokens.token_hash` (unique), with new `family_id` per login, `issued_at_utc`, `expires_at_utc`, optional redacted `created_by_ip`/`user_agent`.
- **Cookie transport**: never return the refresh token in a JSON body or URL; never store tokens in `localStorage`/`sessionStorage`; `Secure` is mandatory outside the explicit local-development exception and HTTPS is required outside local development.
- **Rotation/reuse**: every valid refresh rotates under a PostgreSQL row lock on the presented token row, inserts a new token/hash in the same family, sets old `replaced_by_token_id`, and sets the new cookie. Presenting a replaced/revoked token is reuse: revoke the entire family with `ReuseDetected`, clear cookie, issue nothing, audit. Expired/malformed/unknown/revoked tokens are rejected with no new tokens.
- **Revocation reasons**: only approved values — `Logout`, `PasswordChanged`, `ReuseDetected`, `MembershipRevoked`, `AdminRevoked`. Logout uses `Logout`; password change revokes all user tokens with `PasswordChanged`; membership revocation uses `MembershipRevoked`; administrative user deactivation/platform revocation uses `AdminRevoked`. No new reason value is introduced.

**Rationale**: Implements ADR-001/ARCH-03 and spec FR-010–FR-016. Self-contained signed access tokens avoid adding an unapproved access-token table; hashing refresh tokens means a database disclosure does not yield usable credentials; row-locked rotation prevents two winners on the same refresh token. Plan-level lifetimes/cookie attributes are configuration decisions explicitly left to planning by the spec.

**Alternatives considered**:
- Refresh token in JSON/localStorage: rejected by ADR-001 and spec.
- Opaque access tokens stored in DB: rejected — no approved table for them and unnecessary lookup load.
- Non-rotating refresh token: rejected — violates ADR-001.
- `SameSite=None` by default: rejected — widens CSRF surface; Strict is compatible with same-site SPA/API deployments (different ports on localhost are same-site). If a future deployment proves cross-site, it requires explicit security configuration and `Secure`; no silent fallback.

**Configuration guard**: Startup validation should reject missing/short JWT signing keys, non-positive lifetimes, insecure cookie settings outside Development, and CORS wildcard-with-credentials. Tests verify config and cookie attributes.

---

## R4. CSRF protection for cookie-authenticated mutations

**Decision**: Use ASP.NET Core antiforgery with an `HttpOnly` antiforgery cookie scoped to `/api/v1/auth`, `Secure` outside local development, `SameSite=Strict`, no `Domain`. The request token is returned as `csrfToken` in login/refresh JSON (for SPA memory) and from `GET /api/v1/auth/csrf` (for reload bootstrap); the SPA sends it in `X-CSRF-TOKEN`. `POST /api/v1/auth/refresh` and `POST /api/v1/auth/logout` validate the pair server-side before any token rotation/revocation/state change; missing/invalid returns `403 CSRF_VALIDATION_FAILED` with zero state change. The CSRF secret is never logged, put in URLs, or placed where unintended third parties can read it (CORS is restrictive; cookie is HttpOnly).

**Rationale**: Meets ADR-001 item 5 and FR-023 without exposing the CSRF token to third-party scripts. Antiforgery is built into the approved ASP.NET Core stack. The csrf bootstrap endpoint issues only a token/cookie pair, not a credential, and is protected by CORS/SOP from cross-origin reads.

**Alternatives considered**:
- Non-HttpOnly double-submit cookie only: workable but exposes the secret to any same-origin script read; the antiforgery cookie + explicit token header is stricter.
- Custom HMAC header alone without session state: adds bespoke crypto; built-in antiforgery is simpler and standard.
- Requiring CSRF on Bearer-authenticated endpoints (password change): unnecessary because browsers do not auto-attach `Authorization`; not required by ADR-001.

---

## R5. CORS and transport security

**Decision**: Named CORS policy with an explicit configuration allow-list (`Cors:AllowedOrigins`) of exact origins (scheme + host + optional port). Startup rejects wildcard `*`, `null`, malformed URLs, or wildcard-with-credentials. Only listed origins receive `Access-Control-Allow-Origin` (exact value) and `Access-Control-Allow-Credentials: true`; allowed methods limited to `GET`, `POST`, `PATCH`; allowed headers limited to `Authorization`, `Content-Type`, `X-CSRF-TOKEN`, `X-Correlation-ID`; exposed header `X-Correlation-ID`. Local Development may allow the configured local Angular origin; deployed environments require HTTPS and `Secure` cookies. Preflight failures reveal no data.

**Rationale**: Implements ADR-001 item 6/7 and FR-024/FR-025. Exact-origin allow-list prevents origin reflection and credential leakage; tight methods/headers reduce attack surface.

**Alternatives considered**: `AllowAnyOrigin` (rejected — incompatible with credentials and spec); regex/subdomain wildcard allow-list (rejected — lookalike/subdomain risk noted in spec edge cases); reflecting arbitrary `Origin` (rejected).

---

## R6. Rate limiting and anti-brute-force controls

**Decision**: Use ASP.NET Core built-in rate limiting with named policies and an in-process single-instance store. Default configurable limits (per client IP and policy; documented as defaults, not product rules):
- `register`: 5 requests / 10 minutes;
- `login`: 10 requests / 5 minutes;
- `refresh`, `logout`, `csrf`, `password-change`, `contact-change`: 30 requests / 5 minutes each.

Rejections return `429 RATE_LIMIT_EXCEEDED` ProblemDetails with `Retry-After`; no account is created and no tokens issued. Login uses a single non-enumerating `401 INVALID_CREDENTIALS` for unknown identifier, wrong password, inactive User, revoked/missing membership, or suspended Tenant; perform a dummy hash verification when no user is found to reduce timing/account-existence leakage. Do not trust `X-Forwarded-For` unless forwarded-headers processing is configured with known proxies; default uses connection remote IP. No account lockout columns are added to `users`; brute-force protection is rate limiting plus uniform responses (Identity lockout store is not enabled because the ERD lacks lockout fields). Single-instance store is acceptable for Release 1; multi-instance store remains deferred (`DEF-T23`) and no Redis dependency is introduced.

**Rationale**: Meets PRD NFR security, Architecture §18, Constitution VII.11, and FR-026 without inventing schema or infrastructure. Dummy-hash + uniform error addresses the spec's non-enumeration requirement.

**Alternatives considered**: Identity lockout (`AccessFailedCount`/`LockoutEnd`): rejected — columns absent from approved ERD, would require schema change; distributed limiter/Redis: rejected/deferred; no limiter: violates spec/Constitution.

---

## R7. Server-side Tenant context and authorization middleware

**Decision**: Access-token authentication populates the User identity only from verified token claims. On every authenticated request, middleware resolves the active `TenantMembership` for that User and the `Tenant` access state through public module contracts (`IMembershipDirectory`/`ITenantDirectory`), rejecting if the User is inactive, no active membership exists, or the Tenant is `Suspended`. The resolved `TenantContext` (user id, membership id, tenant id, membership type, access state) is attached to the request scope/`HttpContext.Items` and is the only Tenant selector used by handlers; authorization policies require an active Tenant context for protected endpoints. Any client-supplied `TenantId` (header/route/query/body) is ignored, never used to pick a Tenant, and must not appear in contracts. No authorization cache is used in this slice; if introduced later, max lifetime 60 seconds with invalidation on revocation. Login/refresh enforce the same eligibility: active User, active membership, Tenant access state not `Suspended`, regardless of subscription status `Trial`/`Active`/`GracePeriod`/`ReadOnly`.

**Rationale**: Directly implements Constitution I, Architecture §12, FR-017–FR-019, and the approved default suspension denial. Immediate DB-backed checks ensure revocation/deactivation/suspension take effect on the next request. Subscription lifecycle/ReadOnly matrix is out of scope; only not-`Suspended` login/access is enforced (except read-only restrictions are not implemented here).

**Alternatives considered**: Trusting a TenantId claim/header: rejected (horizontal privilege escalation); relying on EF global filters only: rejected (defense-in-depth only); longer cache: rejected. Role/permission evaluation beyond authentication membership needs is deferred to the RBAC slice.

---

## R8. Identifier policy, password policy, validation, and error contract

**Decision**: Validate request DTOs server-side with FluentValidation (planned dependency after authorization). Implement the approved identifier policy (`DEF-07` / `DEF-T05`):
- **Email**: trim whitespace, uppercase-normalize into `normalized_email`, validate syntax and length; store supplied trimmed `email` and paired normalized value.
- **Phone**: accept common Egyptian formats (leading `0`, `+20`, `0020`, spaces, hyphens), validate Egyptian mobile format and length, and normalize to digits-only international form with country code `20` and no `+` (e.g. `201012345678`) in `normalized_phone`; store supplied `phone` and paired normalized value.
- **Combination**: both email and phone may be supplied, but at least one is required; neither/empty input fails validation.
- **Login classification**: input containing `@` is classified as email and normalized as email; otherwise it is normalized as an Egyptian mobile number. Lookup uses `users.normalized_email` / `users.normalized_phone` and their approved partial unique indexes.
- **Conflicts**: duplicate/matching identifiers on registration or contact change return the stable non-enumerating `409 IDENTIFIER_CONFLICT` ProblemDetails error and do not reveal whether email or phone matched; leave no partial or modified records.
- **Contact changes**: require current-password confirmation, apply the same canonicalization/validation/uniqueness rules, send no OTP/verification, never mark contact verified, and introduce no new refresh-token revocation reason.

Password policy defaults are configuration-bound: minimum 12 characters, at least one uppercase, lowercase, digit, and non-alphanumeric, maximum 128. Use Identity `PasswordHasher` default algorithm/iterations; never log or return passwords/hashes. Errors use RFC 9457 ProblemDetails with the Sprint 1 envelope and stable `code` extension; `Cache-Control: no-store` on auth responses. Error mapping: missing/invalid input or malformed/missing identifier `400 VALIDATION_FAILED`; identifier duplicate/conflict `409 IDENTIFIER_CONFLICT`; uniform login failure `401 INVALID_CREDENTIALS`; current-password mismatch `400 CURRENT_PASSWORD_INVALID`; password policy `400 PASSWORD_POLICY_VIOLATION`; token/credential failure `401` (stable safe token error codes); authenticated-but-ineligible Tenant `403 TENANT_ACCESS_DENIED`; CSRF `403 CSRF_VALIDATION_FAILED`; rate limit `429 RATE_LIMIT_EXCEEDED`. Expose no stack/SQL/exception details.

**Rationale**: Constitution IX/XI and spec FR-001/005/007/009/020/021/027/031. The approved identifier policy closes the prior normalization/uniqueness ambiguity without altering ERD columns or constraints; a strong configurable password default is safe and testable without inventing product business rules beyond security configuration; policy remains configurable.

**Alternatives considered**: ASP.NET Core Identity default 6-character policy (rejected as weak baseline; configurable anyway); custom password hashing (rejected — Identity mandated); exception text in responses (rejected — leakage); accepting phone formats without canonicalization or revealing which identifier collided (rejected by approved `DEF-07`).

---

## R9. Audit, correlation, and logging

**Decision**: Add security audit events through Platform Operations `IAuditWriter`, participating in the same shared transaction for attributable security mutations where feasible: signup/account creation, successful login, logout, refresh-token reuse detection, password change, contact change, and token revocations. Each row stores actor/user/membership references per ERD, `action`, `entity_type`, optional `entity_id` by value, redacted `before_json`/`after_json`, `reason` when applicable, `occurred_at_utc`, `correlation_id` (UUID), optional privacy-reviewed client IP. Never store secrets, hashes, tokens, cookies, CSRF values, or unnecessary PII. Append-only enforced by the ERD `trg_audit_logs_no_update` trigger and application roles with insert/select only. Any manual-recovery password reset performed under the approved `DEF-08` / `DEF-T06` support SOP must attribute the responsible individual via `audit_logs.platform_admin_user_id`; anonymous or shared actors are prohibited. No recovery endpoint, contact restoration, OTP, automated reset, messaging automation, or new internal recovery tooling is designed in this slice. Existing Serilog/correlation middleware remains; logs include correlation IDs and auth event names but no request bodies/headers/cookies/tokens/passwords/connection strings. Errata bridge: ERD `audit_logs.correlation_id` is `uuid` while the Sprint 1 `X-Correlation-ID` header is a 1–64 character string; reuse it as the audit UUID only when it is a valid UUID, otherwise generate a per-request audit UUID and log it alongside the incoming/request correlation string.

**Rationale**: Constitution VIII/XII, FR-028, ERD audit table/trigger. Transaction participation prevents an unlogged sensitive event; the UUID bridge preserves both approved contracts without schema or header changes. The approved manual-recovery policy fixes individual attribution while keeping recovery outside the application slice and public registration gated until the SOP and required identity exist.

**Alternatives considered**: Async/after-commit audit writes (rejected for security events — possible lost audit); altering `audit_logs.correlation_id` type (rejected — source-of-truth schema not editable here); logging raw headers/bodies (rejected).

---

## R10. Test strategy, approved schema design, and implementation hold

**Decision**: Use existing three xUnit v3 projects; no new project. Unit tests cover pure rules (password policy, identifier canonicalization/classification and conflict mapping, token hashing/lifetimes, refresh state decisions, error mapping, config validation, redaction). Integration/security tests use `WebApplicationFactory` with real PostgreSQL via `ConnectionStrings__Test` and synthetic data, covering registration atomic rollback (fault injection per participating module), owner/membership invariants, approved identifier normalization/uniqueness and non-enumerating conflicts across registration/login/contact changes, login eligibility/non-enumeration, token cookie attributes/rotation/reuse/family revocation/expiry, refresh concurrency row locking, password change token revocation, contact current-password validation and no new revocation reason, CSRF, CORS, HTTPS/Secure outside Development, rate limiting/forwarded-header spoofing, secret leakage capture across logs/responses/audit, audit update/delete trigger failure, manual-recovery policy/absence checks, and cross-Tenant isolation for every protected route (`/api/v1/auth/session`, `/api/v1/auth/password/change`, `/api/v1/account/contact-details`, plus cookie-auth `/refresh`/`/logout` claims). Architecture tests extend existing rules: module boundaries/no other DbContext; model tables match approved names and ownership; no `AspNet*`; no approved rename; cross-module FK allow-list; existing `NoMigrationsGuardTests` remain in force and are not weakened. When implementation is authorized, module-owned migrations must comply with the approved `DEF-15` / `DEF-T13` deployment-time runner (per-module histories in shared `public`, ownership-map order, shared advisory lock, never API startup, no runtime DDL), and any guard evolution must be deliberate and reviewable. Categories remain `Category!=Integration` for unit/architecture and `Category=Integration` for real PostgreSQL.

**Implementation-hold rule**: Because implementation and migration generation/application are not authorized by this planning step and no schema exists yet, schema-dependent Sprint 2 integration tests **cannot run** against approved tables yet. Their test expectations are recorded, and implementation tasks/tests must remain gated (explicit skip/red-mark with authorization reference) until implementation is authorized and approved migrations provision the approved tables. Tests must never use EF InMemory, SQLite, `EnsureCreated`, migration auto-apply, or test-local DDL to bypass the protocol. Existing Sprint 1 tests remain runnable as-is. Public-registration exposure/launch tests remain gated until the approved manual-recovery SOP and required individual operator identity are available.

**Rationale**: Constitution X requires real PostgreSQL and tests as part of the feature; the spec explicitly adds automated test expectations. A documented gate avoids invalid verification claims and preserves migration governance. Approved identifier policy and migration runner are design inputs; they do not themselves authorize code or deployment.

**Alternatives considered**: Enabling InMemory for auth tests (rejected by Constitution V.11/X.3 and spec); creating temporary schema in test code (rejected — would circumvent migration governance); running migrations on API startup (rejected by approved `DEF-15`/`DEF-T13`); dropping schema tests until later without design (rejected — user requested expectations now).

---

## R11. Dependencies and configuration (planned, not added)

**Decision**: No package is added in this planning step. For authorized implementation, plan centrally via `Directory.Packages.props`: `Microsoft.AspNetCore.Authentication.JwtBearer` (version aligned to .NET 10), `FluentValidation` (permissive licence; verify at restore), and whatever Identity core package/reference Identity & Access needs for `PasswordHasher`/store interfaces without adding the default EF Identity store package. Keep existing Serilog, EF Core/Npgsql, xUnit/ArchUnitNET. Do not add MediatR, Redis, Testcontainers, mock frameworks, or messaging libraries. Configuration keys (names planned, values deployment-provided/secrets outside source): `ConnectionStrings:Default`/`ConnectionStrings__Test`, JWT issuer/audience/signing key/access lifetime, refresh token lifetime, `Auth:Cookie:*` settings, `Cors:AllowedOrigins`, rate-limit policy values, and a launch-gate flag for public registration that must remain off until the approved manual-recovery SOP and required individually attributable Platform Admin/support operator identity are available. Startup validation fails clearly without echoing secrets.

**Rationale**: Keeps dependency/licence review explicit and avoids adding anything before implementation authorization per AGENTS.md. Central package management makes review auditable; no unapproved infrastructure.

**Alternatives considered**: Adding Identity EF package and default stores (rejected by R1); adding Redis or Testcontainers (rejected/deferred); hardcoding secrets/defaults in source (rejected).

---

## R12. Resolved decisions, remaining gates, and implementation hold

| Item | Status | Effect on this plan |
| :--- | :--- | :--- |
| `DEF-T13` / `DEF-15` migration orchestration | **Resolved decision (2026-12-25)** | Approved dedicated deployment-time migration runner with per-module histories in shared `public`, ownership-map order, shared PostgreSQL advisory lock, no API-startup migrations, no runtime DDL; single approved `plans` row provisioned via approved migration/seed step once defined. No migration file, folder, schema, seed, or migration-based test execution is created by this planning step; implementation remains unauthorized. |
| `DEF-T05` / `DEF-07` email/phone canonicalization, uniqueness, login classification, and contact-change rules | **Resolved decision (2026-12-25)** | Approved policy as specified in R8 and the ERD: trim/uppercase email; validate Egyptian mobile format/length and normalize common formats to digits-only international form with country code `20` and no `+`; both identifiers may be supplied with at least one required; login contains `@` = email otherwise phone; uniqueness via approved partial unique indexes; stable non-enumerating `409 IDENTIFIER_CONFLICT`; contact changes require current password and add no new refresh-token revocation reason. No rule beyond this approved policy is invented. |
| `DEF-T06` / `DEF-08` manual account-recovery verification SOP | **Resolved policy (2026-12-25); public-launch gate remains** | Approved SOP-only policy: ownership verification, password reset only, revoke all active refresh tokens after reset, attribution to an individually attributable Platform Admin/support operator via `audit_logs.platform_admin_user_id` (no anonymous/shared actor), no contact restoration/OTP/automation/public endpoint/new tooling in this slice. No recovery flow is planned. Public registration stays not exposed/not launched until the approved SOP and required operator identity are available. |
| `DEF-T23` multi-instance rate-limiter store | Deferred (single-instance acceptable) | In-process limiter only; no Redis. |
| `DEF-T02` / `DEF-03` suspension restriction matrix | Deferred/out of scope | Only default `Suspended` login/access denial is enforced. |
| Legal gates (`LEGAL-01`–`LEGAL-12`) / `DEF-01`, `DEF-04` | Pre-pilot mandatory | Synthetic test data only; no ConsentRecord/retention/data-residency invention. |
| SPA auth integration (Angular screens/token handling/multi-tab) | Later-slice dependency | Contract designed for future SPA; no Angular code here. |
| `ADR-002` MediatR licence gate | Open (not needed) | No MediatR dependency/handlers. |

**Implementation and launch holds**: No implementation, `tasks.md` generation, migration generation/application, dependency addition, seed creation, or public registration launch is authorized by this plan. The three Sprint 2 policy decisions are resolved, but implementation waits for explicit user authorization; public registration must not be exposed or launched until the approved manual-recovery SOP and the required individually attributable Platform Admin/support operator identity are actually available. Planning artifacts stop here and report the remaining gates to the user.
