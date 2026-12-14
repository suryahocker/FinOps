# AGENTS.md

> **Draft, 2026-12-14. Review before use.** This file is read by the AI bug-fixing pipeline
> (repo `AI-Agent`) and by any AI coding assistant working in FinOps. Wrong instructions here
> produce wrong fixes, so correct anything that doesn't match how you work.

## Scope for automated fixes

- **Backend only** (`backend/`). Frontend (`frontend/finops-web`) bugs are out of scope for now.
- Only small, well-described bugs: a missing rule check, a wrong boundary, a wrong filter or
  validation. If the ticket is vague, or the fix needs a schema change, a new package or a
  cross-module redesign, answer **needs information** instead of guessing.

## Commands (machine-readable: the pipeline runs exactly these; never invent others)

```yaml agent-commands
working_directory: .            # repo root, where FinOps.sln lives
restore: [dotnet, restore, FinOps.sln]
build:   [dotnet, build, FinOps.sln, --no-restore, -c, Release]
test:                            # the unit-test gate (pure, no database)
  - [dotnet, test, backend/tests/FinOps.Domain.Tests, --no-build, -c, Release, --logger, trx, --blame-hang-timeout, 2m]
  - [dotnet, test, backend/tests/FinOps.Application.Tests, --no-build, -c, Release, --logger, trx, --blame-hang-timeout, 2m]
test_filter: [--filter, "FullyQualifiedName~{test_name}"]
integration_test:                # CI only: needs a real SQL Server (see ApiFactory)
  - [dotnet, test, backend/tests/FinOps.Api.IntegrationTests, --no-build, -c, Release, --logger, trx]
```

The baseline on `main` (2026-12-14) is a build with 0 errors and about 106 analyzer warnings,
Domain.Tests 79/79, Application.Tests 14/14, and IntegrationTests 14/14 against local SQL Server.
A fix must not add new errors and should not add new warnings.

## Files an agent must never edit

- `.github/**` and any CI or pipeline files.
- `backend/src/FinOps.Infrastructure/Persistence/Migrations/**`: schema changes are a human job.
- `**/*.csproj`, `FinOps.sln`, `Directory.Build.props`, `.editorconfig`, `global.json`,
  `nuget.config`, `frontend/finops-web/package*.json`. That means no new packages and no
  build-setting changes.
- `docs/**`, including this file.
- `**/appsettings*.json`, `**/.env*`, `**/*.user`, `**/Properties/launchSettings.json`.

## Files an agent must never read or send to an LLM

- `**/appsettings*.json`, `**/.env*`, `**/*.user`, user-secrets. They hold or will hold
  configuration and secrets. The committed values are placeholders today, but treat them as
  secret anyway.

## Coding rules (match the existing code)

- **Layers:** put a rule in the right one (see `docs/ARCHITECTURE.md`). Business invariants
  belong in the Domain aggregate method (for example `Journal.Post`, `Payment.Approve`). Input
  shape and format checks belong in the FluentValidation validator in
  `Application/Modules/<Module>/Validators`. Authorization belongs on the controller action, as
  `[Authorize(Roles = ApplicationRoles.X)]`, using the constants in
  `FinOps.Shared.Constants.ApplicationRoles`.
- **No new patterns:** no MediatR, no AutoMapper, no new repositories (ADR-002). Services are
  plain classes; mapping is hand-written.
- **Errors:** throw the existing exception types: `BusinessRuleException` (via
  `Guard.AgainstBrokenRule`), `SelfApprovalNotAllowed`, `NotFoundException`,
  `ConflictException`, `ForbiddenException`, `ValidationFailedException`. Use message constants
  from `FinOps.Shared.Messages` (`ErrorMessages`, `ValidationMessages`), not string literals,
  when a constant exists. `ExceptionHandlingMiddleware` maps them to HTTP responses; don't catch
  them in controllers.
- **Money:** always `decimal`, rounded with `MoneyPrecision.Round`; never `float` or `double`
  (BR-010).
- **Time:** use the `whenUtc` parameter or `IDateTimeProvider`; never call `DateTime.Now`
  inside domain logic.
- **Style:** sealed classes, nullable enabled, file-scoped namespaces, and the global usings
  from `Directory.Build.props`. Keep the diff minimal: no reformatting or renaming of unrelated
  code.

## Test rules

- xUnit + FluentAssertions. Test names are sentences with underscores, for example
  `Posting_into_a_closed_period_is_refused`.
- Domain rule bugs go in `backend/tests/FinOps.Domain.Tests/<Area>/<Entity>Tests.cs`. Validator
  bugs go in `backend/tests/FinOps.Application.Tests/Validators/`. Code in `FinOps.Shared`
  (such as `AgingBuckets`) can be tested from `FinOps.Domain.Tests`, which references it
  transitively.
- A bug-fix test must **fail on the unfixed code and pass on the fix**.
- Never delete, skip or weaken an existing test.
- Agents don't run or edit `FinOps.Api.IntegrationTests`; CI runs it.
