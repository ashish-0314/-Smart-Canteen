using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartCanteen.API.DTOs.Queue;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Controllers;

[ApiController]
[Authorize]
[Route("api/queue")]
public sealed class QueueController(IQueueService queueService) : ControllerBase
{
    [HttpGet("my-position")]
    [Authorize(Roles = AppRoles.Customer + "," + AppRoles.Admin)]
    public async Task<ActionResult<IReadOnlyList<QueuePositionResponse>>> MyPosition(CancellationToken cancellationToken) =>
        Ok(await queueService.GetMyQueuePositionsAsync(GetUserId(), cancellationToken));

    [HttpGet("orders/{orderId:guid}")]
    public async Task<ActionResult<QueuePositionResponse>> ByOrder(Guid orderId, CancellationToken cancellationToken)
    {
        var canReadAny = User.IsInRole(AppRoles.Admin)
            || User.IsInRole(AppRoles.KitchenStaff)
            || User.IsInRole(AppRoles.CanteenStaff);
        return Ok(await queueService.GetOrderQueuePositionAsync(GetUserId(), orderId, canReadAny, cancellationToken));
    }

    [HttpGet("active")]
    [Authorize(Roles = AppRoles.Staff)]
    public async Task<ActionResult<IReadOnlyList<QueuePositionResponse>>> Active(CancellationToken cancellationToken) =>
        Ok(await queueService.GetActiveQueueAsync(cancellationToken));

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId)
            ? userId
            : throw new ApiException(StatusCodes.Status401Unauthorized, "The access token is missing a valid user identifier.");
    }
}
