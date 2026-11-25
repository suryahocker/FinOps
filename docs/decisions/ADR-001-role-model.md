# ADR-001: Four roles, no permission table

**Status:** accepted (decision A-3)

## Context

The BRD proposes seven roles. Seven roles across fourteen modules is ninety-eight permission
decisions to design, implement and test, for a single-company MVP built by one developer.

## Decision

Four roles: `Admin`, `Controller`, `Accountant`, `Viewer`. Roles travel in the JWT as claims.
Endpoints use `[Authorize(Roles = ...)]`; ownership rules such as maker-checker are re-checked in
the application and domain layers.

## Consequences

- Every control in the BRD still holds. An Accountant submits, a Controller approves, and a
  Controller who created an entry is refused approval on it by the domain and by
  `CK_Journals_NoSelfApproval`.
- Admin deliberately cannot post: administration and financial authority stay separate.
- Granular permissions become a later feature. Adding them means a `Permission` table and a
  resolution cache, and does not invalidate anything here.
