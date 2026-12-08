# Stage 1a notes: Foundation (app)

Completed 2026-12-07. Plan: [stage-1a-plan.md](stage-1a-plan.md). Design: [hld.md](hld.md).

## In one paragraph

A new developer can clone the repository, run `docker compose up --build`, and at http://localhost:8080:
- register as an adult or as a parent;
- confirm the email from Mailpit;
- sign in, including children with a username and PIN;
- add children and set their PINs;
- reset a forgotten password;
- see a dashboard.

The back end is a modular monolith with two modules, Identity and a Notifications stub. Architecture tests enforce
its boundaries. Events between modules go through a transactional outbox. CI builds and tests both halves on every
pull request.

## What was built

| Area | What |
| --- | --- |
| Repository | Pinned SDKs (`global.json`, `.nvmrc`); warnings are errors; central package versions; 10 ADRs; README |
| Host | Minimal API host; one-line module registry; RFC 9457 Problem Details for every error (stable `code`, correlation ID, no internal details); Serilog; OpenTelemetry; per-IP auth rate limit; antiforgery on every write; security headers and CSP; health checks; OpenAPI and Scalar; serves the Vue build |
| SharedKernel | `Result`/`Error`, entities with UUID v7 IDs, integration events, validation filter, `[PersonalData]`, outbox |
| Outbox | Written in the same save as the change; signalled after commit; a background service with a 2-second safety poll; short-lease claims with `SKIP LOCKED`; per-handler records; back-off; give-up |
| Identity | Accounts (adult or guardian), learners, consents, country rules (249 countries), age rule, PIN rule; registration, confirmation, sign-in (email or PIN), lockout, password reset, `/me`, add child, child PIN reset, registration options; account-scoped queries; dev seed |
| Notifications (stub) | SMTP email for confirmation, "already registered" and password reset |
| Front end | Vue 3, TypeScript, Vite, Tailwind, vue-i18n (compiled at build time); generated API client and wrapper; route guards; all Stage 1a pages; accessible form building blocks; larger-text setting |
| Tests | Back end **201** (33 SharedKernel unit, 65 Identity unit, 22 architecture, 81 integration on PostgreSQL 17). Front end **37** unit tests and **2** Playwright end-to-end tests |
| CI | GitHub Actions: back-end job (build, unit, architecture, integration) and front-end job (lint, type check, unit, build) |

## Decisions made along the way

Recorded in commits, pull requests and the ADRs below.

1. **The outbox claims work with a short lease, and handlers run outside any transaction.** The first design kept a
   transaction open while handlers ran, and the integration tests found that this could deadlock against strong
   table locks (migrations, test resets) in a way PostgreSQL can't detect. Delivery is at least once per handler.
   ([ADR 0006](adr/0006-transactional-outbox.md), updated)
2. **Authentication endpoints reveal nothing about accounts:** the same answers for existing and missing emails,
   usernames and learners. Passwords are at least 12 characters with no composition rules.
   ([ADR 0010](adr/0010-auth-endpoints-reveal-nothing.md), new)
3. **Children's sessions** last 8 hours, are never extended, and end when the browser closes. Email users get 14
   days, sliding. Sessions end within 10 minutes of a password or PIN change.
4. **"Is a minor"** is computed from birth year and country, never stored. A guardian's own consent is stored at
   account level (`learner_id` is null).
5. **`GET /api/v1/auth/registration-options`** replaced the planned `GET /countries`: one call returns the open
   countries and the current privacy-policy version. Country names come from the browser (`Intl.DisplayNames`).
6. **Reset links carry `userId`**, not the email address.
7. **Unreadable request bodies** always return a 400 Problem Details (`bad_request`), found by running the stack:
   Development used to return 500.
8. **Integration test classes run one at a time**, with a Respawn reset between them, trading some speed for
   reliability.
9. **Dependencies added beyond the plan:** a transitive pin of `Newtonsoft.Json` 13.0.4 (Hangfire pulled in a
   version with a known vulnerability), and `globals`, which `eslint-plugin-vuejs-accessibility` needs.
10. **CI was brought forward** from step 15 to step 11, at the owner's request.

### Bugs the tests found (all fixed)

- **Outbox:** a handler that failed straight away had its error recorded as `TargetInvocationException`.
- **Outbox:** the deadlock described in decision 1.
- **API:** a 409 that named a field came back as a 400.
- **API:** child sign-in answered 400 instead of the uniform 401 for long input.
- **API:** invalid JSON returned 500 in Development.
- **Front end:** `@` in a translation would have broken at runtime.
- **Front end:** the header kept showing "Sign in" after signing in. The Playwright test found this one.

## Definition of done

| Item | Status | Evidence |
| --- | --- | --- |
| `docker compose up` starts everything; README steps work | ✅ | Stack rebuilt and smoke-tested (register → Mailpit → confirm → sign in → `/me` → sign out); Playwright runs against it |
| Adult and guardian registration, child creation, email confirmation, both kinds of sign-in, sign-out, password reset and PIN reset work in the browser | ✅ | Playwright covers adult registration, confirmation, sign-in, dashboard, sign-out and child sign-in. Guardian registration, adding a child and PIN reset are covered by integration tests and the owner's manual run of the app. **Gap:** no e2e test yet for guardian, add-child and PIN reset |
| `dotnet build` has zero warnings; all tests pass locally and in CI | ✅ | 0 warnings (Release); 201 + 37 + 2 tests; CI green on PRs #5–#8 |
| Architecture tests enforce the module rules | ✅ | 22 rules; proven to fail on an injected forbidden reference |
| Cross-account access and age-edge tests pass | ✅ | `LearnerTests.A_guardian_cannot_read_or_change_another_guardians_learners`; age edge in unit and integration tests |
| Confirmation email appears in Mailpit within a few seconds | ✅ | Outbox wakes on commit; seen in Mailpit almost at once |
| The front end uses only the generated client; no user-facing literals in components | ✅ | No hand-written API calls (the only direct `fetch` is the wrapper getting the antiforgery token); lint rule `no-raw-text` is on and proven to catch literals |
| ADRs 0001–0009 written; README complete | ✅ | Plus ADR 0010 |
| `docs/stage-1a-notes.md` | ✅ | This file |

## Known gaps and risks

| Gap | Impact | When |
| --- | --- | --- |
| **Data-protection keys aren't saved anywhere** (only inside the container) | Rebuilding the container ends every session and invalidates every email link already sent | 1b (Key Vault or blob storage) |
| End-to-end tests aren't in CI | A UI regression is only caught locally | 1b |
| Forwarded headers trust no proxies by default | Behind Cloudflare, all users would share one rate-limit bucket until it's configured | 1b (Cloudflare and App Service ranges) |
| Notifications has no email log | A crash at the wrong moment can send an email twice | Stage 6 (or sooner if it matters) |
| Outbox: no clean-up of processed rows, and no dead-letter view | Rows pile up; failed messages are only visible in the database and logs | Later, as Hangfire jobs and an admin page |
| The test PostgreSQL container occasionally fails to start on Windows Docker Desktop | The whole integration suite fails at once; a rerun passes. Not seen in CI | Watch |
| Two-factor sign-in (TOTP) for staff | The hld requires it for tutors and admins | Stage 2, before admin authoring |
| Consent isn't asked again when the policy version changes | Existing users stay on the old version | Later stage |
| No privacy policy page | The sign-up checkbox names a version but links to nothing | Before launch |
| A child coming of age can't move to an email login | — | Later stage |
| Data export and delete jobs | `[PersonalData]` is in place, but the jobs aren't built | Later stage |
| The dev Dockerfile lists every project file by hand | A new module has to be added there | Fix in 1b's production Dockerfile |
| Registration timing differs slightly for existing emails | A small enumeration signal (ADR 0010) | Accepted for v1 |

## Disagreements between `hld.md` and `CLAUDE.md` (resolved 2026-12-07)

`CLAUDE.md` was followed during the stage, and `hld.md` has since been brought into line:

1. **Sentry** was listed in `hld.md` but isn't in the stack. Removed; errors are found through logs and traces.
2. **`price_tier` on `CountryRule`** in Identity. Removed; pricing belongs to Billing.
3. **TOTP for staff:** `hld.md` now says it's built in Stage 2, before admin authoring.
4. **Consent record:** `hld.md` now shows `account_id`, an optional `learner_id`, `consent_type` and `ip_address`.

Also aligned: minor status is computed, not stored; an account may have no learners (a new guardian); outbox
handlers run outside any transaction.

## What Stage 1b needs

- A production Dockerfile on the chiselled `-extra` image, non-root, with the front end built in. Replace the
  hand-written project list.
- Saved **data-protection keys**, Key Vault for secrets, and the Cloudflare and App Service **forwarded-header**
  ranges.
- CI: run the end-to-end tests against `docker compose up`; build the image; build EF migration bundles; add CodeQL
  and Dependabot; pin actions to commit SHAs.
- Bicep for App Service, PostgreSQL Flexible Server, Key Vault and Log Analytics, plus a manual deploy workflow
  (see the 1b kickoff).

## What Stage 2 (Catalogue) needs from this stage

- **Add a module the same way:** a `src/Modules/<Name>/` folder with an implementation project and a `.Contracts`
  project, a schema and migrations, `AddModuleDatabase`/`AddModuleOutbox`, and one line in `ModuleRegistry`. The
  architecture tests pick it up automatically.
- **Admin authoring** should use the `Admin` role and policies. Add TOTP for staff first.
- **Account-scoped data** should copy Identity's query-filter pattern (`ICurrentAccount`). Catalogue data is global,
  so most of it won't need one.
- **Front end:** add pages in `src/pages`, routes with `meta`, text in `en.json`, and calls only through
  `api.client`. Run `pnpm api:generate` after changing endpoints.
