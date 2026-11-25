using FinOps.Application.Modules.Journals.Dtos;
using FinOps.Application.Modules.Ledger.Dtos;

namespace FinOps.Application.Modules.Dashboard.Dtos;

public sealed record KpiDto(
    string Key,
    string Title,
    decimal Amount,
    decimal? ChangePercent,
    bool IncreaseIsFavourable);

public sealed record MonthlyMovementDto(string Month, decimal Revenue, decimal Expenses);

public sealed record ExpenseCategoryDto(string AccountCode, string Label, decimal Amount);

public sealed record DashboardSummaryDto(
    string PeriodLabel,
    string CurrencyCode,
    IReadOnlyList<KpiDto> Kpis,
    IReadOnlyList<MonthlyMovementDto> MonthlyMovements,
    IReadOnlyList<ExpenseCategoryDto> ExpenseBreakdown,
    IReadOnlyList<LedgerTransactionDto> RecentTransactions,
    IReadOnlyList<PendingApprovalDto> PendingApprovals);
