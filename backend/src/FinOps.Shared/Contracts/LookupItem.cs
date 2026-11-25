namespace FinOps.Shared.Contracts;

/// <summary>Slim projection used by every typeahead so lookups never return full entities.</summary>
public sealed record LookupItem(int Id, string Code, string Name);
