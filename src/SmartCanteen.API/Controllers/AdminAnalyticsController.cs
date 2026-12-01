using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartCanteen.API.DTOs.Admin;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Controllers;

[ApiController]
[Authorize(Roles = AppRoles.Admin)]
[Route("api/admin/analytics")]
public sealed class AdminAnalyticsController(IAdminAnalyticsService analyticsService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AdminAnalyticsResponse>> Get(
        [FromQuery] int days = 14,
        CancellationToken cancellationToken = default) =>
        Ok(await analyticsService.GetAnalyticsAsync(days, cancellationToken));
}
