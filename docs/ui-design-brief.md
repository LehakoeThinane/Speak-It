# UI/UX design brief — Stage 0 (approved 2026-12-08)

Defaults accepted for the open questions (section 6):
- Simple wordmark, no logo.
- `EnglishSchool` placeholder name kept.
- Dark mode shows only on `/design-system` until the pages are checked.
- Original SVG illustrations.
- No WhatsApp button for now.
- UI-1 is done before finishing Stage 1b.

Scope: the visual identity, design system and screen designs for the EnglishSchool web app (`frontend/web`).
This adapts the UI brief to the product in `CLAUDE.md`, as you decided:

- **Product:** an English school for anyone in the world (CEFR A1–B2, Kids/Teens/Adults tracks). Prices are set per country tier, not fixed in ZAR.
- **Data:** real API only, no mocks. Screens are built when their back-end stage ships.
- **Conventions:**
  - WCAG 2.2 AA (stricter than CLAUDE.md's 2.1, so CLAUDE.md will be raised to match).
  - All strings go through vue-i18n, and layouts use logical CSS so right-to-left works later.
  - `DESIGN_DECISIONS.md` is the portfolio log and points to ADRs.

## 1. How the UI work fits the build stages

| UI stage | Builds | Ships with |
| --- | --- | --- |
| **UI-1 Design system** | Tokens, themes, all components, `/design-system` route; restyle the existing Stage 1a pages (sign-in, register, child sign-in, PIN, account) | **Stage 1c, now** (before Catalogue) |
| UI-2 Admin authoring | Course builder, lesson upload, user list | Stage 2 Catalogue |
| UI-3 Learner experience | Learner dashboard, course overview, lesson player, notes, grades shell | Stage 3 |
| UI-4 Billing | Plans, checkout, return-from-payment states, billing page | Stage 4 Payments |
| UI-5 Assessment and speaking | Quiz/assignment flow, audio recording, tutor marking, parent reports | Stage 5 |
| UI-6 Public site | Landing, pricing, curriculum, FAQ, cookie banner, SEO, Lighthouse | Stage 6 (static pages could move earlier, since they need no API) |

Each UI stage stops for your review. Each one is checked with lint, type-check, unit tests, build and
end-to-end tests, and at 360, 768, 1024 and 1440 px.

## 2. Information architecture

**Public:** Home · Courses (Kids / Teens / Adults, CEFR levels) · Pricing (shown for the visitor's country) · FAQ · Sign in · Start free trial

**Adult learner** (holder and learner in one): Home (continue, this week, deadlines) · My courses → Course → Lesson · Speaking · Grades · Account (profile, billing, privacy, preferences)

**Child / teen learner** (username + PIN, no billing or account settings): Home · My courses → Course → Lesson · Speaking · My grades

**Guardian** (parent account): Family (child cards) · Child → progress report / grades / messages log · Add child · Billing · Account and privacy (consents, data export, delete)

**Tutor:** Marking queue · Learners (filters) · Marking screen · Lesson Q&A inbox

**Admin:** Courses → course builder · Users · Payments overview · Country rules

## 3. Primary flows

1. **Trial sign-up (adult):**
   1. Start free trial.
   2. Enter country, birth year, email and password. If the birth year shows a minor, they are steered to a guardian account.
   3. Confirm the email.
   4. Choose a track and level.
   5. The first lesson opens.
2. **Parent enrols a child:**
   1. Guardian sign-up and email confirmation.
   2. Add a child: name, birth year, username, PIN.
   3. Give consent in a plain-language step.
   4. Choose a track and level.
   5. The child appears on the Family screen with their sign-in details shown once.
3. **Student resumes a lesson:**
   1. Sign in (child tab or email).
   2. Home shows the "Continue" card.
   3. The player opens at the saved position.
4. **Student completes a graded quiz:**
   1. Open the quiz from the lesson list.
   2. Answer questions with a progress indicator; answers save automatically.
   3. Review the answers.
   4. Confirm the submit.
   5. A results page shows feedback for each question.
5. **Parent checks progress:**
   1. Family screen.
   2. Child card.
   3. Report (week or term), with tutor comments; it can be printed.
6. **Parent pays or updates a card:**
   1. Billing.
   2. Choose a plan.
   3. Summary in the local currency.
   4. Redirect to the hosted payment page.
   5. Return to a screen for success, pending, failed or cancelled. Access only changes when the payment webhook arrives, so "pending" is a normal state.
7. **Tutor marks an assignment:**
   1. Queue.
   2. Submission on one side, rubric and feedback on the other; audio playback for speaking work.
   3. Return the marked work.
   4. Next item.
8. **Admin uploads a lesson:**
   1. Course builder.
   2. Add an item and pick its type.
   3. Upload the video to Bunny with a progress bar.
   4. Set the free-preview flag and the due offset.
   5. Publish the course version.

## 4. Design tokens (proposal)

**Identity:** "bright, friendly, many colours", in an accessible palette of our own (approved: option A).
It was inspired by the energy of a reference site, but the hues, proportions and layout are deliberately
different. Corners are rounded but not bubbly. Kids get warmer illustrations and slightly larger touch targets,
not a different system. A four-colour stripe in the track colours is a recurring brand motif (header edge,
hero, certificates).

| Token | Light | Dark | Use |
| --- | --- | --- | --- |
| `--color-primary` | deep teal `#0e7490` (5.4:1 with white) | `#67e8f9` | buttons, links, focus ring |
| `--color-accent` | berry `#be185d` (6.0:1 with white) | `#f9a8d4` | main call to action, highlights |
| `--color-warm` | amber `#b45309` for text (5.0:1); `#f59e0b` for fills only | `#fcd34d` | progress, streaks, trial badge |
| `--color-success` | green `#15803d` (5.0:1) | `#86efac` | completed, success |
| `--color-danger` / `info` | `#b91c1c` / `#0369a1` | `#fca5a5` / `#7dd3fc` | errors / info (always with an icon or text, never colour alone) |
| `--color-bg` / `surface` | warm off-white `#fafaf9` / `#ffffff` | `#0f172a` / `#1e293b` | page / cards |
| `--color-header` | slate `#334155` (10:1 with white) | `#0b1220` | app header, footer |
| `--color-text` / `muted` | `#1c1917` / `#57534e` | `#f1f5f9` / `#94a3b8` | body / secondary |
| Track colours | Kids = amber, Teens = berry, Adults = teal | lighter tints | small badges and stripes only |

- **Contrast:** every text pairing is checked to 4.5:1 or better, and non-text elements to 3:1. A token test checks this.
- **Type:** the system font stack (no web-font download on mobile data). The scale is 14 / 16 (base) / 18 / 20 / 24 / 30 / 36, line height 1.5 for body, 1.2 for headings. The larger-text setting scales the root size to 112.5%.
- **Spacing:** 4-px grid (Tailwind default). Touch targets are at least 44 px.
- **Radii:** sm 6, md 10, lg 16, full.
- **Shadows:** two levels only (card, overlay). In dark mode, borders replace shadows.
- **Motion:** 150 ms ease-out. Under `prefers-reduced-motion`, motion is turned off.
- **Implementation:** CSS variables in `@theme` (Tailwind v4), with a `.dark` class on `<html>`. The theme follows the system setting with a manual override, stored in the existing preferences store.

## 5. Folder structure and components

```
src/
  design/            tokens.css, themes (light/dark), DesignSystemPage.vue (dev and staging only)
  components/ui/     Button, IconButton, Input, Select, Checkbox, Radio, Textarea, Badge, Card, Tabs,
                     Dialog (modal + drawer), Toast (+ useToast), Tooltip, ProgressBar, ProgressRing,
                     Avatar, Skeleton, EmptyState, ErrorState, Breadcrumbs, Pagination, DataTable, Icon
  components/layout/ AppShell, PublicShell, SideNav, BottomNav (mobile), PageHeader
  features/<area>/   pages, components and composables per area (auth, learning, family, billing, tutor, admin)
  composables/       useForm (existing), useTheme, useMediaQuery, useHotkeys
```

- Icons: hand-picked inline SVGs in one `Icon` component, not an icon library.
- Dialogs: built on the native `<dialog>` element, so no extra library is needed.
- The existing `FormField`, `FormAlert` and `SubmitButton` components are folded into the new set.
- **No new dependencies are planned for UI-1.** Later stages may need drag-and-drop for the course builder; native HTML5 drag-and-drop plus keyboard buttons to move items up and down is the default, and I'll ask before adding anything.
- Tests: Vitest unit tests for every component (states, keyboard, labels); a Playwright check of `/design-system` in both themes.

## 6. Open questions

1. ~~Colours~~: decided, inspired palette (option A), see section 4. Still open: is there a logo, or should I make a simple wordmark?
2. **Product name:** keep the `EnglishSchool` placeholder in the UI for now?
3. **Dark mode:** should it ship to users in UI-1, or only appear on `/design-system` until the pages are checked?
4. **Illustrations:** OK to use simple original SVG illustrations I draw, with no stock packs?
5. **WhatsApp chat button** (from the brief, for the public site): keep it? It needs a business number and goes outside the "no country is special" rule only if it is shown everywhere.
6. **Stage 1b:** pause 1b (local-first CI hardening) and do UI-1 first, or finish 1b first?
