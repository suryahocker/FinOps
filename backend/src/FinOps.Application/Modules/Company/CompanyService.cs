using FinOps.Application.Common.Abstractions;
using FinOps.Application.Modules.Company.Dtos;
using FinOps.Shared.Exceptions;
using FinOps.Shared.Messages;
using Microsoft.EntityFrameworkCore;
using CompanyEntity = FinOps.Domain.Organization.Company;

namespace FinOps.Application.Modules.Company;

/// <summary>
/// The single company profile (FR-CFG-001). Behaves as a singleton: there is no create or delete.
/// </summary>
internal sealed class CompanyService : ICompanyService
{
    private readonly IAppDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;

    public CompanyService(IAppDbContext dbContext, IUnitOfWork unitOfWork)
    {
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<CompanyDto> GetAsync(CancellationToken cancellationToken)
    {
        var company = await _dbContext.Companies
            .AsNoTracking()
            .Select(entity => MapToDto(entity))
            .FirstOrDefaultAsync(cancellationToken);

        return company ?? throw new NotFoundException("Company", ErrorMessages.CompanyNotConfigured);
    }

    public async Task<CompanyDto> UpdateAsync(UpdateCompanyRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var company = await _dbContext.Companies.FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Company", ErrorMessages.CompanyNotConfigured);

        company.UpdateProfile(
            request.Name,
            request.LegalName,
            request.TaxId,
            request.Email,
            request.Phone,
            request.FiscalYearStartMonth);

        company.UpdateAddress(
            request.AddressLine1,
            request.AddressLine2,
            request.City,
            request.Region,
            request.PostalCode,
            request.Country);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(company);
    }

    public async Task<int> GetCompanyIdAsync(CancellationToken cancellationToken)
    {
        var companyId = await _dbContext.Companies
            .AsNoTracking()
            .Select(company => company.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return companyId == 0
            ? throw new NotFoundException("Company", ErrorMessages.CompanyNotConfigured)
            : companyId;
    }

    private static CompanyDto MapToDto(CompanyEntity company)
    {
        return new CompanyDto(
            company.Id,
            company.Name,
            company.LegalName,
            company.TaxId,
            company.Email,
            company.Phone,
            company.BaseCurrencyCode,
            company.FiscalYearStartMonth,
            company.AddressLine1,
            company.AddressLine2,
            company.City,
            company.Region,
            company.PostalCode,
            company.Country);
    }
}
