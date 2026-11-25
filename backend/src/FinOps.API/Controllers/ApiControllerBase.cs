using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

/// <summary>
/// Base for every controller: authenticated by default, so a new endpoint is never accidentally
/// public. Anonymous access is opted into explicitly with [AllowAnonymous].
/// </summary>
[ApiController]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
public abstract class ApiControllerBase : ControllerBase
{
    protected CancellationToken RequestCancelled
    {
        get { return HttpContext.RequestAborted; }
    }
}
