using FinOps.Shared.Messages;

namespace FinOps.Shared.Exceptions;

/// <summary>
/// Raised when a domain invariant would be broken. Surfaces as 400 with a readable message,
/// because the caller can fix the request.
/// </summary>
public class BusinessRuleException : FinOpsException
{
    public BusinessRuleException(string message)
        : base(message)
    {
    }

    public override int StatusCode
    {
        get { return 400; }
    }

    public override string ErrorCode
    {
        get { return ErrorCodes.BusinessRule; }
    }
}
