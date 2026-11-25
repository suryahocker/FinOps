namespace FinOps.Application.Modules.Journals.Dtos;

public sealed record JournalLineDto(
    int Id,
    int LineNumber,
    int AccountId,
    string AccountCode,
    string AccountName,
    decimal Debit,
    decimal Credit,
    string? Description);

public sealed record JournalListItemDto(
    int Id,
    string JournalNumber,
    DateOnly JournalDate,
    string Description,
    string? Reference,
    JournalStatus Status,
    JournalSource Source,
    decimal Amount,
    string? CreatedByName,
    bool IsReversed);

public sealed record JournalDetailDto(
    int Id,
    string JournalNumber,
    DateOnly JournalDate,
    int FiscalPeriodId,
    string PeriodLabel,
    bool PeriodIsOpen,
    string Description,
    string? Reference,
    JournalStatus Status,
    JournalSource Source,
    decimal TotalDebit,
    decimal TotalCredit,
    bool IsBalanced,
    string? CreatedByName,
    DateTimeOffset CreatedAtUtc,
    string? SubmittedByName,
    DateTimeOffset? SubmittedAtUtc,
    string? ApprovedByName,
    DateTimeOffset? ApprovedAtUtc,
    string? PostedByName,
    DateTimeOffset? PostedAtUtc,
    string? RejectionReason,
    string? ReversalReason,
    int? ReversalOfJournalId,
    string? ReversalOfJournalNumber,
    int? ReversedByJournalId,
    string? ReversedByJournalNumber,
    string RowVersion,
    IReadOnlyList<JournalLineDto> Lines);

public sealed record PendingApprovalDto(
    int Id,
    string JournalNumber,
    string Description,
    string? SubmittedByName,
    DateTimeOffset? SubmittedAtUtc,
    decimal Amount);

public sealed record JournalAuditEntryDto(
    int Id,
    string Action,
    string UserName,
    DateTimeOffset TimestampUtc,
    string? Details);

public sealed class JournalListQuery : PagedQuery
{
    public JournalStatus? Status { get; set; }

    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }

    public string? CreatedBy { get; set; }

    public string? Reference { get; set; }

    public decimal? MinAmount { get; set; }

    public decimal? MaxAmount { get; set; }
}

public sealed class SaveJournalLineRequest
{
    public int AccountId { get; set; }

    public decimal Debit { get; set; }

    public decimal Credit { get; set; }

    public string? Description { get; set; }
}

public sealed class SaveJournalRequest
{
    public DateOnly JournalDate { get; set; }

    public string Description { get; set; } = string.Empty;

    public string? Reference { get; set; }

    /// <summary>Required when updating an existing draft, so a stale edit is rejected with 409.</summary>
    public string? RowVersion { get; set; }

    public IList<SaveJournalLineRequest> Lines { get; set; } = new List<SaveJournalLineRequest>();
}

public sealed class RejectJournalRequest
{
    public string Reason { get; set; } = string.Empty;

    public string? RowVersion { get; set; }
}

public sealed class ReverseJournalRequest
{
    public DateOnly ReversalDate { get; set; }

    public string Reason { get; set; } = string.Empty;

    public string? RowVersion { get; set; }
}

public sealed class JournalCommandRequest
{
    public string? RowVersion { get; set; }
}
