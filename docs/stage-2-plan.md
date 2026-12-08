# Stage 2 plan — Catalogue

Status: **approved 2026-12-08** (D1–D9, P1–P3; one user may hold both Admin and Tutor). Work goes on `dev`, one commit per step; the owner merges into `main`.

Goal: an admin can sign in with two-factor, build a course in a track (modules, lesson items, video), preview it,
send it through review and publish an immutable version. Published outlines are readable through Catalogue's
contract, ready for Enrolment in Stage 3. No learner-facing course pages yet (those are Stage 3 / UI-3).

## 1. Scope

| In | Out (later stage) |
| --- | --- |
| Staff roles (Admin, Tutor), staff invitations, TOTP two-factor required for staff | Tutor features (Stage 5) |
| Append-only audit log of admin actions | Audit viewer screens (Stage 6) |
| Catalogue module: tracks, courses, versions, modules, lesson items, unlock rules | Enrolment and "may open" checks (Stage 3) |
| Version workflow: Draft → In review → Published → Retired; published versions immutable | Learner course pages, player (Stage 3) |
| Item types: Video, Reading, Download, plus Quiz / Assignment / Speaking as placeholders | Quiz and assignment content (Stage 5) |
| Media module: video records, direct upload to Bunny, encoding status by webhook | Signed playback for learners (Stage 3); R2 files (Stage 3) |
| Admin UI (UI-2): course list, course builder with reorder, item editor, upload with progress, preview, review | Price tiers and country admin (Stage 4) |

## 2. Decisions (please confirm)

**D1. Roles and staff accounts.** Add `Admin` and `Tutor` roles. Staff are invited by an admin (email link to
set a password, then set up two-factor); the first admin comes from a one-off CLI command
(`dotnet run -- seed-admin <email>`), never from code or config. Staff have no account/learner records.

**D2. Two-factor for staff (hld: "required for tutors and admins, built in Stage 2").** ASP.NET Core Identity's
built-in authenticator (TOTP) with 10 single-use recovery codes. A staff user who hasn't set it up can only
reach the set-up page. Optional for account holders later. Setting up needs a QR code: see **P2** below.

**D3. Audit log.** Each module that has admin actions writes to its own `audit_log` table (who, what, target id,
when, small JSON diff), in the same transaction as the change. Append-only: no update/delete paths, and the
database role used by the app gets `INSERT, SELECT` only on those tables. A shared helper lives in SharedKernel.

**D4. Versions.** A course has many versions. Only a **Draft** can be edited. "Submit for review" freezes it
(**In review**); a reviewer can **Publish** or **Return** it with a comment. Publishing makes it immutable,
writes `CourseVersionPublished` to the outbox, and retires nothing automatically (Stage 3 decides how existing
enrolments move). "New version" deep-copies the latest published version into a new draft.

**D5. Who may publish (four-eyes).** hld says "review-before-publish". With one owner today, strict four-eyes
(author ≠ reviewer) would block publishing. Proposal: a per-environment setting
`Catalogue:RequireSecondReviewer` — **off** now, so an admin may review their own version after a checklist
screen; switch it on once there is a second admin. The audit log records who did each step either way.

**D6. Unlock rules** (stored as JSON on the item, validated by type): `Always`, `AfterPrevious` (previous item
completed), `AfterDays` (n days after enrolment). Catalogue only stores and validates them; Enrolment (Stage 3)
evaluates them. Free-preview items ignore unlock rules.

**D7. Reading content** is Markdown, stored as text, rendered to safe HTML **on the server** when published
(so learners never receive raw Markdown or unsanitised HTML). See **P1**.

**D8. Video hosting behind `IVideoHost`.** Bunny Stream in real environments; a **local fake** in development
and tests (stores the uploaded file on disk, marks it ready after a short delay, fires the same "ready" path),
so Stage 2 costs nothing to build and run. The browser uploads **directly to Bunny** with the TUS resumable
protocol using a short-lived signature from our API (the API never streams video). Bunny's encoding webhook
follows the CLAUDE.md webhook rule: verify → store under unique (provider, reference) → 200 → process in a job.

**D9. Reorder.** Drag and drop with native HTML5 drag events plus "Move up / Move down" buttons for keyboard
and screen-reader users (WCAG 2.5.7 dragging movements). The API takes the full new order in one call, with an
optimistic concurrency token so two admins can't silently overwrite each other.

## 3. Packages to approve

| ID | Package | Why | Alternative |
| --- | --- | --- | --- |
| P1 | **Markdig** (NuGet, BSD-2) + **HtmlSanitizer** (NuGet, MIT) | Markdown → HTML on publish, then sanitise | Plain text only for readings (no headings, lists, links) |
| P2 | **qrcode** (npm, MIT, ~15 kB gz, admin chunk only) | Render the TOTP set-up QR code in the browser | Show only the text key to type into the app (works, but clumsy) |
| P3 | **tus-js-client** (npm, MIT, ~20 kB gz, admin chunk only) | Resumable direct upload to Bunny, with progress | Hand-written TUS client (fragile) or simple PUT (not resumable, bad on weak connections) |

No other new dependencies. Bunny calls use `HttpClient` + `Microsoft.Extensions.Http.Resilience` (already allowed).

## 4. Data (schemas `catalogue`, `media`)

- `catalogue.tracks` (seeded: Kids, Teens, Adults; data, not an enum, so Business English can be added later)
- `catalogue.courses` (id, track_id, cefr_level, slug, title) — title/descriptions in the course's language
- `catalogue.course_versions` (id, course_id, version, status, submitted_by, reviewed_by, published_at, row_version)
- `catalogue.modules` (id, course_version_id, week, sort_order, title)
- `catalogue.lesson_items` (id, module_id, type, sort_order, title, is_graded, is_free_preview, estimated_minutes,
  due_offset_days, unlock_rule jsonb, media_id (plain id → Media), body_markdown, body_html)
- `catalogue.audit_log`, `catalogue.outbox_messages`
- `media.videos` (id, provider, provider_video_id, status Uploading/Encoding/Ready/Failed, duration_seconds, created_by)
- `media.webhook_events` (provider, reference unique, payload, processed_at), `media.audit_log`, `media.outbox_messages`
- Identity: roles Admin/Tutor, `identity.staff_invitations`, `identity.audit_log`

Contracts: `ICatalogueModule.GetPublishedOutline(courseVersionId)`, `GetItem(itemId)`; `IMediaModule`
(create upload, get status). Events: `CourseVersionPublished`, `VideoReady`.

## 5. Steps (each: build, tests, report, commit)

1. **Staff roles and invitations** — roles, invite + accept flow, `seed-admin` command, audit log helper (D1, D3). Integration tests incl. "learner can't reach staff endpoints".
2. **Two-factor for staff** — set-up (QR + recovery codes), sign-in second step, "must set up" gate, lockout on TOTP too (D2). Front-end pages.
3. **Catalogue domain and database** — entities, version state machine, unlock-rule validation, migrations. Unit tests for every transition and rule.
4. **Catalogue authoring API** — courses, versions, modules, items, reorder with concurrency, submit/return/publish, new version, Markdown rendering, outbox event. Integration tests incl. "published version can't be edited", "tutor can't author", repeats.
5. **Media module** — `IVideoHost`, local fake, Bunny implementation (TUS signature, webhook with signature check, idempotent processing, `VideoReady` → item shows ready). Tests for bad signatures and duplicate webhooks.
6. **Admin UI: course list and builder** (UI-2) — admin shell and nav, course list (DataTable), builder with drag + keyboard reorder, item editor, unlock rule picker, Markdown preview.
7. **Admin UI: upload, preview, review, publish** — upload with progress/resume, encoding status, learner-view preview, review checklist and publish flow; Playwright test of the whole path with the fake video host.
8. **Docs** — ADRs (staff 2FA, audit log, versioning/review, video host abstraction), README, stage notes, CLAUDE.md stage marker.

## 6. Risks

- **Bunny account:** real uploads need a Bunny Stream library (pay-as-you-go, about US$1 minimum per month). Not
  needed to build or test Stage 2 thanks to the fake; needed only for a real end-to-end check. I won't create
  one.
- **TOTP clock drift** on users' phones: Identity allows a small time window; recovery codes cover lost phones.
- **Large builder page:** split into small components and lazy-loaded admin routes, so learners never download admin code.

## 7. Questions

1. Approve **D1–D9**, especially **D5** (self-review allowed until a second admin exists)?
2. Approve packages **P1, P2, P3** (or choose the alternatives)?
3. Should admin and tutor be able to be the same person (one user with both roles)? Default: yes.
