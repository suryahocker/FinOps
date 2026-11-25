namespace FinOps.Domain.Common;

/// <summary>
/// Marks the entities the repository exposes directly. Child rows such as journal lines are
/// reached through their aggregate root, never loaded on their own.
/// </summary>
public interface IAggregateRoot
{
}
