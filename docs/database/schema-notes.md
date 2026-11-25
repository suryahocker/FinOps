# Schema notes

The authoritative schema is the EF migration in
`backend/src/FinOps.Infrastructure/Persistence/Migrations`. This file records the intent behind
the parts that are not obvious.

## Tables

| Table | Purpose |
|---|---|
| `Companies` | The single company profile |
| `FiscalYears`, `FiscalPeriods` | The accounting calendar; a closed period blocks posting |
| `ChartOfAccounts` | GL accounts, flat, with `ParentAccountId` reserved |
| `Journals`, `JournalLines` | The accounting engine |
| `Customers`, `Vendors`, `BankAccounts` | Masters for the modules in the next slice |
| `NumberSequences` | One counter per document type and year |
| `AuditLogs` | Immutable audit history |
| `AspNet*` | ASP.NET Core Identity, with `FullName`, `IsActive` and `LastLoginAtUtc` added |

## Check constraints

Twenty-three in total. These are the ones that carry business rules:

```sql
CK_Journals_Balanced             [Status] = 0 OR [TotalDebit] = [TotalCredit]      -- BR-001
CK_Journals_NoSelfApproval       [ApprovedBy] IS NULL OR [ApprovedBy] <> [CreatedBy] -- BR-003
CK_Journals_ManualNeedsApprover  [Source] <> 0 OR [Status] < 3 OR [ApprovedBy] IS NOT NULL
CK_Journals_PostStamp            posted rows must carry PostedBy and PostedAtUtc
CK_Journals_NotSelfReversal      a journal cannot reverse itself
CK_JournalLines_OneSided         exactly one of Debit or Credit is non-zero
CK_ChartOfAccounts_BalanceMatchesType  Asset/Expense are debit-normal; the rest are credit-normal
CK_FiscalPeriods_Close           a closed period must record who closed it and when
```

Four rules cannot be expressed as constraints and are covered by tests instead: totals matching
the sum of lines, the two-line minimum, immutability after posting, and the closed-period block
(all cross-row or cross-table).

## Delete behaviour

EF Core defaults required relationships to cascade, which is wrong for financial data. Only
parent-to-line relationships cascade (`Journals -> JournalLines`,
`FiscalYears -> FiscalPeriods`). Everything else is `Restrict`, including both journal reversal
foreign keys, where a cascade would be a cycle SQL Server rejects.

## Production hardening still to do

```sql
-- FR-AUD-002: the runtime login must not be able to change history
DENY UPDATE, DELETE ON dbo.AuditLogs TO [finops_app];
```

Run migrations as a separate, higher-privileged identity from the one the application uses.
