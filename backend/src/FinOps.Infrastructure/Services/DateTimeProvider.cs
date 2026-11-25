using FinOps.Application.Common.Abstractions;

namespace FinOps.Infrastructure.Services;

internal sealed class DateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow
    {
        get { return DateTimeOffset.UtcNow; }
    }

    public DateOnly Today
    {
        get { return DateOnly.FromDateTime(DateTime.UtcNow); }
    }
}
