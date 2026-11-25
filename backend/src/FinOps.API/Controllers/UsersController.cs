using FinOps.Application.Modules.Users;
using FinOps.Application.Modules.Users.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

[Route(ApiRoutes.Users.Controller)]
[Authorize(Roles = ApplicationRoles.Admin)]
public sealed class UsersController : ApiControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService) => _userService = userService;

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<UserDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<UserDto>>> ListAsync([FromQuery] UserListQuery query)
    {
        return Ok(await _userService.ListAsync(query, RequestCancelled));
    }

    [HttpGet(ApiRoutes.Users.ById)]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> GetAsync(string id)
    {
        return Ok(await _userService.GetAsync(id, RequestCancelled));
    }

    [HttpPost]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<UserDto>> CreateAsync(CreateUserRequest request)
    {
        var created = await _userService.CreateAsync(request, RequestCancelled);
        return CreatedAtAction(nameof(GetAsync), new { id = created.Id }, created);
    }

    [HttpPut(ApiRoutes.Users.ById)]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDto>> UpdateAsync(string id, UpdateUserRequest request)
    {
        return Ok(await _userService.UpdateAsync(id, request, RequestCancelled));
    }

    [HttpPut(ApiRoutes.Users.Roles)]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDto>> SetRolesAsync(string id, SetUserRolesRequest request)
    {
        return Ok(await _userService.SetRolesAsync(id, request, RequestCancelled));
    }

    [HttpPost(ApiRoutes.Users.Activate)]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDto>> ActivateAsync(string id)
    {
        return Ok(await _userService.SetActiveAsync(id, isActive: true, RequestCancelled));
    }

    [HttpPost(ApiRoutes.Users.Deactivate)]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDto>> DeactivateAsync(string id)
    {
        return Ok(await _userService.SetActiveAsync(id, isActive: false, RequestCancelled));
    }

    /// <summary>Administrator password reset, which replaces the forgot-password flow (decision A-1).</summary>
    [HttpPost(ApiRoutes.Users.ResetPassword)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPasswordAsync(string id, ResetUserPasswordRequest request)
    {
        await _userService.ResetPasswordAsync(id, request, RequestCancelled);
        return NoContent();
    }
}

[Route(ApiRoutes.Users.RoleList)]
[Authorize(Roles = ApplicationRoles.Admin)]
public sealed class RolesController : ApiControllerBase
{
    private readonly IUserService _userService;

    public RolesController(IUserService userService) => _userService = userService;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<string>> List()
    {
        return Ok(_userService.GetAssignableRoles());
    }
}
