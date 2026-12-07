# EnglishSchool — High-Level Design

Status: living document. Last updated 2026-12-07 (aligned with CLAUDE.md after Stage 1a).
Rules for building live in `/CLAUDE.md`; this document explains the design and the reasons behind it.
Decisions are recorded in `/docs/adr/`.

## 1. Purpose, scope and requirements

EnglishSchool is an online English school, run by a South African company, for anyone in the world who wants to
learn English: adults learning for themselves (school-leavers to retirees) and parents enrolling their children.
It sells subscriptions and delivers recorded lessons, notes, quizzes, speaking practice and tutor feedback.
It is also a production portfolio project, so clear design decisions and good tests matter as much as features.

### In scope for v1

- Public marketing site, free trial and paid enrolment
- Adult learner, guardian, child learner, tutor and admin roles
- Courses in tracks (Kids, Teens, Adults) on one CEFR scale, made of modules and lesson items
  (video, reading, quiz, assignment, speaking task, download)
- Signed video playback, resume, progress tracking and timestamped notes
- Auto-marked quizzes, tutor-marked assignments, audio speaking submissions, progress reports
- Card payments from any country through Paystack; Paddle (merchant of record) switched on later behind the same interface
- Email notifications, help centre, admin back office, public demo mode

### Out of scope for v1

- Live classes and video calls
- Native mobile apps (the web app is mobile-first and installable as a PWA)
- Local payment methods beyond cards (UPI, Alipay, M-Pesa) and servers inside mainland China (needs an ICP licence)
- AI tutor and automatic pronunciation scoring (later)

### Non-functional requirements

| Quality | Target for v1 | Why |
| --- | --- | --- |
| Availability | 99.5% monthly (about 3.6 hours down) | One region and one app instance is enough at this size |
| API latency | p95 under 300 ms from Johannesburg | Users far away add a few hundred ms per call, so pages make few API calls |
| Video start | Under 3 s on a 4G phone on most continents | Bunny's CDN serves video; the API only signs links. China is best effort |
| Scale | 2,000 registered learners, 300 at once | Planning assumption; launch expects far fewer |
| Data loss (RPO) | 15 minutes or less | Managed PostgreSQL with point-in-time restore |
| Recovery time (RTO) | 4 hours or less | Rebuild from infrastructure-as-code plus restore |
| Low bandwidth | Lesson page under 300 KB before video; adaptive video quality | Mobile data is expensive for many learners |
| Accessibility | WCAG 2.1 AA, larger-text setting | Older learners and children are core audiences |
| Privacy | POPIA, plus GDPR and other national laws for users there | Learners of every age, worldwide |
| Security | OWASP ASVS level 2 | Payments and children's data |

## 2. Open questions and proposed defaults

Work proceeds on the defaults until a decision replaces them.

| # | Question | Proposed default |
| --- | --- | --- |
| 1 | Curriculum and levels | CEFR A1–B2; tracks Kids, Teens, Adults (Business English later) |
| 2 | Billing period | Monthly and yearly plans per learner; no proration in v1 |
| 3 | Free trial | 14 days, no card, one per email |
| 4 | Pacing | Self-paced with suggested weekly deadlines |
| 5 | Interface languages | Simple English in v1, fully translatable, right-to-left ready |
| 6 | Grace period after a failed renewal | 7 days |
| 7 | Content at launch | Two complete levels per launched track |
| 8 | Tutor model and marking turnaround | 48-hour marking target, shown to learners and guardians |
| 9 | Refund and cancellation | Cancel any time, access until period end; seven-day cooling-off refund |
| 10 | Pricing | Three or four price tiers by country group, set in admin |
| 11 | Placement | 20-minute placement quiz for adults at sign-up |
| 12 | Paddle trigger | Switch on when a customer is in a country taxing foreign digital services from the first sale, or international sales make foreign tax real work. Confirm Paddle accepts a tutoring school first |
| 13 | India renewals | Provider e-mandate support; yearly prepay fallback |
| 14 | China | Best effort; self-host fonts and scripts; no Google dependency on core flows; email support |
| 15 | Sanctioned countries | Blocked at sign-up and checkout (`CountryRule.IsBlocked`) |
| 16 | Tax | SA VAT registration once turnover passes R2.3m in 12 months; foreign tax handled by Paddle once switched on; confirm with an accountant |
| 17 | Legal | Privacy policy, terms, safeguarding policy reviewed before launch; owner acts as POPIA Information Officer |

## 3. Actors and use cases

Every learner belongs to an account, and the account holder pays and gives consent. An adult's account holds one
learner (themselves); a guardian's account holds their children.

| Actor | Main things they do | Sees |
| --- | --- | --- |
| Adult learner | Signs up from any supported country, takes the placement quiz, pays, learns, manages their subscription | Own account only |
| Guardian | Signs up, gives consent, adds children, starts trials, pays, reads progress reports, resets child PINs | Own account and their children |
| Child learner | Watches lessons, takes quizzes, submits work and recordings, writes notes | Own enrolments only |
| Tutor | Marks assignments and speaking tasks, answers lesson questions | Learners in assigned groups |
| Admin | Builds courses, sets price tiers and country rules, manages users, refunds, moderation | Everything, with every action logged |
| Paystack | Takes card payments, runs subscriptions, sends webhooks | Payment data only |
| Paddle (later) | Sells as merchant of record outside SA, collects tax, sends webhooks | Payment data only |
| Bunny Stream | Stores, encodes and streams video | Video only |
| Email provider | Sends transactional email | Email address and message |

Core use cases, in priority order:

1. An adult signs up, confirms their email, accepts the privacy policy and takes the placement quiz.
2. A guardian signs up, gives consent for a child and adds the child as a learner.
3. An account holder starts a free trial for a learner on one course.
4. A learner opens a lesson, watches, resumes later and moves to the next item.
5. A learner takes a quiz and gets an instant mark.
6. The account holder subscribes at their country's price.
7. A renewal fails; the holder is emailed, gets a grace period, then access is paused.
8. A learner submits an assignment or a recording; a tutor marks it; learner (and guardian) are told.
9. A guardian reads a weekly progress report; an adult gets the same about themselves.
10. Admin builds and publishes a course version in a track.
11. An account holder exports or deletes their data.

## 4. Architecture overview

A modular monolith: one .NET API and one PostgreSQL database in Johannesburg. The API container also serves the
built Vue app, so the browser talks to a single origin. Video and files are served from global edges; heavy
traffic never touches the API.

```mermaid
flowchart TB
    U["Learners, guardians, staff<br/>browsers and phones worldwide"]
    subgraph CF["Cloudflare (global edge)"]
        WAF["DNS, WAF, rate limits,<br/>cache for hashed assets"]
        MKT["Marketing site<br/>(Astro on Pages, later)"]
    end
    subgraph AZ["Azure South Africa North"]
        API["API container (.NET 10)<br/>modular monolith + Vue build<br/>outbox worker + Hangfire"]
        PG[("PostgreSQL Flexible Server<br/>one schema per module")]
        KV["Key Vault"]
    end
    BUNNY["Bunny Stream<br/>video, signed links"]
    R2["Cloudflare R2<br/>files and audio, signed links"]
    PAY["Paystack (now)<br/>Paddle (later)"]
    MAIL["Email provider"]

    U --> WAF --> API
    U -. "streams video directly" .-> BUNNY
    U -. "downloads/uploads via signed URL" .-> R2
    API --> PG
    API --> KV
    API --> BUNNY
    API --> R2
    API --> MAIL
    API <--> PAY
```

Paystack (and later Paddle) call back into the API with signed webhooks; those webhooks are the only thing that
changes a payment's status.

## 5. Modules and boundaries

One deployable split into 11 modules, each owning its own schema. Inside a module, code is organised by feature
(vertical slice).

| Module | Owns | Others may ask | Publishes |
| --- | --- | --- | --- |
| Identity | Users, accounts, learners, roles, consents, country rules | Who is this user? Does this learner belong to this account? | AccountRegistered, LearnerAdded, ConsentGiven |
| Catalogue | Tracks, courses, course versions, modules, lesson items, unlock rules | Course outline; an item | CourseVersionPublished |
| Enrolment | Enrolments, trials, access windows | May this learner open this item now? | TrialStarted, EnrolmentActivated, AccessPaused |
| Billing | Plans, country price tiers, customers, subscriptions, invoices, payment events | Start checkout; cancel | PaymentSucceeded, PaymentFailed, SubscriptionCancelled |
| Learning | Item progress, resume position, notes, lesson Q&A | Progress for a learner | ItemCompleted, CourseCompleted |
| Assessment | Quizzes, questions, attempts, submissions, marks, feedback | Marks for a learner | QuizMarked, SubmissionMarked |
| Speaking | Audio submissions, tutor feedback | Speaking history for a learner | SpeakingSubmitted, SpeakingReviewed |
| Media | Video and file records, Bunny and R2 IDs, encoding status | Signed playback, download or upload link | VideoReady |
| Notifications | Templates, outgoing email log, preferences | Send this template to this user | — |
| Support | Help articles, tickets, moderation reports | — | ReportFiled |
| Reporting | Read-only views built from events | Weekly report; dashboards | — |

Rules that keep the boundaries honest:

- A module never reads another module's tables; it calls the other module's Contracts or listens to its events.
- Cross-module references are plain IDs; foreign keys exist only inside a module.
- Events are written to the module's outbox in the same transaction as the change, then delivered by a
  background worker that polls every 2 seconds and is woken immediately after a save. Handlers run outside any
  transaction, so delivery is at least once per handler and handlers must be idempotent (ADR 0006).
- Enrolment alone answers "may this learner see this?". Billing, trials and admin overrides feed into it.
- Architecture tests in CI fail the build if a module references another module's internals.

If one module ever needs to scale alone (most likely Media or Reporting), it can be lifted out along these lines.

## 6. Data model

```mermaid
erDiagram
    ACCOUNT ||--o{ LEARNER : holds
    ACCOUNT ||--o{ CONSENT_RECORD : records
    LEARNER |o--o{ CONSENT_RECORD : "is about"
    COUNTRY_RULE ||--o{ ACCOUNT : "applies to"
    COURSE ||--|{ COURSE_VERSION : has
    COURSE_VERSION ||--|{ MODULE : contains
    MODULE ||--|{ LESSON_ITEM : contains
    SUBSCRIPTION ||--o{ PAYMENT_EVENT : records

    ACCOUNT {
        uuid id
        uuid holder_user_id
        string type "Adult | Guardian"
        string country_code
        string preferred_language
    }
    LEARNER {
        uuid id
        uuid account_id
        uuid user_id "unique"
        string display_name "PII"
        int birth_year "minor status is computed, never stored"
        string sign_in_type "OwnLogin | ChildPin"
    }
    CONSENT_RECORD {
        uuid id
        uuid account_id
        uuid learner_id "null for the holder's own consent"
        uuid given_by_user_id
        string consent_type "PrivacyPolicy | GuardianConsentForChild"
        string policy_version
        timestamptz given_at
        inet ip_address "PII"
    }
    COUNTRY_RULE {
        string country_code
        int adult_age "default 18"
        bool is_blocked
    }
    COURSE { uuid id string track string cefr_level }
    COURSE_VERSION { uuid id uuid course_id int version string status }
    MODULE { uuid id uuid course_version_id int week int sort_order }
    LESSON_ITEM {
        uuid id
        string type
        int sort_order
        bool is_graded
        bool is_free_preview
        int due_offset_days
        jsonb unlock_rule
        uuid media_id
    }
    ENROLMENT {
        uuid id
        uuid learner_id
        uuid course_version_id
        string status
        timestamptz trial_ends_at
        timestamptz access_until
    }
    SUBSCRIPTION {
        uuid id
        uuid account_id
        uuid enrolment_id
        string provider
        string external_id
        string status
        timestamptz current_period_end
    }
    PAYMENT_EVENT {
        uuid id
        string provider
        string reference "unique with provider"
        string event_type
        jsonb payload
        timestamptz processed_at
    }
    ITEM_PROGRESS {
        uuid learner_id
        uuid lesson_item_id
        string status
        int last_position_seconds
        int score
        timestamptz completed_at
    }
```

Relationships drawn are foreign keys inside one module. `ENROLMENT`, `ITEM_PROGRESS`, notes, attempts and speaking
submissions hold other modules' IDs only.

Rules for every table:

- Primary keys are UUID v7. Timestamps are UTC (`timestamptz`).
- Money is whole minor units plus an ISO 4217 currency code.
- Item progress is unique on learner + item, so saving progress is an upsert.
- Payment events are unique on provider + reference, which makes webhooks safe to repeat.
- PII properties carry `[PersonalData]` so export and delete jobs find them.

### Identity rules

- Children are Identity users with a username (no email) and a 6-digit PIN as their password; a custom validator
  applies the PIN rule to child users only and rejects trivial PINs.
- Adult age is per country (`CountryRule.AdultAge`, default 18). With only a birth year stored, the youngest possible
  age is used: `currentYear - birthYear - 1`.
- Lockout: 5 failures → 15 minutes. Rate limits by IP on sign-in, registration and PIN endpoints.

## 7. Key flows

### Enrolment states

```mermaid
stateDiagram-v2
    [*] --> Trial
    Trial --> Active: subscribes and pays
    Trial --> Ended: trial ends unpaid
    Active --> PastDue: renewal fails
    PastDue --> Active: retry or new card succeeds
    PastDue --> Paused: grace ends (7 days)
    Paused --> Active: holder pays
    Active --> Cancelling: holder cancels
    Cancelling --> Ended: period ends
```

Only a verified payment webhook or a scheduled timer moves an enrolment between states.

### Subscribe and pay

1. The holder picks a plan. The API prices it for their country tier and starts a provider checkout with its own reference.
2. The browser goes to the provider's hosted checkout; the customer pays (3-D Secure if the bank asks).
3. The provider redirects back. The page shows "confirming your payment" and polls status. It grants nothing.
4. The provider sends a webhook. The API verifies the signature, stores the event under its unique reference, returns 200.
5. A background job processes the event: subscription, invoice and enrolment change in one transaction.
6. The outbox sends a receipt email and updates dashboards.

### Watch a lesson

1. The API asks Enrolment whether access is allowed, then returns the lesson with a signed Bunny link valid for a few hours.
2. The player resumes at the saved position and saves position every 15 seconds and on tab close.
3. At 90% watched the item is complete, an event is published, and the next item unlocks if its rule allows.

### Speaking task

1. The learner records in the browser; the API returns a short-lived signed R2 upload URL.
2. The browser uploads directly to R2, then confirms. The submission joins the tutor's queue.
3. The tutor replies with text or a voice note; learner and guardian are notified.

### Weekly report

Sunday evening in the holder's time zone, a job builds each learner's report from Reporting's read models and emails a summary.

## 8. Security, identity and privacy

- Cookie sessions only; no tokens in the browser. One origin, `SameSite=Lax`, antiforgery on every write, no CORS.
- Two-factor (TOTP) optional for holders, required for tutors and admins (built in Stage 2, before admin authoring).
- Policy-based authorisation; every query on account data filtered by account ID; a test proves one account cannot read another's data.
- Video links signed by Bunny (hours); files and audio via signed R2 URLs (minutes).
- Hosted checkouts keep card data off the platform (PCI SAQ A). Webhook signatures: HMAC-SHA512 (Paystack), HMAC-SHA256 (Paddle).
- Secrets in Key Vault, read through managed identity; never in Git.
- Consent recorded per learner (who, when, policy version, IP); a new policy version asks again.
- Minimal data on children: first name, birth year, level. No photos; no surnames shown to tutors.
- Self-service data export and account deletion; invoices kept five years, anonymised.
- All personal data stored in South Africa; the privacy policy covers cross-border transfer.
- Safeguarding: no private messaging between tutors and children; all messages logged and visible to guardians; report button; tutor checks; written policy.
- Append-only audit log of admin actions and staff access to children's data.

## 9. Infrastructure and deployment

| Part | Runs on | Notes |
| --- | --- | --- |
| Web app + API + jobs | Azure App Service for Linux, one container | Chiselled `-extra` runtime image (ICU, tzdata) |
| Database | Azure Database for PostgreSQL Flexible Server | Point-in-time restore |
| Marketing site (later) | Cloudflare Pages (Astro) | Static, SEO |
| Video | Bunny Stream | Encoding, adaptive streaming, signed links |
| Files and audio | Cloudflare R2 | No egress fees |
| Secrets | Azure Key Vault | Managed identity |
| Email | Resend or Brevo; Mailpit locally | SPF, DKIM, DMARC on a sending subdomain |
| DNS, WAF, caching | Cloudflare | Proxies the whole app hostname to App Service |

Environments: local (Docker Compose: PostgreSQL, Mailpit, API), staging (production-like, test payment keys),
production (tagged release, manual approval).

Pipeline: build and unit/architecture tests → integration tests on real PostgreSQL → front-end lint, test, build →
end-to-end → image and migration bundles → deploy to staging → smoke test → approved deploy to production.
Database changes follow expand → migrate → contract. Infrastructure is Bicep.

## 10. Reliability, observability and recovery

The worst failure is a customer charged without access, or the reverse, so reliability starts with payments.

- Idempotency keys on every webhook and outgoing payment call.
- Nightly reconciliation of provider transactions against local subscriptions; mismatches flagged to admin.
- Jobs retry with back-off, then go to a dead-letter list visible in admin.
- Timeouts and circuit breakers on outside calls (`Microsoft.Extensions.Http.Resilience`).
- Liveness and readiness endpoints; readiness covers the database.
- Serilog structured logs, OpenTelemetry traces and metrics (errors are found through these; no separate error tracker).
- Uptime checks and a public status page. Alerts: API down, error rate > 2% for 5 minutes, webhook signature
  failures, reconciliation mismatch, backup failure.
- Point-in-time restore plus a nightly `pg_dump` copied to R2; quarterly restore drills.

## 11. Capacity and cost

At launch (a handful of learners) the platform costs roughly $50 a month before video. At 2,000 learners, the app
server and database stay small; video delivery is the cost that grows. Levers: Bunny's network tier, a 480p
default on mobile data, no autoplay on mobile. Payment fees: Paystack about 2.9–3.1% + R1; Paddle 5% + $0.50.

## 12. Risks

| Risk | Likelihood | Impact | Mitigation |
| --- | --- | --- | --- |
| Foreign cards decline, or renewals fail (India e-mandates) | Medium | High | Test cards from several countries in Stage 4; yearly prepay fallback; Paddle on trigger |
| Not enough recorded lessons at launch | High | High | Launch with two complete levels; "coming soon" modules |
| Video cost grows faster than revenue | Medium | Medium | Volume network, 480p mobile default, cost alert |
| Charged but no access | Low | High | Webhook-driven access, idempotency, reconciliation |
| Lesson videos shared outside | Medium | Medium | Signed expiring links; watermark later |
| Paddle declines a tutoring school | Medium | Medium | Stay on Paystack; accountant handles foreign tax |
| Child safety incident | Low | Very high | Safeguarding rules, logging, tutor checks, moderation |
| One-person team | High | Medium | This document, ADRs, runbooks |

## 13. Build stages

1. Foundation — 1a: repo, back end, Identity, Vue app, tests, basic CI. 1b: CI hardening, production image, Bicep, deploy workflow.
2. Catalogue — tracks, courses, versions, authoring, review-before-publish, Bunny upload.
3. Learner experience — enrolment, trials, playback, progress, notes, downloads, placement quiz.
4. Payments — Paystack checkout, webhooks, subscriptions, invoices, grace period, reconciliation.
5. Assessment and speaking — quizzes, assignments, audio submissions, tutor marking, reports, safeguarding tools.
6. Polish — reminders, certificates, help centre, demo mode, dashboards, status page.
