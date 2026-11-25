using FinOps.Application.Modules.Auth;
using FinOps.Application.Modules.Auth.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

[Route(ApiRoutes.Auth.Controller)]
public sealed class AuthController : ApiControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService) => _authService = authService;

    [HttpPost(ApiRoutes.Auth.Login)]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<LoginResponse>> LoginAsync(LoginRequest request)
    {
        return Ok(await _authService.LoginAsync(request, RequestCancelled));
    }

    [HttpGet(ApiRoutes.Auth.Me)]
    [ProducesResponseType(typeof(CurrentUserDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CurrentUserDto>> GetCurrentUserAsync()
    {
        return Ok(await _authService.GetCurrentUserAsync(RequestCancelled));
    }

    [HttpPost(ApiRoutes.Auth.ChangePassword)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePasswordAsync(ChangePasswordRequest request)
    {
        await _authService.ChangePasswordAsync(request, RequestCancelled);
        return NoContent();
    }

    [HttpPost(ApiRoutes.Auth.Logout)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LogoutAsync()
    {
        await _authService.LogoutAsync(RequestCancelled);
        return NoContent();
    }
}
