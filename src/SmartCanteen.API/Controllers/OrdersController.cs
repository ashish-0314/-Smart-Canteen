using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartCanteen.API.DTOs.Orders;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Controllers;

[ApiController]
[Authorize(Roles = AppRoles.Customer + "," + AppRoles.Admin)]
[Route("api/orders")]
public sealed class OrdersController(IOrderService orderService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<OrderResponse>> Create(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var order = await orderService.CreateAsync(GetUserId(), request, cancellationToken);
        return Created($"/api/orders/{order.OrderId}", order);
    }

    [HttpGet("my")]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> Mine(CancellationToken cancellationToken) =>
        Ok(await orderService.GetMineAsync(GetUserId(), cancellationToken));

    [HttpGet("{orderId:guid}")]
    public async Task<ActionResult<OrderResponse>> Get(Guid orderId, CancellationToken cancellationToken) =>
        Ok(await orderService.GetAsync(GetUserId(), orderId, User.IsInRole(AppRoles.Admin), cancellationToken));

    [HttpPost("{orderId:guid}/cancel")]
    public async Task<ActionResult<OrderResponse>> Cancel(Guid orderId, CancellationToken cancellationToken) =>
        Ok(await orderService.CancelAsync(GetUserId(), orderId, User.IsInRole(AppRoles.Admin), cancellationToken));

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId)
            ? userId
            : throw new ApiException(StatusCodes.Status401Unauthorized, "The access token is missing a valid user identifier.");
    }
}
