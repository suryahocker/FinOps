using FinOps.Shared.Exceptions;

namespace FinOps.Domain.Accounting;

/// <summary>Alias kept inside the accounting namespace for readability at the call site.</summary>
public sealed class BusinessRuleViolation : BusinessRuleException
{
    public BusinessRuleViolation(string message)
        : base(message)
    {
    }
}
