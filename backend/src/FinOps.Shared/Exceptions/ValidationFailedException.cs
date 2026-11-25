using FinOps.Shared.Messages;

namespace FinOps.Shared.Exceptions;

/// <summary>Carries field-level failures produced by a FluentValidation validator.</summary>
public sealed class ValidationFailedException : FinOpsException
{
    public ValidationFailedException(IDictionary<string, string[]> errors)
        : base(ErrorMessages.ValidationFailed)
    {
        Errors = errors ?? new Dictionary<string, string[]>();
    }

    public IDictionary<string, string[]> Errors { get; }

    public override int StatusCode
    {
        get { return 400; }
    }

    public override string ErrorCode
    {
        get { return ErrorCodes.Validation; }
    }
}
