using FinOps.Application.Common.Abstractions;
using FinOps.Domain.Controls;
using FinOps.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Infrastructure.Services;

/// <summary>
/// Hands out document numbers (decision Q-07). The counter is read and incremented inside the
/// caller's transaction, so two concurrent documents cannot take the same number. Gaps are
/// accepted by design: gapless numbering would require serialising every insert.
/// </summary>
internal sealed class DocumentNumberService : IDocumentNumberService
{
    private readonly FinOpsDbContext _dbContext;

    public DocumentNumberService(FinOpsDbContext dbContext) => _dbContext = dbContext;

    public async Task<string> NextAsync(
        DocumentNumberType documentNumberType,
        int year,
        CancellationToken cancellationToken)
    {
        var sequence = await _dbContext.NumberSequences
            .FirstOrDefaultAsync(
                candidate => candidate.DocumentNumberType == documentNumberType && candidate.Year == year,
                cancellationToken);

        if (sequence is null)
        {
            sequence = new NumberSequence(documentNumberType, year);
            await _dbContext.NumberSequences.AddAsync(sequence, cancellationToken);
        }

        var documentNumber = sequence.TakeNext();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return documentNumber;
    }
}
