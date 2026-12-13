namespace FinOps.Application.Modules.Documents.Dtos;

/// <summary>
/// Carries the row version for a command that changes state but needs no other input, so a
/// stale client cannot post, issue or approve a record someone else already changed.
/// </summary>
public sealed class DocumentCommandRequest
{
    public string? RowVersion { get; set; }
}

/// <summary>Voiding always captures a reason, which is recorded in the audit trail.</summary>
public sealed class VoidRequest
{
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// The date the reversing journal is posted on. Defaults to the document's own date when
    /// omitted, and must fall in an open period.
    /// </summary>
    public DateOnly? ReversalDate { get; set; }

    public string? RowVersion { get; set; }
}

/// <summary>A rejection always captures a reason (BR-003 companion rule).</summary>
public sealed class RejectRequest
{
    public string Reason { get; set; } = string.Empty;

    public string? RowVersion { get; set; }
}

public sealed record DocumentLineDto(
    int Id,
    int LineNumber,
    int AccountId,
    string AccountCode,
    string AccountName,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal Amount);

public sealed class SaveDocumentLineRequest
{
    public int AccountId { get; set; }

    public string Description { get; set; } = string.Empty;

    public decimal Quantity { get; set; } = 1m;

    public decimal UnitPrice { get; set; }
}
