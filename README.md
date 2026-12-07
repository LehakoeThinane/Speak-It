# EnglishSchool

An online English school for anyone in the world: adults learning for themselves, and parents enrolling their
children. Recorded video lessons, readings, quizzes, speaking practice and tutor feedback, sold as subscriptions priced
per country.

> `EnglishSchool` is a placeholder product name.
>
> **Status:** Stage 1a (foundation) in progress. This README is filled in as the stage is built.

## Architecture in brief

- **Modular monolith** on .NET 10 (ASP.NET Core minimal APIs). One deployable, with modules that own their own data
  ([ADR 0002](docs/adr/0002-modular-monolith.md)).
- **PostgreSQL 17**, one schema per module, EF Core 10 ([ADR 0003](docs/adr/0003-postgresql.md)).
- **Cookie sessions** with ASP.NET Core Identity; no tokens in the browser ([ADR 0004](docs/adr/0004-cookie-sessions-over-jwt.md)).
- **One origin**: the API container also serves the Vue 3 app ([ADR 0005](docs/adr/0005-one-origin-api-serves-spa.md)).
- **Transactional outbox** for events between modules ([ADR 0006](docs/adr/0006-transactional-outbox.md)).
- Vue 3 + TypeScript + Vite front end, using a TypeScript client generated from the API's OpenAPI document.

The full design is in [docs/hld.md](docs/hld.md); decisions are in [docs/adr/](docs/adr/).

## Prerequisites

- .NET SDK 10.0.404 or a later 10.0.4xx patch (pinned in `global.json`)
- Node.js 26 (see `.nvmrc`) and pnpm 10
- Docker Desktop (or Docker Engine) with Compose v2+

## Running locally

_To be completed in Stage 1a._

## Testing

_To be completed in Stage 1a._

## Seeded logins (Development only)

In the `Development` environment the API creates these demo users on first start (`Database:SeedDevelopmentData`).
They exist only in local databases; the seeder refuses to run in Production.

| Who | Sign in with | Password / PIN |
| --- | --- | --- |
| Admin | `admin@englishschool.local` | `Dev-password-2026` |
| Tutor | `tutor@englishschool.local` | `Dev-password-2026` |
| Adult learner | `adult@englishschool.local` | `Dev-password-2026` |
| Guardian (two children) | `guardian@englishschool.local` | `Dev-password-2026` |
| Child: Lerato | username `lerato` | PIN `482915` |
| Child: Sipho | username `sipho` | PIN `739164` |

## Project layout

```
backend/    .NET solution: Host API, SharedKernel, modules (each with a Contracts project), tests
frontend/   Vue app (frontend/web)
docs/       High-level design, ADRs, stage notes
```

_A fuller layout follows in Stage 1a._
