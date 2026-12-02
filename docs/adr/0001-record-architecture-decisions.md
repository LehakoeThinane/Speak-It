# 1. Record architecture decisions

Date: 2026-12-02

## Status

Accepted

## Context

This project is built mostly by one person, is meant to be read by others as a portfolio piece, and will be extended
in stages over many months. Decisions made early (architecture, data, security) need their reasons kept somewhere
other than memory and chat history.

## Decision

We record every significant architecture decision as an Architecture Decision Record in `docs/adr/`, using the short
format described by Michael Nygard: title, date, status, context, decision, consequences. Files are numbered
`NNNN-title.md` and never renumbered. A decision that changes an earlier one gets a new ADR, and the old one is marked
"Superseded by NNNN".

`docs/hld.md` explains the overall design; ADRs record the individual choices behind it.

## Consequences

- Anyone joining (or reviewing) the project can see why things are the way they are.
- Writing an ADR adds a little work to each significant change; that cost is accepted.
- ADRs are immutable history: they are corrected by superseding, not by editing.
