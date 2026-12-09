# 14. Video hosting behind `IVideoHost`, with direct uploads and a local fake

Date: 2026-12-09

## Status

Accepted

## Context

Lesson videos are large (hundreds of MB), and many admins and learners are on slow or unreliable connections.
Bunny Stream is the chosen host (CLAUDE.md). Building and testing against the real service would cost money,
need secrets on every developer machine and in CI, and make tests depend on the internet.

## Decision

- The Media module owns video records (`media.videos`: provider, provider video ID, status
  Uploading / Encoding / Ready / Failed, duration) and talks to hosts only through **`IVideoHost`**.
  Other modules use `IMediaModule` (Contracts) and store video IDs as plain IDs.
- **`Media:Provider`** chooses the host:
  - **`Bunny`** in real environments: a typed `HttpClient` with the standard resilience handler creates the video,
    and needs `Media:Bunny:LibraryId`, `ApiKey` and `WebhookSecret` (from user-secrets or Key Vault);
  - **`Local`** (the default) in development and tests: a minimal TUS server inside the API stores files on disk
    and marks a video ready after `Media:LocalEncodingSeconds` (3).
- **The browser uploads straight to the host** with the TUS resumable protocol (`tus-js-client`), in 25 MB chunks
  (Bunny accepts under 30 MB). The API only issues a short-lived **upload ticket**: endpoint, headers and metadata.
  For Bunny the headers carry a signature (SHA-256 of library ID + API key + expiry + video ID). The API never
  streams video. Our antiforgery token is added only when the endpoint is our own origin (the local host).
- **Encoding results arrive by webhook** and follow the CLAUDE.md rule: verify the signature → store the event under
  a unique (provider, reference) → return 200 → process in a Hangfire job. Processing is idempotent and ignores
  out-of-order events (a late "encoding" never overwrites "ready"). The local host finishes uploads through the same
  inbox and processor, so development exercises the real path. `VideoReady` and `VideoFailed` go to the outbox.
- Catalogue asks Media which videos are ready when it checks whether a version can go to review.

## Consequences

- Stage 2 was built and tested end to end (including a Playwright test that uploads a file) with no Bunny account
  and no cost.
- Uploads resume after a dropped connection, and the API's bandwidth and memory don't grow with video size.
- **Before going live with Bunny:** the webhook signature format (HMAC-SHA256 of the body, hex, in
  `X-BunnyStream-Signature`) is an assumption and must be checked against Bunny's current documentation with a real
  library. A start-up check should also refuse `Media:Provider=Local` in Production.
- Learner playback (signed, expiring URLs) is Stage 3 and will be another method on the same abstraction.
- Another host (for example Cloudflare Stream) means one more `IVideoHost` and webhook reader, with no change to
  Catalogue.
