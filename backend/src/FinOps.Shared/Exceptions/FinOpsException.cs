namespace FinOps.Shared.Exceptions;

/// <summary>Base type for every failure the application raises deliberately.</summary>
public abstract class FinOpsException : Exception
{
    protected FinOpsException(string message)
        : base(message)
    {
    }

    public abstract int StatusCode { get; }

    public abstract string ErrorCode { get; }
}
