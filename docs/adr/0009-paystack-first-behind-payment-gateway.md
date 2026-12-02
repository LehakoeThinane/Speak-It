# 9. Paystack first, behind an `IPaymentGateway` interface

Date: 2026-12-02

## Status

Accepted (built in Stage 4)

## Context

The company is South African and sells subscriptions to learners worldwide. Paystack supports South African merchants,
takes international cards and runs recurring subscriptions, with low fees (about 2.9–3.1% + R1). It is not a merchant of
record, so foreign consumption taxes on digital services stay our problem. Paddle, a merchant of record, would handle
foreign tax but costs more (5% + $0.50) and may not accept a tutoring school. The design document sets out when to
switch it on.

## Decision

- Launch with Paystack hosted checkout, so card data never touches our servers (PCI SAQ A).
- All payment code goes through an `IPaymentGateway` interface owned by the Billing module. Paystack is the first
  implementation; Paddle can be added later as a second one.
- The provider used for a customer is per-country data, not code.
- Access changes only on a verified webhook (signature check → store under unique provider + reference → return 200 →
  process in a background job, idempotently) or a scheduled timer, never on a browser redirect.
- Amounts are stored as integer minor units plus an ISO 4217 currency code.

## Consequences

- Lower fees and a quick start for a South African business.
- Adding Paddle later should not change Enrolment or the rest of Billing beyond the new gateway and per-country settings.
- Until Paddle (or an accountant's process) is in place, foreign tax obligations must be watched manually.
- Nothing payment-related is built before Stage 4; this ADR fixes the shape early so other modules don't depend on Paystack directly.
