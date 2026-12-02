# 7. Children are Identity users who sign in with a username and PIN

Date: 2026-12-02

## Status

Accepted

## Context

Children need to sign in on their own to watch lessons and submit work, but many have no email address, and we want
to hold as little data about them as possible. Their guardian owns the account, gives consent and must be able to
reset their access. We could give children a separate, home-made login, but then we would have to rebuild password
hashing, lockout, security stamps and cookie handling ourselves.

## Decision

Every child learner is an ASP.NET Core Identity user:

- `kind = Child`, a username chosen by the guardian (3–30 characters of `a-z 0-9 . _ -`, never containing `@`, so it
  can never clash with an email-style username), and no email address.
- The PIN is the child's Identity password. A custom `IPasswordValidator` requires exactly 6 digits for child users,
  and rejects trivial PINs (all the same digit, straight runs such as `123456` or `987654`). Other users get the normal
  password policy.
- Children sign in at a separate endpoint (`POST /api/v1/auth/sign-in/child`). Email confirmation does not apply to them.
- Guardians reset a child's PIN (`PUT /api/v1/learners/{id}/pin`); children have no self-service reset.
- Lockout (5 failures → 15 minutes) and IP rate limiting apply as for everyone else. Child sessions last 8 hours.

## Consequences

- We reuse Identity's hashing, lockout and session invalidation instead of writing our own.
- A 6-digit PIN has a million combinations. Lockout limits a targeted attack to roughly 480 guesses a day, and the
  IP rate limit slows guessing across many accounts. This is accepted for v1 and revisited if abuse shows up.
- A sibling can lock a child out for 15 minutes by guessing wrong; accepted.
- When a child comes of age, they will need a way to move to their own email login (a later stage).
