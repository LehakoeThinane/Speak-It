# 2. Modular monolith

Date: 2026-12-02

## Status

Accepted

## Context

The platform has many distinct areas (identity, catalogue, enrolment, billing, learning, assessment, speaking, media,
notifications, support, reporting). The team is one developer, the expected load is modest (planning figure: 2,000
learners, 300 at once), and hosting cost must stay low. Microservices would bring network calls, distributed
transactions, many deployables and much more operational work, with no scaling need to justify them. A plain
layered monolith would be cheap but tends to turn into a tangle where any code reads any table.

## Decision

Build one deployable ASP.NET Core application split into modules. Each module:

- owns its data in its own PostgreSQL schema, through its own `DbContext`;
- exposes a separate `.Contracts` project (public interfaces and integration events) that other modules may use;
- keeps everything else internal.

Cross-module references are plain IDs, with no foreign keys across schemas. Modules communicate synchronously through
Contracts interfaces, or asynchronously through integration events delivered by the outbox (ADR 0006). The Host
project wires modules together; modules never reference the Host. Architecture tests in CI enforce these rules.

## Consequences

- One build, one deploy, one database server: simple and cheap to run.
- In-process calls and local transactions inside a module.
- Boundaries are real and tested, so a module (most likely Media or Reporting) can be extracted later if it needs to scale on its own.
- Some duplication is accepted (for example, a module keeping its own copy of data it learned from events) instead of reading another module's tables.
- Reporting across modules has to be built from events, not SQL joins across schemas.
