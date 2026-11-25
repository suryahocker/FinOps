using FinOps.Domain.Common;
using FinOps.Shared.Constants;
using FinOps.Shared.Enums;

namespace FinOps.Domain.Controls;

/// <summary>
/// One numbering counter per document type and year (decision Q-07). The row is updated inside
/// the same transaction as the document insert, so numbers cannot be handed out twice.
/// </summary>
public sealed class NumberSequence : BaseEntity, IAggregateRoot
{
    private NumberSequence()
    {
    }

    public NumberSequence(DocumentNumberType documentNumberType, int year)
    {
        DocumentNumberType = documentNumberType;
        Year = year;
        LastNumber = 0;
    }

    public DocumentNumberType DocumentNumberType { get; private set; }

    public int Year { get; private set; }

    public int LastNumber { get; private set; }

    public string TakeNext()
    {
        LastNumber++;
        return DocumentNumberFormats.Build(DocumentNumberType, Year, LastNumber);
    }
}
