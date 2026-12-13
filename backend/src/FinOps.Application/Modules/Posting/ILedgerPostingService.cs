using FinOps.Domain.Accounting;
using FinOps.Domain.Organization;

namespace FinOps.Application.Modules.Posting;

/// <summary>One side of a double entry requested by a sub-ledger document.</summary>
public sealed record PostingLine(int AccountId, decimal Debit, decimal Credit, string? Description);

/// <summary>
/// The single path from a sub-ledger document to the general ledger. Invoices, bills, receipts,
/// payments and bank transactions all post through here, so numbering, the balance check, the
/// closed-period rule and the audit trail behave identically for every one of them.
/// </summary>
public interface ILedgerPostingService
{
    /// <summary>
    /// Writes a system journal for a sub-ledger document and returns it. The journal records its
    /// origin, so it needs no approval (ADR-004) and can be traced back to the document.
    /// </summary>
    Task<Journal> PostAsync(
        JournalSource source,
        string sourceDocumentType,
        int sourceDocumentId,
        string documentNumber,
        DateOnly postingDate,
        FiscalPeriod period,
        string description,
        IReadOnlyCollection<PostingLine> lines,
        CancellationToken cancellationToken);

    /// <summary>
    /// Reverses the journal a document produced, which is how a posted document is voided.
    /// BR-004 holds: the original journal is never edited.
    /// </summary>
    Task<Journal> ReverseAsync(
        int journalId,
        DateOnly reversalDate,
        string reason,
        CancellationToken cancellationToken);

    /// <summary>
    /// Resolves a control account by code, such as Accounts Receivable or Accounts Payable.
    /// Throws when the account is missing or inactive, rather than posting to the wrong place.
    /// </summary>
    Task<int> GetControlAccountIdAsync(string accountCode, CancellationToken cancellationToken);
}
