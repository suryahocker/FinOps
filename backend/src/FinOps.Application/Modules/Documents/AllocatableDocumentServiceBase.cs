using FinOps.Application.Common.Abstractions;
using FinOps.Application.Modules.Posting;
using FinOps.Domain.Accounting;
using FinOps.Domain.Common;

namespace FinOps.Application.Modules.Documents;

/// <summary>
/// The posting and voiding sequence shared by customer invoices and vendor bills. Both post a
/// system journal, record its id on the document, and void by reversing that journal - so the
/// sequence is written once here and each module supplies only its own ledger lines.
/// </summary>
internal abstract class AllocatableDocumentServiceBase
{
    protected AllocatableDocumentServiceBase(
        IUnitOfWork unitOfWork,
        ILedgerPostingService postingService,
        IFiscalPeriodResolver periodResolver,
        IPartyLookupService partyLookup,
        IDocumentNumberService documentNumberService,
        IAuditWriter auditWriter)
    {
        UnitOfWork = unitOfWork;
        PostingService = postingService;
        PeriodResolver = periodResolver;
        PartyLookup = partyLookup;
        DocumentNumberService = documentNumberService;
        AuditWriter = auditWriter;
    }

    protected IUnitOfWork UnitOfWork { get; }

    protected ILedgerPostingService PostingService { get; }

    protected IFiscalPeriodResolver PeriodResolver { get; }

    protected IPartyLookupService PartyLookup { get; }

    protected IDocumentNumberService DocumentNumberService { get; }

    protected IAuditWriter AuditWriter { get; }

    /// <summary>
    /// Posts the document to the ledger and stamps the journal id on it, inside the caller's
    /// transaction. The period is resolved from the document date, so a closed period refuses
    /// the posting (BR-005).
    /// </summary>
    protected async Task<Journal> PostDocumentAsync(
        AllocatableDocument document,
        JournalSource source,
        string sourceDocumentType,
        IReadOnlyCollection<PostingLine> lines,
        CancellationToken cancellationToken)
    {
        Guard.AgainstNull(document);
        document.EnsureDraft();

        var period = await PeriodResolver.GetOpenPeriodForDateAsync(document.DocumentDate, cancellationToken);

        var journal = await PostingService.PostAsync(
            source,
            sourceDocumentType,
            document.Id,
            document.DocumentNumber,
            document.DocumentDate,
            period,
            document.Description,
            lines,
            cancellationToken);

        document.MarkPosted(journal.Id);
        await UnitOfWork.SaveChangesAsync(cancellationToken);

        await AuditWriter.WriteAsync(
            AuditAction.Posted,
            sourceDocumentType,
            document.Id.ToEntityId(),
            $"{document.DocumentNumber} posted as {journal.JournalNumber}.",
            cancellationToken);

        return journal;
    }

    /// <summary>
    /// Voids a posted document by reversing its journal. The aggregate refuses this while any
    /// settlement is still attached, so the ledger and the sub-ledger stay in step.
    /// </summary>
    protected async Task VoidDocumentAsync(
        AllocatableDocument document,
        string sourceDocumentType,
        string reason,
        DateOnly? reversalDate,
        CancellationToken cancellationToken)
    {
        Guard.AgainstNull(document);

        // The aggregate validates first: posted, not already voided, nothing allocated.
        document.Void(reason);

        var effectiveDate = reversalDate ?? document.DocumentDate;
        await PostingService.ReverseAsync(
            document.JournalId!.Value,
            effectiveDate,
            reason,
            cancellationToken);

        await UnitOfWork.SaveChangesAsync(cancellationToken);

        await AuditWriter.WriteAsync(
            AuditAction.Voided,
            sourceDocumentType,
            document.Id.ToEntityId(),
            $"{document.DocumentNumber} voided. Reason: {reason}",
            cancellationToken);
    }
}
