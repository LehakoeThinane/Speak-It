# 15. One platform: self-paced school, live lessons and a teacher marketplace

Date: 2026-12-09

## Status

Accepted (direction). The defaults marked *default* below stand until the owner decides otherwise; they are also
listed in `docs/hld.md` §2.

## Context

The platform was designed as a self-paced online school: recorded lessons, readings, quizzes, speaking practice and
tutor feedback, paid for by learner subscriptions. Stages 1–2 and most of Stage 3 are built on that design.

The owner wants the product to serve the global English-learning market more widely, in the spirit of an all-in-one
ESL platform:

- learners worldwide, including adults who start with **no English at all**;
- **live lessons** (one-to-one and small groups) as well as self-paced study;
- **teachers**, many of them in South Africa, who teach through the platform: as our tutors, with their own students,
  or by selling lessons to learners who find them on the platform;
- three ways to earn: **learner subscriptions**, **teacher subscriptions** and **commission on booked lessons**.

## Decision

1. **Keep the school and grow it into a platform.** The self-paced school stays the core and ships first. Live
   lessons and the marketplace are built on top of the same accounts, catalogue, enrolment and billing, as new
   modules in the same modular monolith. Nothing already built is thrown away.
2. **Three revenue streams, one Billing module:**
   - *learner subscriptions* (already planned): per learner, per country price tier; live lessons can be a higher
     tier or a paid add-on;
   - *teacher subscriptions*: teachers pay monthly for the curriculum, presenter mode and lesson tools, and may teach
     their own students (who pay the teacher outside the platform);
   - *marketplace commission*: learners book and pay a teacher through the platform; we keep a commission
     (*default* 20%) and pay the rest out to the teacher.
3. **We do not build video calling.** Live lessons run in an existing meeting tool. *Default:* the teacher adds their
   own Zoom, Google Meet or Jitsi link per lesson; a provider integration (created links, attendance) comes later
   behind an `IMeetingProvider` interface. Recorded lessons stay on Bunny Stream (ADR 0014).
4. **New modules** (names may change in their stage plans):
   - **Teaching**: teacher profiles, applications and vetting, qualifications, availability, ratings;
   - **Sessions**: live lesson bookings, time-zone-aware scheduling, meeting links, attendance, rescheduling and
     cancellation, post-lesson summaries;
   - **Billing** grows: teacher plans, booking payments, commission, a payout ledger and payouts.
5. **Payouts follow the payment rule.** Money moves only on verified provider webhooks, never on a browser call.
   Teacher earnings are a ledger in integer minor units; a payout is a provider transfer confirmed by webhook.
   *Default:* Paystack split payments / transfers for teachers with South African bank accounts first (it is
   already behind `IPaymentGateway`, ADR 0009); other countries later (Wise or Payoneer), decided in that stage.
6. **Safeguarding comes first for live lessons.** *Defaults until a safeguarding review decides otherwise:*
   - live lessons with **children** are taught only by vetted platform tutors, never by marketplace teachers;
   - the marketplace is **adult learners only** at first;
   - every live lesson is booked, scheduled and messaged **inside the platform**; messages between teachers and
     learners are logged, and for children visible to the guardian (the existing rule);
   - teachers, like staff, must use two-factor sign-in and pass vetting (identity, qualification such as TEFL/CELTA,
     interview) before they can teach or appear in search.
7. **Help for zero-English learners** is a product requirement, not a nice-to-have: beginner courses with key words
   translated, a translated interface (first languages to be chosen), and tap-a-word translation. Tap-to-translate
   would send the selected word or sentence to an outside service (DeepL or Google): a new dependency and a privacy
   decision, approved in its own stage.
8. **Build order:** finish the school (Stages 3–5), then live lessons with our own tutors (6), then teacher accounts
   and teacher subscriptions (7), then the marketplace (8), then polish (9). Each stage starts with its own plan.

## Consequences

- No rework of Stages 1–3. Enrolment remains the only place that answers "may this learner open this item?";
  Sessions will answer "may this learner join this live lesson?" in the same way, fed by Billing.
- The marketplace makes us an intermediary for other people's money. Before Stage 8 an accountant and a lawyer must
  confirm: our role (agent vs. seller), VAT on commission, teachers' tax status, KYC for payouts, terms of service,
  refunds and disputes.
- New risks: teacher quality and no-shows, off-platform poaching, child safety in live lessons, payout fraud,
  time-zone mistakes. Each is listed in `docs/hld.md` §12 with its mitigation.
- Load-shedding resilience (session recovery, low-bandwidth lesson pages) becomes a requirement for teachers as well
  as learners.
- Supersedes the hld v1 exclusion "Live classes and video calls"; the CLAUDE.md product description and build stages
  are updated to match.
