# ADR-004: Journals carry a Source

**Status:** accepted

## Context

Issuing an invoice, receiving a bill, posting a payment and recording a bank transaction all
generate journals. Those journals have no submitter and no approver. Without a discriminator,
either the self-approval constraint rejects them or manual journals are left unprotected.

## Decision

`Journal.Source` distinguishes `Manual` from each sub-ledger origin, with
`SourceDocumentType` and `SourceDocumentId` for traceability. A system journal posts straight
from `Draft`; a manual journal must be `Approved` first.

Two check constraints express the rule in the database:

```sql
CK_Journals_NoSelfApproval       [ApprovedBy] IS NULL OR [ApprovedBy] <> [CreatedBy]
CK_Journals_ManualNeedsApprover  [Source] <> 0 OR [Status] < 3 OR [ApprovedBy] IS NOT NULL
```

## Consequences

- "A manual journal cannot be posted without a second person's approval" is a database
  guarantee, not a code convention.
- The receivables and payables modules can post their journals without a human approval step,
  because the parent document carried the authorisation.
