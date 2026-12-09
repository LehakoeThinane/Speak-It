# 13. Course versions, review before publishing, and edit conflicts

Date: 2026-12-09

## Status

Accepted

## Context

Learners will be enrolled in a course for weeks or months. If an admin edits a lesson while learners are working
through it, their progress, deadlines and unlock rules could change under them. The design asks for
"review before publish". Two admins (or two tabs) editing the same course must not silently overwrite each other.

## Decision

- A **course** has many **versions**. A version holds the whole outline: modules (weeks) and lesson items.
- The workflow is **Draft → In review → Published → Retired**:
  - only a **Draft** can be changed;
  - **Send for review** checks the version is complete (at least one module, no empty module, videos uploaded
    and ready, readings written, the first item can't wait for an item before it) and freezes it;
  - a reviewer **publishes** it or **sends it back** to Draft with a required comment, which the author then sees;
  - **publishing** renders reading Markdown to sanitised HTML (Markdig with raw HTML off, then HtmlSanitizer),
    makes the version **immutable**, and writes `CourseVersionPublished` to the outbox;
  - **Retire** takes a published version off sale. Publishing never retires anything by itself; Stage 3 decides
    how existing enrolments move between versions.
- **New version** deep-copies the latest published version into a new Draft. A course has at most one open
  (Draft or In review) version at a time.
- **Who may publish** is a per-environment setting, `Catalogue:RequireSecondReviewer`. It is **off** for now, so a
  single admin can review and publish their own work. Turn it on once there is a second admin; the server then
  refuses `catalogue.second_reviewer_required` when the author tries to publish. The audit log (ADR 0012) records
  who did each step either way.
- **Edit conflicts:** every version response carries its PostgreSQL row version (`xmin`) as an `ETag`, and every
  change must send it back in `If-Match`. A missing header is `400 catalogue.if_match_required`; a stale one is
  `409 catalogue.version_changed`. Reorders send the full new order in one call. The admin UI puts the version from
  each response straight into its cache, and on a 409 reloads and tells the admin.
- Published outlines are read through `ICatalogueModule` (Contracts), ready for Enrolment in Stage 3.

## Consequences

- Learners will never see a half-edited course, and a change always arrives as a whole new version.
- Even a typo fix needs a new version and a review. That is accepted for now; a "minor fix" path can be added later
  if it becomes painful.
- Copying a version copies its rows, so storage grows with each version. Courses are small, so this is fine.
- Course details (title, summary, track) live on the course, not the version, and are not yet protected by
  `If-Match` (a known gap, listed in the Stage 2 notes).
