# 5. One origin: the API serves the Vue app

Date: 2026-12-02

## Status

Accepted

## Context

The first design put the Vue app on Cloudflare Pages and the API on Azure App Service. They would be on different
origins, so cookie sessions (ADR 0004) would need `SameSite=None`, CORS with credentials, and careful CSRF handling,
and browsers increasingly restrict third-party cookies. Splitting them also means two deployments that must stay in step.

## Decision

The production API container serves the built Vue app:

- The Vue build is copied into the API's `wwwroot` at image build time.
- API routes live under `/api`; health checks under `/health`; everything else falls back to `index.html`
  (`MapFallbackToFile`) so client-side routes work.
- Cloudflare proxies the whole app hostname to App Service and caches only hashed static assets.
- Cookies stay `SameSite=Lax`; there is no CORS configuration.
- Locally, the Vite dev server proxies `/api` to the API, so the browser still sees one origin.
- The future marketing site (static, SEO) can live on Cloudflare Pages on a different hostname; it holds no session.

## Consequences

- Simple, secure cookie setup; one deployable for app and API, always in step.
- Static files are served by Kestrel behind Cloudflare's cache. Fine at this scale.
- A front-end-only change still needs an image build and deploy.
