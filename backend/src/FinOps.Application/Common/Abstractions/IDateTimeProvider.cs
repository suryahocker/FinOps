namespace FinOps.Application.Common.Abstractions;

/// <summary>Clock abstraction, so period and date rules are testable.</summary>
public interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }

    DateOnly Today { get; }
}
