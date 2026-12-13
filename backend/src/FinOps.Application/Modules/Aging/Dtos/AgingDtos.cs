namespace FinOps.Application.Modules.Aging.Dtos;

/// <summary>One party's outstanding balance spread across the BR-008 buckets.</summary>
public sealed record AgingRowDto(
    int PartyId,
    string PartyCode,
    string PartyName,
    decimal Current,
    decimal Days0To30,
    decimal Days31To60,
    decimal Days61To90,
    decimal Over90,
    decimal Total);

public sealed record AgingReportDto(
    DateOnly AsOfDate,
    IReadOnlyList<AgingRowDto> Rows,
    AgingRowDto Totals);

public sealed class AgingQuery
{
    public DateOnly? AsOfDate { get; set; }
}
