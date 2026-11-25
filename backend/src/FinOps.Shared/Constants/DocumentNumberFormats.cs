using System.Globalization;
using FinOps.Shared.Enums;

namespace FinOps.Shared.Constants;

/// <summary>Document numbering per decision Q-07: PREFIX-YYYY-NNNN, gaps permitted.</summary>
public static class DocumentNumberFormats
{
    public const int SequenceDigits = 4;

    private static readonly Dictionary<DocumentNumberType, string> Prefixes = new()
    {
        [DocumentNumberType.Journal] = "JE",
        [DocumentNumberType.CustomerInvoice] = "INV",
        [DocumentNumberType.Receipt] = "RCT",
        [DocumentNumberType.VendorBill] = "BILL",
        [DocumentNumberType.Payment] = "PAY"
    };

    public static string PrefixFor(DocumentNumberType documentNumberType)
    {
        return Prefixes.TryGetValue(documentNumberType, out var prefix) ? prefix : "DOC";
    }

    public static string Build(DocumentNumberType documentNumberType, int year, int sequence)
    {
        return $"{PrefixFor(documentNumberType)}-{year:0000}-{sequence.ToString(CultureInfo.InvariantCulture).PadLeft(SequenceDigits, '0')}";
    }
}
