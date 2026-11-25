namespace FinOps.Application.Modules.Reports.Dtos;

public sealed record TrialBalanceRowDto(
    int AccountId,
    string AccountCode,
    string AccountName,
    AccountType AccountType,
    decimal Debit,
    decimal Credit);

public sealed record TrialBalanceDto(
    DateOnly AsOfDate,
    IReadOnlyList<TrialBalanceRowDto> Rows,
    decimal TotalDebit,
    decimal TotalCredit,
    bool IsBalanced);

public sealed record ProfitAndLossRowDto(
    int AccountId,
    string AccountCode,
    string AccountName,
    decimal Amount);

public sealed record ProfitAndLossDto(
    DateOnly FromDate,
    DateOnly ToDate,
    IReadOnlyList<ProfitAndLossRowDto> Revenue,
    IReadOnlyList<ProfitAndLossRowDto> Expenses,
    decimal TotalRevenue,
    decimal TotalExpenses,
    decimal NetProfit);

public sealed class TrialBalanceQuery
{
    public DateOnly? AsOfDate { get; set; }
}

public sealed class ProfitAndLossQuery
{
    public DateOnly FromDate { get; set; }

    public DateOnly ToDate { get; set; }
}
