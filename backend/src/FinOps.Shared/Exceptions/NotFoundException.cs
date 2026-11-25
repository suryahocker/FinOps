using FinOps.Shared.Messages;

namespace FinOps.Shared.Exceptions;

public sealed class NotFoundException : FinOpsException
{
    public NotFoundException(string entityName, object key)
        : base(ErrorMessages.For(ErrorMessages.NotFound, entityName, key))
    {
    }

    public override int StatusCode
    {
        get { return 404; }
    }

    public override string ErrorCode
    {
        get { return ErrorCodes.NotFound; }
    }
}
