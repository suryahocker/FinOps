using FinOps.Application.Common.Abstractions;
using FinOps.Application.Common.Extensions;
using FinOps.Application.Modules.Company;
using FinOps.Application.Modules.Parties.Dtos;
using FinOps.Domain.Receivables;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Parties;

/// <summary>
/// Customer master data (FR-AR-001). A customer that still has open invoices cannot be
/// deactivated, so receivables can never point at an unusable party.
/// </summary>
internal sealed class CustomerService : ICustomerService
{
    private const int LookupResultLimit = 20;

    private readonly IAppDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICompanyService _companyService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CustomerService(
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

    public async Task<PagedResult<CustomerListItemDto>> ListAsync(
        PartyListQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var filtered = _dbContext.Customers
            .AsNoTracking()
            .WhereIfHasText(
                query.Search,
                search => customer => customer.CustomerCode.Contains(search) || customer.Name.Contains(search))
            .WhereIf(query.IsActive.HasValue, customer => customer.IsActive == query.IsActive!.Value);

        // The outstanding total is summed in the database with a correlated subquery, so the
        // list never loads invoices to add them up in memory.
        return await filtered
            .OrderBy(customer => customer.CustomerCode)
            .Select(customer => new CustomerListItemDto(
                customer.Id,
                customer.CustomerCode,
                customer.Name,
                customer.PaymentTermDays,
                customer.Contact.Email,
                customer.IsActive,
                _dbContext.CustomerInvoices
                    .Where(invoice => invoice.CustomerId == customer.Id
                        && invoice.Status != DocumentStatus.Draft
                        && invoice.Status != DocumentStatus.Voided)
                    .Sum(invoice => invoice.TotalAmount - invoice.AllocatedAmount)))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task<CustomerDto> GetAsync(int customerId, CancellationToken cancellationToken)
    {
        var customer = await _dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == customerId, cancellationToken);

        return Guard.AgainstMissingEntity(customer, "Customer", customerId).ToDto();
    }

    public async Task<CustomerDto> CreateAsync(SaveCustomerRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var companyId = await _companyService.GetCompanyIdAsync(cancellationToken);
        await EnsureCodeIsFreeAsync(companyId, request.CustomerCode, excludedId: null, cancellationToken);

        var customer = new Customer(companyId, request.CustomerCode, request.Name, request.PaymentTermDays);
        customer.Update(
            request.Name,
            request.PaymentTermDays,
            request.Contact.ToContactDetails(),
            request.Contact.ToPostalAddress());

        await _unitOfWork.Repository<Customer>().AddAsync(customer, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return customer.ToDto();
    }

    public async Task<CustomerDto> UpdateAsync(
        int customerId,
        SaveCustomerRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var customer = await _unitOfWork.Repository<Customer>().GetRequiredAsync(customerId, cancellationToken);
        await EnsureCodeIsFreeAsync(customer.CompanyId, request.CustomerCode, customerId, cancellationToken);

        customer.Update(
            request.Name,
            request.PaymentTermDays,
            request.Contact.ToContactDetails(),
            request.Contact.ToPostalAddress());

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return customer.ToDto();
    }

    public async Task<CustomerDto> SetActiveAsync(
        int customerId,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var customer = await _unitOfWork.Repository<Customer>().GetRequiredAsync(customerId, cancellationToken);

        if (isActive)
        {
            customer.Activate();
        }
        else
        {
            await EnsureNoOpenInvoicesAsync(customer, cancellationToken);
            customer.Deactivate();
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return customer.ToDto();
    }

    public async Task<IReadOnlyList<LookupItem>> LookupAsync(string? search, CancellationToken cancellationToken)
    {
        return await _dbContext.Customers
            .AsNoTracking()
            .Where(customer => customer.IsActive)
            .WhereIfHasText(
                search,
                text => customer => customer.CustomerCode.Contains(text) || customer.Name.Contains(text))
            .OrderBy(customer => customer.CustomerCode)
            .Take(LookupResultLimit)
            .Select(customer => new LookupItem(customer.Id, customer.CustomerCode, customer.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OpenDocumentDto>> GetOpenInvoicesAsync(
        int customerId,
        CancellationToken cancellationToken)
    {
        var today = _dateTimeProvider.Today;

        return await OpenInvoices(customerId)
            .OrderBy(invoice => invoice.DueDate)
            .Select(invoice => new OpenDocumentDto(
                invoice.Id,
                invoice.DocumentNumber,
                invoice.DocumentDate,
                invoice.DueDate,
                invoice.TotalAmount,
                invoice.AllocatedAmount,
                invoice.TotalAmount - invoice.AllocatedAmount,
                invoice.DueDate < today))
            .ToListAsync(cancellationToken);
    }

    public async Task<PartyBalanceDto> GetBalanceAsync(int customerId, CancellationToken cancellationToken)
    {
        var customer = await _dbContext.Customers
            .AsNoTracking()
            .Where(candidate => candidate.Id == customerId)
            .Select(candidate => new { candidate.Id, candidate.CustomerCode, candidate.Name })
            .FirstOrDefaultAsync(cancellationToken);

        var resolved = Guard.AgainstMissingEntity(customer, "Customer", customerId);
        var today = _dateTimeProvider.Today;

        var totals = await OpenInvoices(customerId)
            .GroupBy(invoice => 1)
            .Select(group => new
            {
                Outstanding = group.Sum(invoice => invoice.TotalAmount - invoice.AllocatedAmount),
                Overdue = group
                    .Where(invoice => invoice.DueDate < today)
                    .Sum(invoice => invoice.TotalAmount - invoice.AllocatedAmount),
                Count = group.Count()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return new PartyBalanceDto(
            resolved.Id,
            resolved.CustomerCode,
            resolved.Name,
            totals?.Outstanding ?? 0m,
            totals?.Overdue ?? 0m,
            totals?.Count ?? 0);
    }

    /// <summary>Issued or part-paid invoices with something still outstanding.</summary>
    private IQueryable<CustomerInvoice> OpenInvoices(int customerId)
    {
        return _dbContext.CustomerInvoices
            .AsNoTracking()
            .Where(invoice => invoice.CustomerId == customerId
                && (invoice.Status == DocumentStatus.Issued || invoice.Status == DocumentStatus.PartiallyPaid)
                && invoice.TotalAmount > invoice.AllocatedAmount);
    }

    private async Task EnsureCodeIsFreeAsync(
        int companyId,
        string customerCode,
        int? excludedId,
        CancellationToken cancellationToken)
    {
        var normalizedCode = Guard.AgainstNullOrWhiteSpace(customerCode).ToUpperInvariant();

        var isTaken = await _dbContext.Customers
            .AsNoTracking()
            .AnyAsync(
                customer => customer.CompanyId == companyId
                    && customer.CustomerCode == normalizedCode
                    && (excludedId == null || customer.Id != excludedId),
                cancellationToken);

        Guard.AgainstConflict(isTaken, ErrorMessages.For(ErrorMessages.AccountCodeInUse, normalizedCode));
    }

    private async Task EnsureNoOpenInvoicesAsync(Customer customer, CancellationToken cancellationToken)
    {
        var hasOpenInvoices = await OpenInvoices(customer.Id).AnyAsync(cancellationToken);

        Guard.AgainstConflict(
            hasOpenInvoices,
            ErrorMessages.For(ErrorMessages.PartyHasOpenDocuments, customer.DisplayName));
    }
}
