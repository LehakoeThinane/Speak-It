# 8. Adult age is per-country data, using the youngest possible age

Date: 2026-12-02

## Status

Accepted

## Context

People below the age of adulthood must be signed up by a guardian. That age differs between countries, and the
project rule is that no country is special in code. To keep data about learners minimal, we store only the birth
year, not the full date of birth, so a person's exact age is unknown: someone born in 2008 may be 17 or 18 during 2026.

## Decision

- Identity owns a `country_rules` table: ISO 3166-1 alpha-2 code, `adult_age` (default 18) and `is_blocked`. It is
  seeded with every ISO country at 18 and not blocked; admins change the data, not the code.
- Age checks use the **youngest possible age**: `currentYear - birthYear - 1`, with the current year taken from the
  injected `TimeProvider` (UTC).
- Adult sign-up is rejected when the youngest possible age is below the country's adult age. The message explains that
  a guardian can sign them up now, or they can sign up themselves from January of the year when they are certainly old enough.
- Sign-up from a blocked country is rejected.
- Whether a learner is a minor is **computed** from birth year and country rule when read, not stored, so it never goes out of date.

## Consequences

- We never allow a minor to sign up as an adult because of the birth-year ambiguity.
- Some people who have just turned adult must wait until January or use a guardian account. Accepted for the privacy benefit.
- Changing a country's adult age takes effect immediately for all checks.
- Pricing per country belongs to Billing, not to this table.
