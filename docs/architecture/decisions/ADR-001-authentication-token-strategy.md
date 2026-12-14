# ADR-001: Cookie-Based Authentication and Token Lifecycle

- **Status:** Approved
- **Date:** 14 December 2026
- **Decision owner:** Product Owner / Architecture
- **Supersedes:** AD-001 in `docs/architecture/ARCHITECTURE.md` (open decision)
- **Related:** `docs/governance/DECISION-REGISTER.md` ARCH-03

## Context

The Angular SPA and ASP.NET Core API need a secure authentication mechanism. The previous architecture left token storage and transport open. The application handles children's data, assistant access, and platform administration, so token theft and session fixation are material risks.

## Decision

Use cookie-based authentication with a short-lived access token and a rotating refresh token.

1. The refresh token is stored in an `HttpOnly`, `Secure`, appropriately configured `SameSite` cookie. It is never stored in `localStorage` or `sessionStorage`.
2. The access token is short-lived and held in memory in the SPA. It is sent in the `Authorization` header.
3. Refresh tokens rotate on every use. A reused/revoked token invalidates the token family.
4. Revoke refresh tokens on logout, password change, account deactivation, assistant revocation, and platform-admin revocation.
5. Implement CSRF protection for cookie-authenticated operations (double-submit token or an equivalent server-validated mechanism).
6. Configure strict CORS with an explicit allow-list of frontend origins.
7. Use HTTPS everywhere outside local development. Set `Secure` cookies outside local development.
8. Assistant revocation takes effect immediately. If an authorization cache is used, its maximum lifetime is 60 seconds and it must be invalidated on revocation.
9. Platform Admin authentication requires MFA and separate routes/policies.
10. Do not log access tokens, refresh tokens, cookies, or CSRF secrets.

## Consequences

- The API needs a refresh endpoint, CSRF validation, and CORS configuration.
- The database needs a `refresh_tokens` table with token hashes, families, expiry, and revocation.
- Multi-tab refresh requires coordination to avoid unnecessary token-family revocation.
- The SPA must handle access-token expiry and refresh failures gracefully.
- `localStorage` token storage is prohibited.

## Alternatives considered

- **Bearer tokens in `localStorage`:** rejected due to XSS token theft.
- **Access token in an HttpOnly cookie only:** viable, but increases CSRF surface and complicates API clients; the chosen hybrid keeps the access token out of persistent storage.
- **Backend-for-frontend (BFF):** not needed for the current single-SPA/single-API topology.

## References

- `docs/architecture/ARCHITECTURE.md` §14
- `docs/governance/DECISION-REGISTER.md` ARCH-03
- `docs/product/ERD.md` `refresh_tokens`
