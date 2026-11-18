using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Controllers;

[ApiController]
[Route("api/system")]
public sealed class SystemController(IHostEnvironment environment) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<SystemStatusResponse>(StatusCodes.Status200OK)]
    public ActionResult<SystemStatusResponse> GetStatus() => Ok(new SystemStatusResponse(
        Service: "Smart Canteen API",
        Status: "online",
        Environment: environment.EnvironmentName,
        UtcTime: DateTimeOffset.UtcNow));

    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet("admin-access")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult VerifyAdminAccess() => NoContent();
}

public sealed record SystemStatusResponse(
    string Service,
    string Status,
    string Environment,
    DateTimeOffset UtcTime);
