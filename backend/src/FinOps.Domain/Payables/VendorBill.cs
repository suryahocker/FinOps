using FinOps.Domain.Common;

namespace FinOps.Domain.Payables;

/// <summary>
/// A vendor bill (FR-AP-002, FR-AP-004). Receiving it posts debit the expense account on each
/// line and credit Accounts Payable; payments then settle it through allocations.
/// </summary>
public sealed class VendorBill : AllocatableDocument, IAggregateRoot
{
    private readonly List<VendorBillLine> _lines = new();

    private VendorBill()
    {
    }

    private VendorBill(
        int companyId,
        int vendorId,
        string billNumber,
        DateOnly billDate,
        DateOnly dueDate,
        int fiscalPeriodId,
        string description,
        string? reference)
        : base(companyId, billNumber, billDate, dueDate, fiscalPeriodId, description, reference)
    {
        VendorId = vendorId;
    }

    public int VendorId { get; private set; }

    public Vendor? Vendor { get; private set; }

    public IReadOnlyList<VendorBillLine> Lines
    {
        get { return _lines.AsReadOnly(); }
    }

    public static VendorBill CreateDraft(
        int companyId,
        int vendorId,
        string billNumber,
        DateOnly billDate,
        DateOnly dueDate,
        int fiscalPeriodId,
        string description,
        string? reference)
    {
        return new VendorBill(
            companyId,
            vendorId,
            billNumber,
            billDate,
            dueDate,
            fiscalPeriodId,
            description,
            reference);
    }

    public void ChangeVendor(int vendorId)
    {
        EnsureDraft();
        VendorId = vendorId;
    }

    public void ReplaceLines(IEnumerable<(int AccountId, string Description, decimal Quantity, decimal UnitPrice)> lines)
    {
        EnsureDraft();
        Guard.AgainstNull(lines);

        _lines.Clear();

        var lineNumber = 1;
        foreach (var line in lines)
        {
            _lines.Add(new VendorBillLine(lineNumber, line.AccountId, line.Description, line.Quantity, line.UnitPrice));
            lineNumber++;
        }

        Guard.AgainstBrokenRule(_lines.Count == 0, "A bill requires at least one line.");
        SetTotal(_lines.Sum(line => line.Amount));
    }
}
