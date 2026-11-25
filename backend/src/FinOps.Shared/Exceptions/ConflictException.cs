using FinOps.Shared.Messages;

namespace FinOps.Shared.Exceptions;

/// <summary>
/// Raised when the request is well formed but conflicts with current state: a duplicate key,
/// a stale row version, or an operation that is invalid for the record's status.
/// </summary>
public sealed class ConflictException : FinOpsException
{
    public ConflictException(string message)
        : base(message)
    {
    }

    public override int StatusCode
    {
        get { return 409; }
    }

    public override string ErrorCode
    {
        get { return ErrorCodes.Conflict; }
    }
}
