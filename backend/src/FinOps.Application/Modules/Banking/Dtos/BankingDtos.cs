namespace FinOps.Application.Modules.Banking.Dtos;

public sealed record BankAccountDto(
    int Id,
    string AccountName,
    string AccountNumber,
    string BankName,
    int LedgerAccountId,
    string LedgerAccountCode,
    string LedgerAccountName,
    bool IsActive);

public sealed record BankAccountListItemDto(
    int Id,
    string AccountName,
    string AccountNumber,
    string BankName,
    string LedgerAccountCode,
    bool IsActive,
    decimal Balance);

public sealed record BankBalanceDto(int BankAccountId, string AccountName, decimal Balance, DateOnly AsOfDate);

public sealed record BankTransactionDto(
    int Id,
    int BankAccountId,
    string BankAccountName,
    DateOnly TransactionDate,
    BankTransactionType TransactionType,
    decimal Amount,
    decimal SignedAmount,
    string Description,
    string? Reference,
    int? CounterAccountId,
    string? CounterAccountCode,
    string? CounterAccountName,
    int? CounterBankAccountId,
    string? CounterBankAccountName,
    PostingStatus Status,
    int? JournalId,
    string? JournalNumber,
    string? VoidReason,
    string RowVersion);

public sealed class BankAccountListQuery : PagedQuery
{
    public string? Search { get; set; }

    public bool? IsActive { get; set; }
}

public sealed class BankTransactionListQuery : PagedQuery
{
    public int? BankAccountId { get; set; }

    public BankTransactionType? TransactionType { get; set; }

    public PostingStatus? Status { get; set; }

    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }
}

public sealed class SaveBankAccountRequest
{
    public string AccountName { get; set; } = string.Empty;

    public string AccountNumber { get; set; } = string.Empty;

    public string BankName { get; set; } = string.Empty;

    /// <summary>The cash-at-bank ledger account this bank account posts through.</summary>
    public int LedgerAccountId { get; set; }
}

public sealed class RecordBankMovementRequest
{
    public int BankAccountId { get; set; }

    public DateOnly TransactionDate { get; set; }

    public BankTransactionType TransactionType { get; set; } = BankTransactionType.Deposit;

    public decimal Amount { get; set; }

    public string Description { get; set; } = string.Empty;

    public string? Reference { get; set; }

    /// <summary>The ledger account on the other side of the movement.</summary>
    public int CounterAccountId { get; set; }
}

public sealed class RecordBankTransferRequest
{
    public int FromBankAccountId { get; set; }

    public int ToBankAccountId { get; set; }

    public DateOnly TransactionDate { get; set; }

    public decimal Amount { get; set; }

    public string Description { get; set; } = string.Empty;

    public string? Reference { get; set; }
}
