# 4. Cookie sessions instead of JWTs in the browser

Date: 2026-12-02

## Status

Accepted

## Context

The only client is our own Vue web app, served from the same origin as the API (ADR 0005). Users include children,
and the platform handles payments, so the OWASP ASVS level 2 target applies. A common SPA pattern stores JWTs in
`localStorage`, where any injected script can read them, and revoking them before expiry is awkward.

## Decision

Use ASP.NET Core Identity with cookie authentication:

- Session cookie is `HttpOnly`, `Secure` (outside local development), `SameSite=Lax`, with sliding expiry
  (14 days for account holders and staff, 8 hours for children).
- No access or refresh tokens are ever exposed to JavaScript.
- Every state-changing request must carry an antiforgery token in the `X-XSRF-TOKEN` header, fetched from
  `GET /api/v1/antiforgery`. An endpoint filter checks it on all POST, PUT, PATCH and DELETE calls under `/api/v1`.
- The API returns 401/403 as Problem Details, never as a redirect to a login page.
- Identity's security stamp lets us end sessions (password reset, sign out everywhere).

## Consequences

- XSS cannot steal a session token; CSRF is handled by SameSite plus antiforgery.
- The API is effectively browser-only. A future native app or third-party client would need a token flow
  (for example, a BFF or OpenIddict), recorded in a new ADR.
- Single origin is required: cross-site cookies would need `SameSite=None` and CORS, which we avoid.
