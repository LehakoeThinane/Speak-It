# 6. Transactional outbox, delivered by a BackgroundService

Date: 2026-12-02

## Status

Accepted

## Context

Modules react to each other's changes (for example, Notifications sends a confirmation email when Identity registers
an account). If a module saves its change and then publishes an event as a separate step, a crash between the two
loses the event, or publishes an event for a change that was rolled back. We do not want a message broker at this
size. Hangfire is already in the stack, but its recurring jobs run at most once a minute, which is too slow for
user-facing emails and makes end-to-end tests slow.

## Decision

Each module has an `outbox_messages` table in its own schema.

- Aggregates raise integration events. An EF Core `SaveChanges` interceptor serialises them into the outbox in the
  **same transaction** as the change.
- After the transaction **commits**, the interceptor signals an in-process channel.
- A single `BackgroundService` in the API process delivers messages for every module. It wakes on the signal, and
  also polls every 2 seconds as a safety net (other instances, missed signals, retries).
- It claims a batch with one statement that sets a short lease (`locked_until`, 5 minutes) on rows picked with
  `FOR UPDATE SKIP LOCKED`, so several instances never deliver the same message at once. If a processor dies, the lease
  runs out and another instance takes over.
- Handlers run **outside any database transaction**. Keeping a transaction open while handlers use other connections
  can deadlock against anything that needs a strong table lock (a migration, a test reset), and PostgreSQL cannot
  detect it because one side of the wait is in application code. (Found by the Stage 1a integration tests.)
- Each message is delivered in-process to every subscriber (`IIntegrationEventHandler<T>`), each in its own DI scope.
  When a handler succeeds, an `outbox_consumers` row (message id + handler name) is saved straight away, so a retry
  runs only the handlers that failed.
- Handlers usually live in other modules with their own `DbContext`, or call outside systems (SMTP), so their work
  cannot share the outbox transaction. Delivery is therefore **at least once per handler**: a crash after a handler
  succeeds but before its consumer row commits means it runs again. Handlers must be idempotent.
- Failures increase `attempts`, store `last_error`, and set `next_attempt_at` with exponential back-off
  (capped at 15 minutes). After 10 attempts the message is left for an operator (dead-letter view later).
- Hangfire is used only for scheduled and retried jobs, not for outbox delivery.
- Events carry IDs and facts, never secrets (no tokens or passwords in payloads).

## Consequences

- No lost or phantom events. Delivery is at least once per handler; repeats happen only after a crash or a failure
  of another handler's bookkeeping, and only for the handler concerned.
- Events go out within milliseconds normally, and within about 2 seconds at worst.
- Handlers must be idempotent (for example, check whether the email for this event was already logged).
- The outbox tables need occasional clean-up of processed rows (a scheduled Hangfire job, later).
