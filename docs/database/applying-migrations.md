# Applying migrations

There are two migrations. `InitialSchema` creates the accounting core;
`AddReceivablesPayablesAndBanking` adds the nine tables for receivables, payables and banking.

## Development

The API applies pending migrations and seeds reference data on startup when the environment is
`Development`, so the ordinary path is just:

```powershell
cd backend/src/FinOps.API
dotnet run
```

To apply them without starting the API:

```powershell
dotnet ef database update --project backend/src/FinOps.Infrastructure --startup-project backend/src/FinOps.API
```

Do not add `--no-build` unless the solution is already built. A stale assembly makes the command
report success while silently skipping the newest migration.

## Deployment, or any database you cannot point the tooling at

Generate a script and hand it to the DBA:

```powershell
dotnet ef migrations script --idempotent --project backend/src/FinOps.Infrastructure --startup-project backend/src/FinOps.API --output FinOps_Update.sql
```

`--idempotent` guards every statement with a check against `__EFMigrationsHistory`, so the script
is safe to run against a database at any migration level, and safe to run twice.

### Run it with QUOTED_IDENTIFIER ON

`IX_CustomerInvoices_Due` and `IX_VendorBills_Due` are filtered indexes. SQL Server refuses to
create a filtered index unless the session has `QUOTED_IDENTIFIER ON`, and `sqlcmd` leaves it
off by default, which fails with:

```
Msg 1934 - CREATE INDEX failed because the following SET options have incorrect settings:
'QUOTED_IDENTIFIER'.
```

Pass `-I` to turn it on:

```powershell
sqlcmd -S .\SQLEXPRESS -d FinOps -E -b -I -i FinOps_Update.sql
```

`-b` makes sqlcmd exit non-zero on the first error instead of carrying on. SSMS and Azure Data
Studio both set the option on already, so opening the script there needs nothing extra.
`dotnet ef database update` is also unaffected; it sets the option itself.

## What the upgrade does to existing data

Nothing. The `Up` method of `AddReceivablesPayablesAndBanking` contains only `CreateTable`,
`CreateIndex` and `AddForeignKey` - no `DropTable`, `DropColumn` or `AlterColumn` - so existing
rows are untouched and no backfill is required.
