namespace FinOps.Domain.Organization;

/// <summary>
/// Read-only view over the Identity user table so ledger queries can show the name behind a
/// user id with a join instead of a per-row lookup. Mapped to AspNetUsers and excluded from
/// migrations: Identity owns that schema.
/// </summary>
public sealed class UserReference
{
    private UserReference()
    {
    }

    public string Id { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string FullName { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }
}
