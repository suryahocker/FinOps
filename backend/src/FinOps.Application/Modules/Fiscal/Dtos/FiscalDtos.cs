namespace FinOps.Application.Modules.Fiscal.Dtos;

public sealed record FiscalYearDto(
    int Id,
    int Year,
    DateOnly StartDate,
    DateOnly EndDate,
    int OpenPeriodCount,
    int ClosedPeriodCount);

public sealed record FiscalPeriodDto(
    int Id,
    int FiscalYearId,
    int Year,
    int PeriodNumber,
    string Label,
    DateOnly StartDate,
    DateOnly EndDate,
    FiscalPeriodStatus Status,
    string? ClosedBy,
    DateTimeOffset? ClosedAtUtc);

public sealed class CreateFiscalYearRequest
{
    public int Year { get; set; }
}

public sealed class ReopenPeriodRequest
{
    public string Reason { get; set; } = string.Empty;
}
