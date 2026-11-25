# ADR-005: Row versions from day one, numbering with gaps

**Status:** accepted (decision Q-07)

## Context

The BRD has no concurrency requirement, and leaves document numbering open. Both are
schema-shaped: adding them later means re-migrating every module.

## Decision

- Every document entity carries `RowVersion` (`rowversion`), configured with `IsRowVersion()`.
  The client echoes it on writes and commands; a stale value returns `409` with a message that
  tells the user to reload.
- Document numbers are `PREFIX-YYYY-NNNN`, issued from a `NumberSequences` row keyed on
  (DocumentType, Year), incremented inside the caller's transaction. **Gaps are accepted.**

## Consequences

- Two Controllers cannot both approve the same journal; the second gets a concurrency conflict.
- Gapless numbering was rejected: it requires serialising every insert of a type, which is a
  deadlock and throughput trap for no audit benefit that a gap explanation cannot give.
- Because connection resiliency is enabled, explicit transactions run inside
  `Database.CreateExecutionStrategy()`, so a retry replays the whole unit.
