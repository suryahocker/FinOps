# ADR-003: Reversal creates a second journal

**Status:** accepted (resolves the FR-JRN-003 / BR-004 contradiction)

## Context

FR-JRN-003 lists `Reversed` as a journal status, while BR-004 requires correction through a
separate journal that references the original. One journal cannot be both.

## Decision

`Journal.CreateReversal` returns a **new** journal with the debits and credits swapped, posted
immediately, carrying `ReversalOfJournalId`. The original stays `Posted` and gains
`ReversedByJournalId`. There is no `Reversed` status.

## Consequences

- The status enum has four values, and both links are plain nullable foreign keys with
  `NO ACTION` (a cascade here would be a cycle that SQL Server rejects).
- A journal cannot be reversed twice: `IsReversed` is checked in the domain and the API returns
  `409`.
- Both entries remain in the ledger and in the Trial Balance, which is what an auditor expects.
