using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartCanteen.API.DTOs.Admin;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Controllers;

[ApiController]
[Authorize(Roles = AppRoles.Admin)]
[Route("api/admin/users")]
public sealed class AdminUsersController(IAdminUserService adminUserService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminUserResponse>>> List(
        [FromQuery] string? role,
        [FromQuery] string? search,
        CancellationToken cancellationToken) =>
        Ok(await adminUserService.GetUsersAsync(role, search, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<AdminUserResponse>> Create(
        CreateStaffUserRequest request,
        CancellationToken cancellationToken)
    {
        var user = await adminUserService.CreateUserAsync(request, cancellationToken);
        return Created($"/api/admin/users/{user.UserId}", user);
    }

    [HttpPatch("{userId:guid}/role")]
    public async Task<ActionResult<AdminUserResponse>> UpdateRole(
        Guid userId,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken) =>
        Ok(await adminUserService.UpdateRoleAsync(GetActorUserId(), userId, request, cancellationToken));

    [HttpPatch("{userId:guid}/status")]
    public async Task<ActionResult<AdminUserResponse>> UpdateStatus(
        Guid userId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken) =>
        Ok(await adminUserService.UpdateStatusAsync(GetActorUserId(), userId, request, cancellationToken));

    private Guid GetActorUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId)
            ? userId
            : throw new ApiException(StatusCodes.Status401Unauthorized, "The access token is missing a valid user identifier.");
    }
}
