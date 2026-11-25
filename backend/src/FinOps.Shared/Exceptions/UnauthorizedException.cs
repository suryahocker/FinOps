using FinOps.Shared.Messages;

namespace FinOps.Shared.Exceptions;

public sealed class UnauthorizedException : FinOpsException
{
    public UnauthorizedException(string message)
        : base(message)
    {
    }

    public override int StatusCode
    {
        get { return 401; }
    }

    public override string ErrorCode
    {
        get { return ErrorCodes.Unauthorized; }
    }
}
