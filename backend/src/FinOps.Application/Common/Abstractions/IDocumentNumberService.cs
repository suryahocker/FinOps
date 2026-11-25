using FinOps.Shared.Enums;

namespace FinOps.Application.Common.Abstractions;

/// <summary>
/// Hands out the next document number inside the caller's transaction (decision Q-07).
/// </summary>
public interface IDocumentNumberService
{
    Task<string> NextAsync(DocumentNumberType documentNumberType, int year, CancellationToken cancellationToken);
}
