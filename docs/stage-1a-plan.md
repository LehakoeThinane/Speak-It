# Stage 1a plan — Foundation (app)

Status: **complete 2026-12-07**; see [stage-1a-notes.md](stage-1a-notes.md) for what changed from this plan.
Approved 2026-12-02. Decisions on §8: all four (ask) packages approved; work is committed to the `dev`
branch, one commit per step, and merged into `main` by the owner; TOTP for staff goes in Stage 2; §7 accepted as written.

## 1. Tool check (2026-12-02)

| Tool | Found | Needed | OK? |
| --- | --- | --- | --- |
| .NET SDK | 10.0.404 | .NET 10 | Yes. `global.json` pins `10.0.404`, `rollForward: latestPatch` |
| Node | 26.7.0 | 22 LTS+ | Yes (26 has been LTS since Oct 2026). `.nvmrc` = 26, CI uses 26 |
| pnpm | 10.6.2 | 9+ | Yes. `packageManager: pnpm@10.6.2` in package.json |
| Docker | 29.2.1, Compose v5.1.0 | Docker + Compose v2+ | Installed, but **the daemon is not running**. Start Docker Desktop before Step 2 |
| git | 2.55 | — | Yes |

Note: .NET 11 (STS) shipped last month, so `nuget search` shows 11.0.0 as the latest version. CLAUDE.md says .NET 10 LTS,
so every Microsoft/EF/Npgsql package below is pinned to its newest **10.x**.

## 2. Folder and project tree

```
/
├─ .editorconfig  .gitattributes  .gitignore  .nvmrc  global.json
├─ README.md
├─ docker-compose.yml
├─ .config/dotnet-tools.json                 # local tool: dotnet-ef 10.0.15
├─ .github/workflows/ci.yml
├─ docs/
│  ├─ hld.md
│  ├─ stage-1a-plan.md  (this file)  ·  stage-1a-notes.md (end of stage)
│  └─ adr/0001 … 0009 (+ any new ones, see §7)
├─ backend/
│  ├─ EnglishSchool.slnx
│  ├─ Directory.Build.props  Directory.Packages.props  .dockerignore
│  ├─ src/
│  │  ├─ Host/EnglishSchool.Api/
│  │  │  ├─ Program.cs  ModuleRegistry.cs  Dockerfile.dev
│  │  │  ├─ Infrastructure/  (ProblemDetails, CorrelationId, SecurityHeaders, RateLimiting, Antiforgery, Telemetry, Hangfire, ForwardedHeaders)
│  │  │  ├─ appsettings.json  appsettings.Development.json
│  │  │  └─ wwwroot/  (gitignored; Vue build lands here)
│  │  ├─ BuildingBlocks/EnglishSchool.SharedKernel/
│  │  │  ├─ Results/ (Result, Result<T>, Error, ErrorType)
│  │  │  ├─ Domain/ (Entity, AggregateRoot, IDomainEvent)
│  │  │  ├─ Events/ (IIntegrationEvent, IIntegrationEventHandler<T>)
│  │  │  ├─ Outbox/ (OutboxMessage, OutboxConsumer, OutboxInterceptor, OutboxSignal, OutboxProcessor, IModuleOutbox)
│  │  │  ├─ Persistence/ (IAccountScoped, ICurrentAccount, ModuleDbContext base)
│  │  │  ├─ Validation/ (ValidationFilter<T>)
│  │  │  ├─ Endpoints/ (IModule, ResultExtensions → Problem Details)
│  │  │  └─ PersonalDataAttribute.cs
│  │  └─ Modules/
│  │     ├─ Identity/
│  │     │  ├─ EnglishSchool.Modules.Identity/
│  │     │  │  ├─ Domain/ (Account, Learner, ConsentRecord, CountryRule, AgePolicy, enums)
│  │     │  │  ├─ Features/ RegisterAdult/ RegisterGuardian/ AddChild/ ConfirmEmail/ ResendConfirmation/
│  │     │  │  │            SignIn/ SignInChild/ SignOut/ ForgotPassword/ ResetPassword/ ResetChildPin/
│  │     │  │  │            GetMe/ GetLearner/ ListCountries/   (each: Endpoint, Command|Query, Handler, Validator)
│  │     │  │  ├─ Infrastructure/ (IdentityDbContext, ApplicationUser, configurations, PinPasswordValidator,
│  │     │  │  │                   AccountClaimsFactory, CurrentAccount, Seed, Migrations/)
│  │     │  │  └─ IdentityModule.cs   (AddIdentityModule / MapIdentityEndpoints)
│  │     │  └─ EnglishSchool.Modules.Identity.Contracts/ (IIdentityModule, AccountRegistered, LearnerAdded, ConsentGiven)
│  │     └─ Notifications/
│  │        ├─ EnglishSchool.Modules.Notifications/ (stub: SmtpEmailSender, AccountRegisteredHandler, templates)
│  │        └─ EnglishSchool.Modules.Notifications.Contracts/ (empty for now; keeps the pattern)
│  └─ tests/
│     ├─ EnglishSchool.ArchitectureTests/
│     ├─ EnglishSchool.SharedKernel.UnitTests/      (Result, outbox interceptor/processor logic)
│     ├─ EnglishSchool.Modules.Identity.UnitTests/  (handlers, validators, AgePolicy, PinPasswordValidator)
│     └─ EnglishSchool.IntegrationTests/            (Testcontainers + WebApplicationFactory + Respawn; Mailpit fake via in-memory email sink)
└─ frontend/web/
   ├─ package.json  pnpm-lock.yaml  vite.config.ts  tsconfig*.json  eslint.config.ts  .prettierrc  playwright.config.ts
   ├─ src/
   │  ├─ main.ts  App.vue  router/ (routes, guards.ts)
   │  ├─ api/ (schema.d.ts generated, client.ts wrapper, queries/)
   │  ├─ stores/ (preferences.ts — larger text)
   │  ├─ locales/en.json  i18n.ts
   │  ├─ components/ (AppShell, FormField, LanguageSafe inputs…)
   │  └─ pages/ (SignIn, Register, ConfirmEmail, ForgotPassword, ResetPassword, Dashboard, AddChild, ResetChildPin, NotFound)
   ├─ tests/unit/  (client wrapper, guards, RegisterAdult form)
   └─ e2e/ (adult-signup.spec.ts)
```

The project count stays small: the Host, SharedKernel, 2 modules × 2 projects and 4 test projects.

## 3. Packages

All NuGet versions go in `Directory.Packages.props`. Anything not on CLAUDE.md's allowed list is marked **(ask)**.

### NuGet

| Package | Version | Why |
| --- | --- | --- |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 10.0.15 | Identity stores on EF Core |
| Microsoft.AspNetCore.OpenApi | 10.0.15 | Built-in OpenAPI document |
| Microsoft.EntityFrameworkCore.Design | 10.0.15 | Migrations tooling (PrivateAssets) |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 | PostgreSQL provider |
| Npgsql.OpenTelemetry | 10.0.4 | Database spans and metrics |
| Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore | 10.0.15 | First-party `/health/ready` database check (instead of the third-party Xabaril package) |
| EFCore.NamingConventions | 10.0.1 | **(ask)** snake_case table/column names, which are normal in PostgreSQL. Without it, every name is a quoted PascalCase identifier |
| Serilog.AspNetCore | 10.0.0 | Structured logs + request logging (brings Console sink) |
| OpenTelemetry.Extensions.Hosting | 1.21.0 | OTel setup |
| OpenTelemetry.Instrumentation.AspNetCore | 1.21.0 | Request spans |
| OpenTelemetry.Instrumentation.Http | 1.21.0 | HttpClient spans |
| OpenTelemetry.Exporter.OpenTelemetryProtocol | 1.21.0 | OTLP exporter (off unless `OTEL_EXPORTER_OTLP_ENDPOINT` is set) |
| Hangfire.AspNetCore | 1.8.25 | Scheduled jobs (registered only; no jobs in 1a) |
| Hangfire.PostgreSql | 1.21.1 | Hangfire storage in the `hangfire` schema |
| FluentValidation + .DependencyInjectionExtensions | 12.2.0 | Request validators |
| Scalar.AspNetCore | 3.4.1 | API reference UI in Development (named in the kickoff) |
| xunit.v3 / xunit.runner.visualstudio | 4.0.3 / 4.0.1 | Tests |
| Microsoft.NET.Test.Sdk | 18.12.0 | Test host for VS / `dotnet test` |
| Shouldly | 4.3.0 | Assertions |
| Testcontainers.PostgreSql | 4.17.0 | Real PostgreSQL in tests |
| Respawn | 7.0.0 | Reset the database between tests |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.15 | WebApplicationFactory |
| NetArchTest.Rules | 1.3.2 | Architecture rules (small; covers everything we need) |
| Bogus | 35.6.5 | Test data |

**Not added, on purpose:**
- `OpenTelemetry.Instrumentation.EntityFrameworkCore`: still beta only (1.21.0-beta.2), and `Npgsql.OpenTelemetry` already traces every database command. This **departs from the kickoff**; see §7.
- MailKit: the stub sends through the built-in `System.Net.Mail.SmtpClient` to Mailpit. That works for Mailpit and for the SMTP endpoints Resend and Brevo offer. Whether to use their HTTP APIs or MailKit can wait until the Notifications stage.

### npm (frontend/web)

| Package | Version | Why |
| --- | --- | --- |
| vue | 3.5.46 | UI |
| vue-router | 5.6.0 | Routing |
| pinia | 4.1.0 | Client state (preferences) |
| @tanstack/vue-query | 5.108.4 | Server state |
| vue-i18n | 11.4.25 | Translations |
| openapi-fetch | 0.17.0 | Typed API client runtime |
| tailwindcss + @tailwindcss/vite | 4.3.5 | Styling |
| vite | 8.4.1 | Build/dev server |
| @vitejs/plugin-vue | 6.1.1 | Vue SFCs |
| typescript | **5.9.3** | TS 7 is out, but openapi-typescript (`^5.x`) and typescript-eslint (`<6.1`) don't support it yet |
| vue-tsc | 3.3.14 | Type-check `.vue` |
| openapi-typescript | 7.13.0 | Generates `schema.d.ts` |
| @intlify/unplugin-vue-i18n | 11.2.9 | **(ask)** Precompiles messages at build time. Without it, vue-i18n's runtime compiler needs `unsafe-eval`, which our CSP forbids |
| vitest / @vue/test-utils / jsdom | 5.1.2 / 2.6.0 / 31.0.1 | Unit tests |
| @playwright/test | 1.65.2 | End-to-end test |
| eslint / eslint-plugin-vue / typescript-eslint | 10.16.0 / 10.13.0 / 8.74.0 | Lint |
| @vue/eslint-config-typescript / @vue/eslint-config-prettier / prettier | 14.9.0 / 10.2.0 / 3.10.1 | Lint + format |
| @intlify/eslint-plugin-vue-i18n | 4.5.1 | **(ask)** `no-raw-text` rule: lint fails on user-facing literals in templates (enforces a CLAUDE.md rule) |
| eslint-plugin-vuejs-accessibility | 2.6.3 | **(ask)** Lint for labels, keyboard access and alt text (WCAG rule) |
| @types/node | matching Node 26 | Types for config files |

## 4. Identity data model (schema `identity`, snake_case if EFCore.NamingConventions is approved)

**Identity tables** (`IdentityUser<Guid>` etc.): `users`, `roles`, `user_roles`, `user_claims`, `user_logins`,
`user_tokens`, `role_claims`. Ids are UUID v7, set by the app.

`users` extra columns:
| Column | Type | Notes |
| --- | --- | --- |
| kind | text | `Holder` \| `Child` \| `Staff`. Drives the password validator and sign-in path |
| created_at | timestamptz | |

Holders and staff: `user_name` = email. Children: `user_name` = chosen username (3–30 characters, `[a-z0-9._-]`, **no `@`**,
so it can never clash with an email), `email` null, `email_confirmed` unused. Unique index on `normalized_user_name`
(Identity default). Unique filtered index on `normalized_email` where not null.

`accounts`
| Column | Type | Notes |
| --- | --- | --- |
| id | uuid PK | v7 |
| holder_user_id | uuid FK → users, unique | One account per holder |
| type | text | `Adult` \| `Guardian` |
| country_code | char(2) FK → country_rules | |
| preferred_language | text | BCP 47, default `en` |
| created_at, updated_at | timestamptz | |

`learners`
| Column | Type | Notes |
| --- | --- | --- |
| id | uuid PK | |
| account_id | uuid FK → accounts | index |
| user_id | uuid FK → users, **unique** | Adult: the holder's own user |
| display_name | text `[PersonalData]` | max 50 |
| birth_year | smallint | |
| sign_in_type | text | `OwnLogin` \| `ChildPin` |
| created_at, updated_at | timestamptz | |

**Change:** `is_minor` is **computed, not stored** (AgePolicy + the country's adult age, at read time). A stored flag goes
out of date the year the child comes of age. See §7.

`consent_records` (append-only)
| Column | Type | Notes |
| --- | --- | --- |
| id | uuid PK | |
| account_id | uuid FK → accounts | **Added**, so the guardian's own privacy acceptance has somewhere to go |
| learner_id | uuid FK → learners, **nullable** | Null = consent for the account holder (guardian) |
| given_by_user_id | uuid FK → users | |
| consent_type | text | `PrivacyPolicy` \| `GuardianConsentForChild` |
| policy_version | text | |
| given_at | timestamptz | |
| ip_address | inet `[PersonalData]` | |
Index: (account_id), (learner_id).

`country_rules`
| Column | Type | Notes |
| --- | --- | --- |
| country_code | char(2) PK | ISO 3166-1 alpha-2 |
| adult_age | smallint | default 18 |
| is_blocked | bool | default false |
Seeded with all 249 ISO codes through a migration (`HasData`). **No `price_tier`**; see conflict 2 in §7.

`outbox_messages` (one per module schema; here `identity.outbox_messages`)
| Column | Type | Notes |
| --- | --- | --- |
| id | uuid PK | |
| type | text | Event CLR type name |
| payload | jsonb | |
| occurred_at | timestamptz | |
| processed_at | timestamptz null | Partial index where null |
| attempts | int | |
| last_error | text null | |
| next_attempt_at | timestamptz | Back-off: 2^attempts seconds, capped at 15 minutes. Gives up after 10 attempts (left unprocessed with the error; a dead-letter view comes later) |

`outbox_consumers` (per module schema): PK (message_id, handler_name). The handler and this row commit together,
so delivery to each subscriber is idempotent.

Roles seeded: `AccountHolder`, `Learner`, `Tutor`, `Admin`.

## 5. API endpoints

All under `/api/v1`. All writes require the antiforgery header `X-XSRF-TOKEN`. Errors are Problem Details with a stable `code`.
Rate-limit policy **auth**: sliding window, by client IP, 20 requests/minute (set in config so shared school/home IPs can be tuned).

| Method | Route | Request | Response | Auth | Limit |
| --- | --- | --- | --- | --- | --- |
| GET | /antiforgery | — | 200 `{ headerName, token }` + cookie | Anonymous | — |
| GET | /countries | — | 200 `[{ code, adultAge }]` (not blocked) | Anonymous | — |
| POST | /auth/register/adult | email, password, displayName, birthYear, countryCode, privacyPolicyVersion | 202 | Anonymous | auth |
| POST | /auth/register/guardian | email, password, countryCode, privacyPolicyVersion | 202 | Anonymous | auth |
| POST | /auth/confirm-email | userId, token | 204 / 400 | Anonymous | auth |
| POST | /auth/resend-confirmation | email | 202 (always) | Anonymous | auth |
| POST | /auth/sign-in | email, password, rememberMe | 204 + cookie / 401 / 403 `email_not_confirmed` / 423 `locked_out` | Anonymous | auth |
| POST | /auth/sign-in/child | username, pin | 204 + cookie / 401 / 423 | Anonymous | auth |
| POST | /auth/sign-out | — | 204 | Signed in | — |
| POST | /auth/forgot-password | email | 202 (always) | Anonymous | auth |
| POST | /auth/reset-password | email, token, newPassword | 204 / 400 | Anonymous | auth |
| GET | /me | — | 200 `{ user{id, kind, email?, userName}, account{id,type,countryCode,preferredLanguage}?, learners[{id,displayName,birthYear,isMinor,signInType}], roles[] }` | Signed in | — |
| POST | /learners | displayName, birthYear, username, pin | 201 `{ id }` | Role AccountHolder + account type Guardian | auth |
| GET | /learners/{id} | — | 200 learner / **404** if not in caller's account | AccountHolder | — |
| PUT | /learners/{id}/pin | pin | 204 / 404 | Guardian | auth |
| GET | /health/live, /health/ready | — | 200/503 | Anonymous, outside `/api` | — |
| GET | /openapi/v1.json | — | OpenAPI | Anonymous | — |

Design notes:
- **Registration doesn't reveal existing emails.** A duplicate email gets the same 202, and the owner gets an "you already
  have an account" email instead. The duplicate-email test checks that no second user exists and that the email was sent. (OWASP ASVS L2.)
- Cross-account access returns **404, not 403**, so an attacker can't tell whether an ID exists.
- Cookie: `HttpOnly`, `Secure` (outside Development), `SameSite=Lax`, 14-day sliding expiry; children 8 hours.
  401 from the API is a Problem Details response, never a redirect.
- Antiforgery: minimal APIs only check antiforgery automatically for form posts, so an endpoint filter on the `/api/v1`
  group validates the header on POST/PUT/PATCH/DELETE.
- Confirmation emails: the `AccountRegistered` event carries **no token**. The Notifications handler asks
  `IIdentityModule.CreateEmailConfirmationLinkAsync(userId)` (Identity.Contracts) for the link, so no secret is ever stored in the outbox.

## 6. Order of work (each step ends with build + tests green, then a commit if you agree; see §8)

1. **Repo tooling**: global.json, .editorconfig, .gitattributes, .gitignore additions, .nvmrc, Directory.Build.props,
   Directory.Packages.props, empty slnx, dotnet-ef local tool.
2. **ADRs 0001–0009** + README skeleton (filled in at the end).
3. **SharedKernel**: Result/Error, Entity/AggregateRoot, PersonalData, ValidationFilter, IModule. Plus unit tests.
4. **Host skeleton**: module registry, Problem Details, correlation ID, Serilog, OTel, security headers, forwarded
   headers, health checks, OpenAPI + Scalar, SPA fallback, TimeProvider, rate limiter, antiforgery filter, Hangfire.
   Integration test project with Testcontainers and the first health/Problem Details tests.
5. **docker-compose** (PostgreSQL, Mailpit, API from Dockerfile.dev) + user-secrets wiring. `docker compose up` gives a healthy API.
6. **Outbox**: entity, interceptor, signal after commit, processor with back-off and `SELECT … FOR UPDATE SKIP LOCKED`,
   consumer idempotency. Unit + integration tests (incl. retry after a failing subscriber).
7. **Identity: data model + migration** (users, accounts, learners, consents, country rules, seed of countries/roles),
   CurrentAccount + account query filter, PIN validator, AgePolicy. Unit tests.
8. **Identity: register adult/guardian, confirm email, resend** + Notifications stub sending through Mailpit. Integration tests.
9. **Identity: sign-in (both kinds), sign-out, lockout, forgot/reset password, /me, antiforgery endpoint.** Tests incl.
   lockout, missing antiforgery, unconfirmed email.
10. **Identity: add child, get learner, reset child PIN** + the cross-account isolation test. Development seed data.
11. **Architecture tests.**
12. **Front end scaffold**: Vite/Vue/TS strict, Tailwind, i18n, router, Pinia, vue-query, ESLint/Prettier, proxy,
    `api:generate`, client wrapper (antiforgery + 401), build into `wwwroot`. Unit tests for wrapper and guards.
13. **Front end pages**: sign-in (adult/child tabs), register (two paths), confirm, forgot/reset, dashboard, add child,
    reset PIN, not found, larger-text toggle. Form unit test. Accessibility pass (keyboard, labels, contrast).
14. **Playwright** end-to-end (local), and `Dockerfile.dev` building the Vue app too, so `docker compose up` serves the full app on :8080.
15. **CI** (`ci.yml`: back end + front end jobs).
16. **README complete, `docs/stage-1a-notes.md`**, final definition-of-done check.

## 7. Risks, deviations and things to decide

### hld.md vs CLAUDE.md disagreements (CLAUDE.md followed; please fix hld.md)
1. **Sentry** (hld §10 lists it for API and Vue errors) is not in CLAUDE.md's stack. Not added.
2. **`COUNTRY_RULE.price_tier`** (hld §6) would put pricing in Identity, but CLAUDE.md says **Billing owns country price
   tiers**. Left out of Identity; Billing will hold its own country → tier mapping in Stage 4.
3. **Two-factor (TOTP)** "required for tutors and admins" (hld §8) is in neither CLAUDE.md nor the 1a kickoff. Not built
   in 1a. Proposal: add it in Stage 2, before admin authoring goes live. Please put that in CLAUDE.md, or tell me to do it in 1a.
4. hld's ER for `CONSENT_RECORD` lacks `consent_type` and `ip_address` (the kickoff and hld §8 have them). I follow the kickoff.

### Changes I'm proposing to the kickoff/CLAUDE.md
5. **`is_minor` computed, not stored** (§4).
6. **`consent_records.account_id` + nullable `learner_id`**, for the guardian's own consent (§4).
7. **No OTel EF Core instrumentation** (beta only); Npgsql's instrumentation covers database spans.
8. **Registration doesn't reveal existing emails** (§5). The kickoff's "duplicate email" test still exists, but checks a 202 + email, not a 409.
9. **Extra endpoints**: `/countries`, `/auth/resend-confirmation`, `GET /learners/{id}` (the isolation test needs a read endpoint).
10. **Forwarded headers in 1a**, so the IP rate limiter sees real client IPs. Configured with trusted proxies from config
    (empty locally). The Cloudflare-specific setup (`CF-Connecting-IP`, Cloudflare IP ranges) goes in 1b.

### Risks
- **Age rule strictness**: someone who turns 18 this year is rejected until next year. The error says: "Because we only ask
  for your birth year, you can sign up yourself from January {year}. Until then, a parent or guardian can sign you up."
- **Child PIN brute force**: 6 digits = 1,000,000 options. Lockout (5 tries → 15 min) caps a targeted attack at about
  480 guesses/day, and the IP limit slows wider spraying. Acceptable for v1; noted in the ADR.
- **Shared IPs** (schools, families) can hit the IP limit. It's set in config and documented.
- **Global query filter for account scoping** fails closed: with no current account, account data returns no rows.
  Admin and seed code have to opt out explicitly (`IgnoreQueryFilters`), which is easy to search for in review.
- **Dockerfile.dev builds the Vue app** so "one command" gives a working browser app; day-to-day front-end work uses `pnpm dev`.

## 8. Questions for you

1. Approve the four **(ask)** packages: EFCore.NamingConventions, @intlify/unplugin-vue-i18n,
   @intlify/eslint-plugin-vue-i18n, eslint-plugin-vuejs-accessibility?
2. **Commits**: one commit per step in §6 (Conventional Commits, no Claude attribution), on `main` locally, **not pushed**
   until you say so? Or work on a branch (`stage-1a`) and open a PR at the end?
3. TOTP for staff: Stage 2 (my proposal) or 1a?
4. Anything in §7 you disagree with?
