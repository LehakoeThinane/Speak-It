# 10. Authentication endpoints reveal nothing about accounts

Date: 2026-12-07

## Status

Accepted

## Context

The platform holds children's data and targets OWASP ASVS level 2. Endpoints that answer differently depending on
whether an account exists let an attacker build a list of registered emails (useful for phishing and password
spraying) or child usernames. Stage 1a added registration, confirmation, sign-in, password reset and learner
endpoints, and each one had to decide what to say when something doesn't match.

## Decision

- **Registration** returns the same `202 Accepted` for a new and an existing email. For an existing email nothing is
  created; instead the owner gets an "you already have an account" email (outbox event `ExistingAccountSignUpAttempted`).
- **Resend confirmation** and **forgot password** always return `202`. Only a matching, eligible user gets an email.
- **Confirm email** and **reset password** give one error for an unknown user, a tampered token and an expired token.
  Reset links carry the user ID, not the email address, so addresses don't end up in URLs or browser history.
- **Sign-in** returns the same `401 identity.invalid_credentials` for an unknown email, a wrong password, a malformed
  value, and a child or a holder using the other's sign-in path. "Email not confirmed" (`403`) is shown only after
  the correct password. Lockout (`423`) applies after 5 failures, so it reveals nothing that the password didn't.
- **Learner endpoints** return the same `404` for another account's learner as for one that doesn't exist.
- **Passwords** need at least 12 characters, with no composition rules (OWASP ASVS / NIST SP 800-63B). Children use
  6-digit PINs (ADR 0007).

Exceptions, accepted on purpose:

- **Child usernames:** adding a child reports `409 username_taken`. The guardian has to pick a free name, the
  endpoint needs a signed-in guardian, and it's rate-limited.
- **Timing:** an existing email does slightly different work from a new one. This is not equalised in v1; per-IP rate
  limiting limits how useful it is.

## Consequences

- Users get less specific messages in a few places (for example "if there's an account for that email, we've sent a
  link"). The texts in the front end are written for this.
- Integration tests assert the identical responses, so a later change can't silently start leaking.
- Owners are told when someone tries to register with their email.
