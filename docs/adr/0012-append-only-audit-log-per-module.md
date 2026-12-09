# 12. An append-only audit log in each module

Date: 2026-12-09

## Status

Accepted

## Context

From Stage 2, staff change things that matter: who is staff, what a course contains, what gets published. We need
to answer "who did this, and when?" later, and nobody (including someone with database access through the app)
should be able to quietly rewrite that history. Modules own their data (ADR 0002), so one shared audit table would
break the module boundaries.

## Decision

- Each module with staff actions has its own **`audit_log`** table in its schema (`identity`, `catalogue`,
  `media`): ID (UUID v7), actor user ID (null for jobs and the CLI), a stable dotted action name
  (`staff.invited`, `catalogue.version_published`), target type and ID, a small JSON `details`, and `occurred_at`.
- The entry is added to the **same `SaveChanges` as the change**, so a change is never saved without its entry or
  the other way round. A small shared helper in SharedKernel (`AuditEntry`, `AddAuditLog`, `MakeAuditLogAppendOnly`)
  keeps the tables the same.
- **Append-only in the database:** a trigger on each `audit_log` table raises an error on any `UPDATE` or
  `DELETE`, whoever runs it. The application has no code path to change or remove entries. An integration test
  proves an update is refused.

### Change from the Stage 2 plan

The plan (D3) said the app's database role would get only `INSERT, SELECT` on these tables. Locally and in tests
the app connects as the database owner, so grants alone would protect nothing yet. The trigger works for every
role today. Separate migration and app roles (with the grant as a second layer) come with the Azure set-up in
Stage 1b.

## Consequences

- History can't be edited through the app or by accident; removing the trigger needs a deliberate migration,
  which shows up in review.
- Audit entries are personal data when they name a user: export and delete jobs (Stage 6) must handle them, and
  deleting a user will mean keeping entries with the actor ID removed, not deleting rows (the trigger will need a
  narrow, reviewed exception then).
- Reading the log across modules (an audit screen, Stage 6) goes through each module's contract or the Reporting
  module, not a cross-schema query.
