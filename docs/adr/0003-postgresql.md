# 3. PostgreSQL as the only database

Date: 2026-12-02

## Status

Accepted

## Context

We need a relational store for accounts, subscriptions, progress and payments, with strong transactions (payments and
access changes must be consistent), JSON support (unlock rules, webhook payloads), and a managed offering in Azure
South Africa North. Background jobs (Hangfire) and the outbox also need durable storage, and we would rather not run
extra infrastructure such as a message broker or Redis at this size.

## Decision

Use PostgreSQL 17, through EF Core 10 and Npgsql:

- Azure Database for PostgreSQL Flexible Server in production; the official container locally and in tests.
- One schema per module (`identity`, `catalogue`, …), plus `hangfire` for job storage.
- EF Core migrations per module. Breaking changes follow expand → migrate → contract.
- `snake_case` names via EFCore.NamingConventions, which is normal in PostgreSQL and avoids quoted identifiers.
- Integration tests run against a real PostgreSQL container (Testcontainers), never an in-memory provider.

## Consequences

- One technology to operate, back up and restore (point-in-time restore gives an RPO of minutes).
- `jsonb`, `inet`, partial indexes, `FOR UPDATE SKIP LOCKED` and UUID columns are available and used.
- Hangfire and the outbox put job load on the same database; acceptable at this scale, to revisit if it shows up in metrics.
- Tests need Docker on developer machines and CI runners.
