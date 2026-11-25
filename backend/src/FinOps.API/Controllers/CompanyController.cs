using FinOps.Application.Modules.Company;
using FinOps.Application.Modules.Company.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

[Route(ApiRoutes.Company.Controller)]
public sealed class CompanyController : ApiControllerBase
{
    private readonly ICompanyService _companyService;

    public CompanyController(ICompanyService companyService) => _companyService = companyService;

    [HttpGet]
    [ProducesResponseType(typeof(CompanyDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CompanyDto>> GetAsync()
    {
        return Ok(await _companyService.GetAsync(RequestCancelled));
    }

    [HttpPut]
    [Authorize(Roles = ApplicationRoles.Admin)]
    [ProducesResponseType(typeof(CompanyDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CompanyDto>> UpdateAsync(UpdateCompanyRequest request)
    {
        return Ok(await _companyService.UpdateAsync(request, RequestCancelled));
    }
}
