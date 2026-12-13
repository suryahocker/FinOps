using FinOps.Application.Common.Abstractions;
using FinOps.Application.Common.Extensions;
using FinOps.Application.Modules.Company;
using FinOps.Application.Modules.Parties.Dtos;
using FinOps.Domain.Payables;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Parties;

/// <summary>
/// Vendor master data (FR-AP-001). Mirrors the customer service, including the rule that a
/// vendor with open bills cannot be deactivated.
/// </summary>
internal sealed class VendorService : IVendorService
{
    private const int LookupResultLimit = 20;

    private readonly IAppDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICompanyService _companyService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public VendorService(
        IAppDbContext dbContext,
        IUnitOfWork unitOfWork,
        ICompanyService companyService,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
        _companyService = companyService;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<PagedResult<VendorListItemDto>> ListAsync(
        PartyListQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var filtered = _dbContext.Vendors
            .AsNoTracking()
            .WhereIfHasText(
                query.Search,
                search => vendor => vendor.VendorCode.Contains(search) || vendor.Name.Contains(search))
            .WhereIf(query.IsActive.HasValue, vendor => vendor.IsActive == query.IsActive!.Value);

        return await filtered
            .OrderBy(vendor => vendor.VendorCode)
            .Select(vendor => new VendorListItemDto(
                vendor.Id,
                vendor.VendorCode,
                vendor.Name,
                vendor.PaymentTermDays,
                vendor.Contact.Email,
                vendor.IsActive,
                _dbContext.VendorBills
                    .Where(bill => bill.VendorId == vendor.Id
                        && bill.Status != DocumentStatus.Draft
                        && bill.Status != DocumentStatus.Voided)
                    .Sum(bill => bill.TotalAmount - bill.AllocatedAmount)))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task<VendorDto> GetAsync(int vendorId, CancellationToken cancellationToken)
    {
        var vendor = await _dbContext.Vendors
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == vendorId, cancellationToken);

        return Guard.AgainstMissingEntity(vendor, "Vendor", vendorId).ToDto();
    }

    public async Task<VendorDto> CreateAsync(SaveVendorRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var companyId = await _companyService.GetCompanyIdAsync(cancellationToken);
        await EnsureCodeIsFreeAsync(companyId, request.VendorCode, excludedId: null, cancellationToken);

        var vendor = new Vendor(companyId, request.VendorCode, request.Name, request.PaymentTermDays);
        vendor.Update(
            request.Name,
            request.PaymentTermDays,
            request.Contact.ToContactDetails(),
            request.Contact.ToPostalAddress());

        await _unitOfWork.Repository<Vendor>().AddAsync(vendor, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return vendor.ToDto();
    }

    public async Task<VendorDto> UpdateAsync(
        int vendorId,
        SaveVendorRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var vendor = await _unitOfWork.Repository<Vendor>().GetRequiredAsync(vendorId, cancellationToken);
        await EnsureCodeIsFreeAsync(vendor.CompanyId, request.VendorCode, vendorId, cancellationToken);

        vendor.Update(
            request.Name,
            request.PaymentTermDays,
            request.Contact.ToContactDetails(),
            request.Contact.ToPostalAddress());

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return vendor.ToDto();
    }

    public async Task<VendorDto> SetActiveAsync(int vendorId, bool isActive, CancellationToken cancellationToken)
    {
        var vendor = await _unitOfWork.Repository<Vendor>().GetRequiredAsync(vendorId, cancellationToken);

        if (isActive)
        {
            vendor.Activate();
        }
        else
        {
            await EnsureNoOpenBillsAsync(vendor, cancellationToken);
            vendor.Deactivate();
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return vendor.ToDto();
    }

    public async Task<IReadOnlyList<LookupItem>> LookupAsync(string? search, CancellationToken cancellationToken)
    {
        return await _dbContext.Vendors
            .AsNoTracking()
            .Where(vendor => vendor.IsActive)
            .WhereIfHasText(
                search,
                text => vendor => vendor.VendorCode.Contains(text) || vendor.Name.Contains(text))
            .OrderBy(vendor => vendor.VendorCode)
            .Take(LookupResultLimit)
            .Select(vendor => new LookupItem(vendor.Id, vendor.VendorCode, vendor.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OpenDocumentDto>> GetOpenBillsAsync(
        int vendorId,
        CancellationToken cancellationToken)
    {
        var today = _dateTimeProvider.Today;

        return await OpenBills(vendorId)
            .OrderBy(bill => bill.DueDate)
            .Select(bill => new OpenDocumentDto(
                bill.Id,
                bill.DocumentNumber,
                bill.DocumentDate,
                bill.DueDate,
                bill.TotalAmount,
                bill.AllocatedAmount,
                bill.TotalAmount - bill.AllocatedAmount,
                bill.DueDate < today))
            .ToListAsync(cancellationToken);
    }

    public async Task<PartyBalanceDto> GetBalanceAsync(int vendorId, CancellationToken cancellationToken)
    {
        var vendor = await _dbContext.Vendors
            .AsNoTracking()
            .Where(candidate => candidate.Id == vendorId)
            .Select(candidate => new { candidate.Id, candidate.VendorCode, candidate.Name })
            .FirstOrDefaultAsync(cancellationToken);

        var resolved = Guard.AgainstMissingEntity(vendor, "Vendor", vendorId);
        var today = _dateTimeProvider.Today;

        var totals = await OpenBills(vendorId)
            .GroupBy(bill => 1)
            .Select(group => new
            {
                Outstanding = group.Sum(bill => bill.TotalAmount - bill.AllocatedAmount),
                Overdue = group
                    .Where(bill => bill.DueDate < today)
                    .Sum(bill => bill.TotalAmount - bill.AllocatedAmount),
                Count = group.Count()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return new PartyBalanceDto(
            resolved.Id,
            resolved.VendorCode,
            resolved.Name,
            totals?.Outstanding ?? 0m,
            totals?.Overdue ?? 0m,
            totals?.Count ?? 0);
    }

    private IQueryable<VendorBill> OpenBills(int vendorId)
    {
        return _dbContext.VendorBills
            .AsNoTracking()
            .Where(bill => bill.VendorId == vendorId
                && (bill.Status == DocumentStatus.Issued || bill.Status == DocumentStatus.PartiallyPaid)
                && bill.TotalAmount > bill.AllocatedAmount);
    }

    private async Task EnsureCodeIsFreeAsync(
        int companyId,
        string vendorCode,
        int? excludedId,
        CancellationToken cancellationToken)
    {
        var normalizedCode = Guard.AgainstNullOrWhiteSpace(vendorCode).ToUpperInvariant();

        var isTaken = await _dbContext.Vendors
            .AsNoTracking()
            .AnyAsync(
                vendor => vendor.CompanyId == companyId
                    && vendor.VendorCode == normalizedCode
                    && (excludedId == null || vendor.Id != excludedId),
                cancellationToken);

        Guard.AgainstConflict(isTaken, ErrorMessages.For(ErrorMessages.AccountCodeInUse, normalizedCode));
    }

    private async Task EnsureNoOpenBillsAsync(Vendor vendor, CancellationToken cancellationToken)
    {
        var hasOpenBills = await OpenBills(vendor.Id).AnyAsync(cancellationToken);

        Guard.AgainstConflict(
            hasOpenBills,
            ErrorMessages.For(ErrorMessages.PartyHasOpenDocuments, vendor.DisplayName));
    }
}
