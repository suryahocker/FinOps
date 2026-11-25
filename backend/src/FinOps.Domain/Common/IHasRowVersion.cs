namespace FinOps.Domain.Common;

/// <summary>Optimistic concurrency token. Present from the first migration by design.</summary>
public interface IHasRowVersion
{
    byte[]? RowVersion { get; }
}
