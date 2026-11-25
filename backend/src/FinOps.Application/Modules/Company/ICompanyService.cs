using FinOps.Application.Modules.Company.Dtos;

namespace FinOps.Application.Modules.Company;

public interface ICompanyService
{
    Task<CompanyDto> GetAsync(CancellationToken cancellationToken);

    Task<CompanyDto> UpdateAsync(UpdateCompanyRequest request, CancellationToken cancellationToken);

    /// <summary>The company every record belongs to. Single-company MVP, resolved once per request.</summary>
    Task<int> GetCompanyIdAsync(CancellationToken cancellationToken);
}
