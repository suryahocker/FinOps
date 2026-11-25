using FinOps.Application.Modules.Audit;
using FinOps.Application.Modules.Audit.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

/// <summary>
/// Read-only audit history. There is no write endpoint anywhere in the API (FR-AUD-002).
/// </summary>
[Route(ApiRoutes.AuditLogs.Controller)]
[Authorize(Roles = ApplicationRoles.Admin + "," + ApplicationRoles.Controller + "," + ApplicationRoles.Viewer)]
public sealed class AuditLogsController : ApiControllerBase
{
    private readonly IAuditLogService _auditLogService;

    public AuditLogsController(IAuditLogService auditLogService) => _auditLogService = auditLogService;

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AuditLogDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AuditLogDto>>> ListAsync([FromQuery] AuditLogQuery query)
    {
        return Ok(await _auditLogService.ListAsync(query, RequestCancelled));
    }
}
