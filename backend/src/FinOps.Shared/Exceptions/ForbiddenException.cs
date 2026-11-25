using FinOps.Shared.Messages;

namespace FinOps.Shared.Exceptions;

/// <summary>Raised when an authenticated user is not permitted to perform the operation.</summary>
public sealed class ForbiddenException : FinOpsException
{
    public ForbiddenException(string message)
        : base(message)
    {
    }

    public override int StatusCode
    {
        get { return 403; }
    }

    public override string ErrorCode
    {
        get { return ErrorCodes.Forbidden; }
    }
}
