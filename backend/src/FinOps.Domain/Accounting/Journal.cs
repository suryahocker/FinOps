using FinOps.Domain.Common;
using FinOps.Domain.Organization;
using FinOps.Shared;
using FinOps.Shared.Constants;
using FinOps.Shared.Enums;
using FinOps.Shared.Messages;

namespace FinOps.Domain.Accounting;

/// <summary>
/// The accounting engine. This aggregate owns business rules BR-001 to BR-005: balanced entries,
/// the Draft to Posted lifecycle, maker-checker, immutability after posting and the closed-period
/// block. No service may change a journal's state except through these methods.
/// </summary>
public sealed class Journal : AuditableEntity, IAggregateRoot
{
    private readonly List<JournalLine> _lines = new();

    private Journal()
    {
    }

    private Journal(
        int companyId,
        string journalNumber,
        DateOnly journalDate,
        int fiscalPeriodId,
        string description,
        string? reference,
        JournalSource source)
    {
        CompanyId = companyId;
        JournalNumber = Guard.AgainstNullOrWhiteSpace(journalNumber);
        JournalDate = journalDate;
        FiscalPeriodId = fiscalPeriodId;
        Description = Guard.AgainstNullOrWhiteSpace(description);
        Reference = reference?.Trim();
        Source = source;
        Status = JournalStatus.Draft;
    }

    public int CompanyId { get; private set; }

    public string JournalNumber { get; private set; } = string.Empty;

    public DateOnly JournalDate { get; private set; }

    public int FiscalPeriodId { get; private set; }

    public FiscalPeriod? FiscalPeriod { get; private set; }

    public JournalStatus Status { get; private set; }

    public JournalSource Source { get; private set; }

    public string? SourceDocumentType { get; private set; }

    public int? SourceDocumentId { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public string? Reference { get; private set; }

    public decimal TotalDebit { get; private set; }

    public decimal TotalCredit { get; private set; }

    public int? ReversalOfJournalId { get; private set; }

    public int? ReversedByJournalId { get; private set; }

    public string? ReversalReason { get; private set; }

    public string? RejectionReason { get; private set; }

    public string? RejectedBy { get; private set; }

    public DateTimeOffset? RejectedAtUtc { get; private set; }

    public string? SubmittedBy { get; private set; }

    public DateTimeOffset? SubmittedAtUtc { get; private set; }

    public string? ApprovedBy { get; private set; }

    public DateTimeOffset? ApprovedAtUtc { get; private set; }

    public string? PostedBy { get; private set; }

    public DateTimeOffset? PostedAtUtc { get; private set; }

    public IReadOnlyList<JournalLine> Lines
    {
        get { return _lines.AsReadOnly(); }
    }

    public bool IsSystemGenerated
    {
        get { return Source != JournalSource.Manual; }
    }

    public bool IsBalanced
    {
        get { return TotalDebit == TotalCredit; }
    }

    public bool IsPosted
    {
        get { return Status == JournalStatus.Posted; }
    }

    public bool IsReversed
    {
        get { return ReversedByJournalId.HasValue; }
    }

    public bool IsEditable
    {
        get { return Status == JournalStatus.Draft && !IsSystemGenerated; }
    }

    /// <summary>Creates a manual draft that must travel the full maker-checker lifecycle.</summary>
    public static Journal CreateDraft(
        int companyId,
        string journalNumber,
        DateOnly journalDate,
        int fiscalPeriodId,
        string description,
        string? reference)
    {
        return new Journal(companyId, journalNumber, journalDate, fiscalPeriodId, description, reference, JournalSource.Manual);
    }

    /// <summary>
    /// Creates a journal on behalf of a sub-ledger document. System journals carry no approver and
    /// are posted by the operation that produced them.
    /// </summary>
    public static Journal CreateSystemJournal(
        int companyId,
        string journalNumber,
        DateOnly journalDate,
        int fiscalPeriodId,
        string description,
        JournalSource source,
        string sourceDocumentType,
        int sourceDocumentId)
    {
        Guard.AgainstBrokenRule(
            source == JournalSource.Manual,
            "A system journal must declare the sub-ledger source that produced it.");

        var journal = new Journal(
            companyId,
            journalNumber,
            journalDate,
            fiscalPeriodId,
            description,
            reference: sourceDocumentType,
            source);

        journal.SourceDocumentType = sourceDocumentType;
        journal.SourceDocumentId = sourceDocumentId;
        return journal;
    }

    public JournalLine AddLine(int accountId, decimal debit, decimal credit, string? description)
    {
        EnsureEditable();

        var line = new JournalLine(_lines.Count + 1, accountId, debit, credit, description);
        _lines.Add(line);
        RecalculateTotals();
        return line;
    }

    /// <summary>
    /// Adds a line while a system journal is being built. Only the ledger posting service calls
    /// this: <see cref="AddLine"/> deliberately refuses a system journal, because a user must
    /// never edit one, but the system itself has to compose it before posting (ADR-004).
    /// </summary>
    public JournalLine AddSystemLine(int accountId, decimal debit, decimal credit, string? description)
    {
        Guard.AgainstBrokenRule(
            !IsSystemGenerated,
            "A manual journal must use AddLine so the draft-only rule applies.");

        Guard.AgainstConflict(
            Status != JournalStatus.Draft,
            ErrorMessages.For(ErrorMessages.JournalNotEditable, JournalNumber, Status));

        var line = new JournalLine(_lines.Count + 1, accountId, debit, credit, description);
        _lines.Add(line);
        RecalculateTotals();

        return line;
    }

    /// <summary>Replaces every line in one step, which is how the line editor saves a draft.</summary>
    public void ReplaceLines(IEnumerable<(int AccountId, decimal Debit, decimal Credit, string? Description)> lines)
    {
        EnsureEditable();
        Guard.AgainstNull(lines);

        _lines.Clear();

        var lineNumber = 1;
        foreach (var line in lines)
        {
            _lines.Add(new JournalLine(lineNumber++, line.AccountId, line.Debit, line.Credit, line.Description));
        }

        RecalculateTotals();
    }

    public void UpdateHeader(DateOnly journalDate, int fiscalPeriodId, string description, string? reference)
    {
        EnsureEditable();

        JournalDate = journalDate;
        FiscalPeriodId = fiscalPeriodId;
        Description = Guard.AgainstNullOrWhiteSpace(description);
        Reference = reference?.Trim();
    }

    /// <summary>BR-001 and BR-002: a journal may only be submitted when it is complete and balanced.</summary>
    public void Submit(string userId, DateTimeOffset whenUtc)
    {
        Guard.AgainstNullOrWhiteSpace(userId);
        EnsureStatusIs(JournalStatus.Draft, "submitted");
        EnsureCompleteAndBalanced();

        Status = JournalStatus.Submitted;
        SubmittedBy = userId;
        SubmittedAtUtc = whenUtc;
        RejectionReason = null;
    }

    /// <summary>BR-003: the user who created or submitted a journal may never approve it.</summary>
    public void Approve(string userId, DateTimeOffset whenUtc)
    {
        Guard.AgainstNullOrWhiteSpace(userId);
        EnsureStatusIs(JournalStatus.Submitted, "approved");
        EnsureNotSelfApproval(userId);
        EnsureCompleteAndBalanced();

        Status = JournalStatus.Approved;
        ApprovedBy = userId;
        ApprovedAtUtc = whenUtc;
    }

    public void Reject(string userId, string reason, DateTimeOffset whenUtc)
    {
        Guard.AgainstNullOrWhiteSpace(userId);
        EnsureStatusIs(JournalStatus.Submitted, "rejected");
        EnsureNotSelfApproval(userId);

        Guard.AgainstBrokenRule(string.IsNullOrWhiteSpace(reason), ErrorMessages.RejectionReasonRequired);

        Status = JournalStatus.Draft;
        RejectionReason = reason.Trim();
        RejectedBy = userId;
        RejectedAtUtc = whenUtc;
        SubmittedBy = null;
        SubmittedAtUtc = null;
        ApprovedBy = null;
        ApprovedAtUtc = null;
    }

    /// <summary>
    /// BR-005: writes the entry to the ledger. A manual journal must be approved first; a system
    /// journal posts straight from draft because its parent document carried the authorisation.
    /// </summary>
    public void Post(string userId, DateTimeOffset whenUtc, FiscalPeriod period)
    {
        Guard.AgainstNullOrWhiteSpace(userId);
        Guard.AgainstNull(period);

        var requiredStatus = IsSystemGenerated ? JournalStatus.Draft : JournalStatus.Approved;
        EnsureStatusIs(requiredStatus, "posted");
        EnsureCompleteAndBalanced();

        Guard.AgainstBrokenRule(
            period.Id != FiscalPeriodId,
            "The supplied period does not match the journal's accounting period.");
        period.EnsureOpenForPosting();

        Status = JournalStatus.Posted;
        PostedBy = userId;
        PostedAtUtc = whenUtc;
    }

    /// <summary>
    /// BR-004: a posted journal is never edited. Correction produces a second journal with the
    /// debits and credits swapped, linked in both directions.
    /// </summary>
    public Journal CreateReversal(
        string reversalJournalNumber,
        DateOnly reversalDate,
        FiscalPeriod reversalPeriod,
        string reason,
        string userId,
        DateTimeOffset whenUtc)
    {
        Guard.AgainstNullOrWhiteSpace(userId);
        Guard.AgainstNull(reversalPeriod);
        Guard.AgainstBrokenRule(string.IsNullOrWhiteSpace(reason), ErrorMessages.ReversalReasonRequired);
        Guard.AgainstBrokenRule(!IsPosted, ErrorMessages.OnlyPostedCanBeReversed);
        Guard.AgainstConflict(
            IsReversed,
            ErrorMessages.For(ErrorMessages.JournalAlreadyReversed, JournalNumber, ReversedByJournalId ?? 0));

        reversalPeriod.EnsureOpenForPosting();

        var reversal = new Journal(
            CompanyId,
            reversalJournalNumber,
            reversalDate,
            reversalPeriod.Id,
            $"Reversal of {JournalNumber}: {reason.Trim()}",
            JournalNumber,
            JournalSource.Reversal)
        {
            ReversalOfJournalId = Id,
            ReversalReason = reason.Trim()
        };

        var swappedLines = _lines
            .OrderBy(line => line.LineNumber)
            .Select(line => (line.AccountId, Debit: line.Credit, Credit: line.Debit, line.Description));

        var lineNumber = 1;
        foreach (var line in swappedLines)
        {
            reversal._lines.Add(
                new JournalLine(lineNumber++, line.AccountId, line.Debit, line.Credit, line.Description));
        }

        reversal.RecalculateTotals();
        reversal.Status = JournalStatus.Posted;
        reversal.PostedBy = userId;
        reversal.PostedAtUtc = whenUtc;

        ReversalReason = reason.Trim();
        return reversal;
    }

    /// <summary>Called once the reversal has an identity, closing the link in both directions.</summary>
    public void LinkReversal(int reversalJournalId)
    {
        ReversedByJournalId = reversalJournalId;
    }

    public void EnsureEditable()
    {
        if (IsSystemGenerated)
        {
            throw new BusinessRuleViolation(
                ErrorMessages.For(ErrorMessages.SystemJournalNotEditable, JournalNumber, Source));
        }

        Guard.AgainstConflict(
            Status != JournalStatus.Draft,
            ErrorMessages.For(ErrorMessages.JournalNotEditable, JournalNumber, Status));
    }

    private void EnsureStatusIs(JournalStatus expected, string attemptedAction)
    {
        Guard.AgainstConflict(
            Status != expected,
            ErrorMessages.For(ErrorMessages.JournalWrongStatus, JournalNumber, Status, attemptedAction));
    }

    private void EnsureNotSelfApproval(string userId)
    {
        var isCreator = string.Equals(CreatedBy, userId, StringComparison.Ordinal);
        var isSubmitter = string.Equals(SubmittedBy, userId, StringComparison.Ordinal);

        if (isCreator || isSubmitter)
        {
            throw new SelfApprovalNotAllowed(ErrorMessages.SelfApprovalNotAllowed);
        }
    }

    private void EnsureCompleteAndBalanced()
    {
        Guard.AgainstBrokenRule(_lines.Count < 2, ErrorMessages.JournalNeedsTwoLines);
        Guard.AgainstBrokenRule(TotalDebit == 0, ErrorMessages.JournalAmountZero);
        Guard.AgainstBrokenRule(
            !IsBalanced,
            ErrorMessages.For(ErrorMessages.JournalNotBalanced, TotalDebit, TotalCredit));
    }

    private void RecalculateTotals()
    {
        TotalDebit = MoneyPrecision.Round(_lines.Sum(line => line.Debit));
        TotalCredit = MoneyPrecision.Round(_lines.Sum(line => line.Credit));
    }
}
