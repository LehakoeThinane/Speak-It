# EnglishSchool

[![CI](https://github.com/LehakoeThinane/Speak-It/actions/workflows/ci.yml/badge.svg)](https://github.com/LehakoeThinane/Speak-It/actions/workflows/ci.yml)

An online English school for anyone in the world: adults learning for themselves, and parents enrolling their
children. It will offer recorded video lessons, readings, quizzes, speaking practice and tutor feedback, sold as
subscriptions priced per country.

> `EnglishSchool` is a placeholder product name.
>
> **Status:** Stage 1a (foundation) is complete. People can sign up as an adult or as a parent, add children, confirm
> their email, sign in (children with a username and PIN), reset passwords and PINs, and see a dashboard. Courses,
> payments and learning features come in later stages. See [docs/stage-1a-notes.md](docs/stage-1a-notes.md).

## Architecture in brief

- **Modular monolith** on .NET 10 (ASP.NET Core minimal APIs): one deployable, made of modules that each own their
  data ([ADR 0002](docs/adr/0002-modular-monolith.md)). Modules talk only through each other's `.Contracts` projects,
  and architecture tests enforce it.
- **PostgreSQL 17**, one schema per module, EF Core 10 ([ADR 0003](docs/adr/0003-postgresql.md)).
- **Cookie sessions** with ASP.NET Core Identity and antiforgery tokens on every write. No tokens are kept in the
  browser ([ADR 0004](docs/adr/0004-cookie-sessions-over-jwt.md)).
- **One origin:** the API container also serves the Vue app ([ADR 0005](docs/adr/0005-one-origin-api-serves-spa.md)).
- **Transactional outbox** for events between modules, delivered by a background service
  ([ADR 0006](docs/adr/0006-transactional-outbox.md)).
- **Vue 3 + TypeScript + Vite** front end. Every API call goes through a client generated from the API's OpenAPI
  document, and all text lives in translation files.

The full design is in [docs/hld.md](docs/hld.md), and the decisions behind it are in [docs/adr/](docs/adr/).

## Prerequisites

| Tool | Version | Notes |
| --- | --- | --- |
| .NET SDK | 10.0.404 or a later 10.0.4xx patch | Pinned in `global.json` |
| Node.js | 26 | See `.nvmrc` |
| pnpm | 10 | `npm install --global pnpm@10` |
| Docker | Docker Desktop or Engine with Compose v2+ | Runs PostgreSQL and Mailpit, and the integration tests |

## Run the whole app (one command)

```bash
docker compose up --build
```

| What | Where |
| --- | --- |
| The app (Vue app and API, one origin) | http://localhost:8080 |
| API reference (Scalar) | http://localhost:8080/scalar |
| Mailpit: every email the app sends | http://localhost:8025 |
| Hangfire dashboard | http://localhost:8080/hangfire |
| PostgreSQL | `localhost:5432`, database `englishschool`, user `englishschool` |

The first start applies the database migrations and creates the [seeded logins](#seeded-logins-development-only).
Stop the stack with `docker compose down`; your data stays in the `pgdata` volume. To start again from an empty
database, run `docker compose down --volumes`.

## Develop with hot reload

Run the database and Mailpit in Docker, and the API and web app on your machine.

```bash
# 1. Database and email
docker compose up -d db mailpit

# 2. One-time: tell the API where the database is (kept in user-secrets, never in the repository)
dotnet user-secrets set "ConnectionStrings:Database" "Host=localhost;Port=5432;Database=englishschool;Username=englishschool;Password=englishschool_dev" --project backend/src/Host/EnglishSchool.Api

# 3. API on http://localhost:5080 (migrates and seeds the database on start)
dotnet run --project backend/src/Host/EnglishSchool.Api --launch-profile http

# 4. In a second terminal: the web app on http://localhost:5173 (passes /api through to the API)
pnpm -C frontend/web install
pnpm -C frontend/web dev
```

Open http://localhost:5173. Emails link to this address in development.

If you change the API, regenerate the typed client while the API is running:

```bash
pnpm -C frontend/web api:generate          # reads http://localhost:5080/openapi/v1.json
```

## Test

| What | Command | Needs |
| --- | --- | --- |
| Back end: build, unit, architecture and integration tests | `dotnet build backend/EnglishSchool.slnx` then `dotnet test backend/EnglishSchool.slnx` | Docker (the integration tests start PostgreSQL 17 with Testcontainers) |
| Front end: lint, unit tests, build | `pnpm -C frontend/web lint && pnpm -C frontend/web test && pnpm -C frontend/web build` | |
| Front end: type check | `pnpm -C frontend/web typecheck` | |
| End-to-end (Playwright) | `pnpm -C frontend/web exec playwright install chromium` once, then `pnpm -C frontend/web test:e2e` | `docker compose up --build` running |

CI ([.github/workflows/ci.yml](.github/workflows/ci.yml)) runs the back-end and front-end checks on every pull
request and every push to `main`. The end-to-end tests join CI in Stage 1b.

**Recommended branch protection for `main`:** require the **Back end** and **Front end** checks to pass before
merging.

## Seeded logins (Development only)

In the `Development` environment the API creates these demo users on first start (`Database:SeedDevelopmentData`).
They exist only in local databases, and the seeder refuses to run in Production.

| Who | Sign in with | Password / PIN |
| --- | --- | --- |
| Admin | `admin@englishschool.local` | `Dev-password-2026` |
| Tutor | `tutor@englishschool.local` | `Dev-password-2026` |
| Adult learner | `adult@englishschool.local` | `Dev-password-2026` |
| Guardian (two children) | `guardian@englishschool.local` | `Dev-password-2026` |
| Child: Lerato | username `lerato` ("I'm a child" tab) | PIN `482915` |
| Child: Sipho | username `sipho` ("I'm a child" tab) | PIN `739164` |

Staff accounts need two-factor sign-in. The seeded admin and tutor share the authenticator key
`DEVSTAFFTWOFACTORKEYDEVSTAFFTWOF`: add it to any authenticator app (manual entry, TOTP, 6 digits, 30 seconds)
to get their codes. This key is for local databases only.

## Project layout

```
.github/workflows/ci.yml          CI: back-end and front-end jobs
docker-compose.yml                PostgreSQL 17, Mailpit, and the API serving the app
docs/
  hld.md                          High-level design
  adr/                            Architecture decision records
  stage-1a-plan.md                The approved plan for this stage
  stage-1a-notes.md               What was built, decisions, known gaps, what's next
backend/
  EnglishSchool.slnx
  Directory.Build.props           Nullable, warnings as errors, analyzers
  Directory.Packages.props        Central package versions
  src/
    Host/EnglishSchool.Api/       The deployable: wires modules together, middleware, health, OpenAPI, SPA hosting
    BuildingBlocks/
      EnglishSchool.SharedKernel/ Result/Error, entities, integration events, outbox, validation filter
    Modules/
      Identity/                   Accounts, learners, consents, country rules, sign-in
        EnglishSchool.Modules.Identity/            Domain, Features (one folder per use case), Infrastructure
        EnglishSchool.Modules.Identity.Contracts/  Public interface and integration events
      Notifications/              Stage 1a stub: sends email for Identity events
  tests/
    EnglishSchool.SharedKernel.UnitTests/
    EnglishSchool.Modules.Identity.UnitTests/
    EnglishSchool.ArchitectureTests/   Module boundary and layer rules
    EnglishSchool.IntegrationTests/    Real PostgreSQL (Testcontainers) + WebApplicationFactory
frontend/web/
  src/api/                        Generated client (schema.d.ts), wrapper, session, Problem Details
  src/pages/                      One component per route
  src/components/                 Accessible form building blocks
  src/locales/en.json             All user-facing text
  tests/unit/                     Vitest
  e2e/                            Playwright
```

## Configuration

Settings are strongly typed and checked when the API starts. **Secrets never go in the repository:** use
user-secrets locally and Key Vault in Azure (Stage 1b).

| Setting | Purpose |
| --- | --- |
| `ConnectionStrings:Database` | PostgreSQL connection |
| `Email:*` | SMTP host and port, sender, and `AppBaseUrl` for links in emails |
| `Identity:CurrentPrivacyPolicyVersion` | The policy version people must accept to sign up |
| `RateLimiting:AuthPermitLimit`, `AuthWindowSeconds` | Per-IP limit on sign-in, registration and PIN endpoints |
| `ForwardedHeaders:KnownProxies`, `KnownNetworks` | Proxies trusted to report the client IP |
| `Database:MigrateOnStartup`, `SeedDevelopmentData` | Development conveniences; off by default |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | Switches on OpenTelemetry export |
