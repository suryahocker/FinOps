using FinOps.Shared.Exceptions;
using FinOps.Shared.Messages;

namespace FinOps.Domain.Accounting;

/// <summary>
/// Distinct from a plain rule violation so the API can answer 403 and the audit log can record a
/// blocked self-approval attempt, which BRD section 15.3 asks for explicitly.
/// </summary>
public sealed class SelfApprovalNotAllowed : FinOpsException
{
    public SelfApprovalNotAllowed(string message)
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
