# Stage 2 notes: Catalogue

Completed 2026-12-09. Plan: [stage-2-plan.md](stage-2-plan.md) (approved 2026-12-08). Design: [hld.md](hld.md).

## In one paragraph

An admin signs in with a password and an authenticator code, builds a course in a track and gives it weeks and
lessons. They upload videos straight to the video host and watch them finish processing, then write readings with a
live preview. They check the course in a learner-view preview, send it for review and publish it as an immutable
version. All of this works locally with no Bunny account, because a fake video host takes the same path as Bunny,
and one Playwright test drives the whole journey. Published outlines are readable through Catalogue's contract, ready
for Enrolment in Stage 3.

## What was built

| Area | What |
| --- | --- |
| Staff | `Admin` and `Tutor` roles (one person may hold both); email invitations to set a password; first admin from `dotnet run -- seed-admin <email>` |
| Two-factor | Authenticator (TOTP) set-up with QR code and 10 recovery codes; second sign-in step; staff can reach nothing else until it's on; staff policies need the role and `amr=mfa` ([ADR 0011](adr/0011-two-factor-required-for-staff.md)) |
| Audit log | `audit_log` per module (identity, catalogue, media), written in the same save as the change, append-only by trigger ([ADR 0012](adr/0012-append-only-audit-log-per-module.md)) |
| Catalogue | Tracks (Kids, Teens, Adults as data), courses, versions, modules, lesson items (Video, Reading, Download; Quiz, Assignment, Speaking as placeholders), unlock rules; Draft → In review → Published → Retired; deep-copy new versions; review checklist; Markdown rendered and sanitised on publish; `ETag`/`If-Match` on every change ([ADR 0013](adr/0013-course-versions-and-review.md)) |
| Media | Video records; `IVideoHost` with Bunny and a local fake TUS server; signed upload tickets for direct browser uploads; webhook inbox with unique (provider, reference) and an idempotent, order-safe Hangfire processor; `VideoReady`/`VideoFailed` events ([ADR 0014](adr/0014-video-host-abstraction.md)) |
| Contracts | `ICatalogueModule` (published outlines and items), `IMediaModule` (video status, ready set) |
| Admin UI | Accept-invitation and two-factor set-up pages; course list; course page with versions; builder with drag and keyboard reordering across weeks; item editor with unlock-rule picker and Markdown write/preview; resumable video upload with progress and live status; learner-view preview; review panel (send, publish, send back with comment, retire) |
| Tests | Back end **364** (unit, architecture and integration on PostgreSQL 17). Front end **132** unit tests and **2** Playwright end-to-end tests (sign-up journey, course-authoring journey) |

## Decisions made along the way

1. **Audit log protection by trigger, not database grants** (a change from plan D3). The app connects as the
   database owner locally, so grants alone would protect nothing yet. Separate roles come with Stage 1b.
   ([ADR 0012](adr/0012-append-only-audit-log-per-module.md))
2. **Self-review is allowed for now** (`Catalogue:RequireSecondReviewer` off, plan D5). Turn it on when there is a
   second admin. ([ADR 0013](adr/0013-course-versions-and-review.md))
3. **Row version as the ETag.** PostgreSQL's `xmin` changes on every update of the version row, and every change
   to a module or item touches the version, so one token protects the whole outline.
4. **Moving with buttons crosses week boundaries.** "Move up" on the first item of a week moves it to the end of
   the week before, so keyboard users can reach every place dragging can (WCAG 2.5.7).
5. **The local video host is a real TUS server inside the API**, and finishes through the same webhook inbox as
   Bunny, so development and the end-to-end test exercise the production path.
6. **Upload chunks are 25 MB**, under Bunny's 30 MB limit and Cloudflare's 100 MB request cap.
7. **The antiforgery token goes only to our own origin.** Uploads to the local host need it; uploads to Bunny never
   get it.
8. **Development database connections turn off GSS encryption.** Npgsql's GSSAPI probe crashed the Alpine
   container now and then (exit 139, no logs).

### Bugs the tests found (all fixed)

- After the two-factor step the browser kept the antiforgery token issued before sign-in finished, so every staff
  write failed with "Your session has changed" until a reload (found by the course-authoring end-to-end test).
- The dev Docker image didn't copy the new Catalogue and Media projects, and staff seeded before Stage 2 had no
  two-factor key (found by running the app locally).

## Definition of done

- [x] An admin can sign in with two-factor, build, preview, review and publish a course (Playwright test)
- [x] Published versions can't be changed (integration tests)
- [x] Tutors and learners can't author (integration tests)
- [x] Edit conflicts are detected (`If-Match` tests, front-end cache tests)
- [x] Webhooks: bad signatures refused, duplicates and out-of-order events harmless (integration tests)
- [x] Audit log can't be updated or deleted (integration test)
- [x] Build with no warnings; all back-end, front-end and end-to-end tests pass
- [x] ADRs 0011–0014, README and these notes

## Known gaps and risks

| Gap | Why it matters | When |
| --- | --- | --- |
| Bunny webhook signature format is assumed (HMAC-SHA256 of the body, hex, `X-BunnyStream-Signature`) | Real webhooks could all be refused | Check against Bunny's docs with a real library before going live |
| Nothing stops `Media:Provider=Local` in Production | Uploads would go to the container's disk | Add a start-up check (Stage 1b or 3) |
| No sweep for webhook events whose job was lost | A video could stay "Encoding" forever | Add a recurring Hangfire job (Stage 3) |
| Course details (title, summary, track) have no `If-Match` | Two admins editing details at once: last save wins | Small fix, any time |
| No admin action to reset another staff member's two-factor | A staff member with no phone and no recovery codes needs a database fix | Stage 6 (staff admin) or sooner if needed |
| No staff screens (the API exists: list `GET /api/v1/staff`, invite `POST /api/v1/staff`, resend `POST /api/v1/staff/{id}/invitation`) | Inviting a tutor needs an API call (Scalar works) | Stage 6, or sooner if needed |
| End-to-end tests don't run in CI | Regressions in the full journey are found only locally | Stage 1b |
| Downloads take a pasted media ID | File upload to R2 isn't built | Stage 3 |
| Audit entries name users | Must be handled by export/delete jobs | Stage 6 |

## What Stage 3 (Learner experience) needs from this stage

- `ICatalogueModule.GetPublishedOutline(courseVersionId)` and `GetItem(itemId)` give Enrolment the outline,
  unlock rules, free-preview flags and suggested due days. Enrolment evaluates unlock rules (D6); Catalogue only
  stores and validates them.
- `CourseVersionPublished` (outbox) tells Enrolment a new version exists. Stage 3 decides how existing enrolments
  move between versions; publishing retires nothing.
- `IMediaModule` gives video status. Signed learner playback is a new `IVideoHost` method.
- Reading HTML is rendered and sanitised at publish (`bodyHtml`), so learner pages can show it as is.
