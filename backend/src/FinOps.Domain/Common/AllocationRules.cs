namespace FinOps.Domain.Common;

/// <summary>
/// The allocation invariant (BR-007), written once so receipts and payments cannot drift apart.
/// The database carries the same rule as a check constraint, which makes over-allocation
/// impossible even if a caller bypasses this method.
/// </summary>
public static class AllocationRules
{
    /// <summary>
    /// Confirms that allocating <paramref name="requested"/> keeps the running total inside
    /// <paramref name="limit"/>. Over-allocation is refused (decision Q-06).
    /// </summary>
    public static void EnsureWithinOutstanding(
        decimal alreadyAllocated,
        decimal requested,
        decimal limit,
        string documentLabel)
    {
        Guard.AgainstBrokenRule(
            requested <= 0,
            ValidationMessages.For(ValidationMessages.GreaterThanZero, "Allocated amount"));

        var remaining = MoneyPrecision.Round(limit - alreadyAllocated);

        Guard.AgainstBrokenRule(
            MoneyPrecision.Round(requested) > remaining,
            ErrorMessages.For(
                ErrorMessages.AllocationExceedsDocument,
                requested,
                remaining,
                documentLabel));
    }

    /// <summary>
    /// Confirms that the receipt or payment still holds enough unallocated cash to cover
    /// <paramref name="requested"/>.
    /// </summary>
    public static void EnsureWithinUnallocated(decimal alreadyAllocated, decimal requested, decimal total)
    {
        var remaining = MoneyPrecision.Round(total - alreadyAllocated);

        Guard.AgainstBrokenRule(
            MoneyPrecision.Round(requested) > remaining,
            ErrorMessages.For(ErrorMessages.AllocationExceedsReceipt, requested, remaining));
    }
}
