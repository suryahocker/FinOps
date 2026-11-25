# ADR-002: Plain services, hand-written mapping

**Status:** accepted

## Context

Enterprise .NET samples commonly add MediatR, a generic repository over `DbContext`, and
AutoMapper. Each adds indirection that pays off at a scale this application does not have.

## Decision

- Application services are plain classes injected into controllers.
- Mapping is hand-written in a `<Module>Mapping.cs` or inline in a `Select` projection.
- A thin generic `IRepository<T>` and `IUnitOfWork` exist, because they were requested, but they
  expose `IQueryable` so projection, paging and `AsNoTracking` remain available. `DbContext`
  remains the real unit of work underneath.

## Consequences

- A request can be followed from controller to SQL by reading three files.
- Mapping failures are compile errors rather than runtime surprises.
- The repository does not hide EF Core, which is what makes the pattern safe here. Services that
  need a projection query `IAppDbContext` directly; services that mutate an aggregate go through
  the repository and the unit of work.
