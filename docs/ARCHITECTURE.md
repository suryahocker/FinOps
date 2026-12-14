# ARCHITECTURE.md

> **Draft, 2026-12-14. Review before use.** This is a map for humans and AI agents. It
> describes the code as it is. The original proposal is in `docs/BRD/`, and the reasons behind
> key choices are in `docs/decisions/` (ADR-001 to ADR-005).

## Shape

FinOps is a modular monolith: one ASP.NET Core 8 API, one SQL Server database, and an Angular 18
single-page client.

```
FinOps.sln
backend/src/
  FinOps.API             controllers, middleware, filters, DI wiring, startup (Program.cs)
  FinOps.Application     use cases: Modules/<Module>/{I<Module>Service, <Module>Service, Dtos, Validators}
  FinOps.Domain          aggregates and business rules: Accounting, Receivables, Payables, Banking, Organization, Controls
  FinOps.Infrastructure  EF Core (FinOpsDbContext, Configurations, Migrations, Interceptors, Seed), Identity, services
  FinOps.Shared          constants, enums, exceptions, messages, contracts used by every layer
backend/tests/
  FinOps.Domain.Tests          pure unit tests of aggregates
  FinOps.Application.Tests     validator tests
  FinOps.Api.IntegrationTests  real API + real SQL Server (WebApplicationFactory)
frontend/finops-web/           Angular: core/ (auth, interceptors, services), features/<area>, shared/, layout/
docs/                          BRD, ADRs, database notes, these agent docs
```

**Project references:** API → Application + Infrastructure; Infrastructure → Application;
Application → Domain; Domain → Shared. Domain depends on nothing but Shared.

## Request flow (three files to follow a request: ADR-002)

1. **Controller** (`FinOps.API/Controllers/<X>Controller.cs`, derived from `ApiControllerBase`).
   - Routes come from `ApiRoutes`.
   - Roles come from `[Authorize(Roles = ApplicationRoles.…)]`.
   - Each state transition (submit, approve, post, reverse…) is its own command endpoint, so a
     status can't be changed by a plain update.
   - `ValidationFilter` runs the FluentValidation validator for the request DTO first.
2. **Application service** (`Modules/<Module>/<Module>Service.cs`).
   - Loads aggregates through `IRepository<T>` and `IUnitOfWork`, or queries `IAppDbContext`
     directly for read projections.
   - Calls domain methods and maps to DTOs by hand.
   - Uses `ICurrentUser` for the actor and `IDateTimeProvider` for time.
3. **Domain aggregate** (for example `Journal`, `Payment`, `CustomerInvoice`, `FiscalPeriod`).
   - Enforces invariants with `Guard.*`, throwing `BusinessRuleException` and related types.
   - State changes happen only through methods; setters are private.

## Cross-cutting pieces worth knowing

| Concern | Where | Notes |
|---|---|---|
| Error → HTTP mapping | `API/Middleware/ExceptionHandlingMiddleware.cs` | `FinOpsException` subclasses carry `ErrorCode` and `StatusCode` and become `ApiErrorResponse`. Anything else is a 500, logged with a trace ID |
| Validation | `API/Filters/ValidationFilter.cs` + `Application/Modules/*/Validators` | Server-side validation is authoritative (BRD §9.1). The domain re-checks the important rules |
| Audit trail | `Infrastructure/Persistence/Interceptors/AuditSaveChangesInterceptor.cs`, `Services/AuditWriter.cs` | Every change to an auditable entity is stamped and audited automatically (FR-AUD-001). Services don't call auditing themselves, except for special events such as a blocked self-approval |
| Ledger posting | `Application/Modules/Posting/LedgerPostingService.cs` | The single path from any sub-ledger document (invoice, bill, receipt, payment, bank transaction) to a system journal, so numbering, the balance check, the closed-period rule and audit behave identically (ADR-004) |
| Document numbers | `Infrastructure/Services/DocumentNumberService.cs` | `PREFIX-YYYY-NNNN` from `NumberSequences`, inside the caller's transaction; gaps are allowed (ADR-005) |
| Concurrency | `RowVersion` on every document entity | A stale write gives 409 (ADR-005). Explicit transactions run inside `Database.CreateExecutionStrategy()` |
| Roles | `Shared/Constants/ApplicationRoles.cs` | Four roles (Admin, Controller, Accountant, Viewer) instead of the BRD's seven (ADR-001). Admin cannot post |
| Money | `Shared/Constants/MoneyPrecision.cs` | `decimal` everywhere, with central rounding |
| Database rules | EF configurations + check constraints | 23 check constraints repeat key rules in SQL (see `docs/database/schema-notes.md`) |

## Where to look for a bug in…

| Area | Domain | Application module | Controller |
|---|---|---|---|
| Journals and posting | `Domain/Accounting/Journal.cs`, `JournalLine.cs` | `Modules/Journals`, `Modules/Posting` | `JournalsController` |
| Fiscal periods | `Domain/Organization/FiscalYear*`, `FiscalPeriod` | `Modules/Fiscal` | fiscal controller |
| Chart of accounts | `Domain/Accounting/ChartOfAccount.cs` | `Modules/Accounts` | accounts controller |
| Receivables | `Domain/Receivables/*` (invoice, receipt, allocations) | `Modules/Invoices`, `Modules/Receipts`, `Modules/Parties` | invoices / receipts |
| Payables | `Domain/Payables/*` (bill, payment) | `Modules/Bills`, `Modules/Payments`, `Modules/Parties` | bills / payments |
| Allocations | `Domain/Common/AllocationRules.cs`, `AllocatableDocument.cs` | receipts / payments | — |
| Banking | `Domain/Banking/*` | `Modules/Banking` | banking |
| Aging | `Shared/Constants/AgingBuckets.cs` | `Modules/Aging/AgingService.cs` | reports |
| Reports | — | `Modules/Reports`, `Modules/Ledger`, `Modules/Dashboard` | reports / dashboard |
| Users and auth | `Infrastructure/Identity` | `Modules/Users`, `Modules/Auth` | auth / users |

## Data

- EF Core 8 on SQL Server.
- The authoritative schema is the migrations in
  `backend/src/FinOps.Infrastructure/Persistence/Migrations`. Read
  `docs/database/schema-notes.md` for intent and `docs/database/applying-migrations.md` for
  commands.
- In Development, the API applies migrations and seeds reference data on startup.

## Tests

- **Domain tests** construct aggregates directly and assert on rules and exceptions.
- **Application tests** cover validators.
- **Integration tests** boot the real API against a dedicated `FinOps_IntegrationTests` database
  (local SQL Server, Windows auth, connection string fixed in
  `Fixtures/ApiFactory.cs`). They drop and recreate that database, and run the nine BRD §15.3
  acceptance scenarios plus the receivables/payables cycles.
