namespace FinOps.Application.Modules.Ledger.Dtos;

public sealed record LedgerRowDto(
    int JournalId,
    string JournalNumber,
    DateOnly JournalDate,
    string Description,
    string? Reference,
    decimal Debit,
    decimal Credit,
    decimal RunningBalance);

public sealed record LedgerResultDto(
    int AccountId,
    string AccountCode,
    string AccountName,
    NormalBalance NormalBalance,
    DateOnly? FromDate,
    DateOnly? ToDate,
    decimal OpeningBalance,
    decimal TotalDebit,
    decimal TotalCredit,
    decimal ClosingBalance,
    PagedResult<LedgerRowDto> Rows);

/// <summary>
/// The projection behind both the dashboard's recent activity panel and the ledger transaction
/// list. It is a view over journal lines, never a stored entity.
/// </summary>
public sealed record LedgerTransactionDto(
    int JournalId,
    string JournalNumber,
    DateOnly JournalDate,
    string Description,
    int AccountId,
    string AccountCode,
    string AccountName,
    decimal Amount,
    JournalStatus Status);

public sealed class LedgerQuery : PagedQuery
{
    public int AccountId { get; set; }

    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }
}

public sealed class LedgerTransactionQuery : PagedQuery
{
    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }

    public int? AccountId { get; set; }

    public JournalStatus? Status { get; set; }
}
