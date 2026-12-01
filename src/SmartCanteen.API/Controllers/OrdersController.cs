using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartCanteen.API.DTOs.Orders;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Controllers;

[ApiController]
[Authorize]
[Route("api/orders")]
public sealed class OrdersController(IOrderService orderService) : ControllerBase
{
    private const string GuestTokenHeader = "X-Guest-Order-Token";

    [AllowAnonymous]
    [HttpPost]
    public async Task<ActionResult<OrderResponse>> Create(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        Guid? userId = null;
        if (User.Identity?.IsAuthenticated == true)
        {
            if (!User.IsInRole(AppRoles.Customer) && !User.IsInRole(AppRoles.Admin))
            {
                return Forbid();
            }
            userId = GetUserId();
        }

        var order = await orderService.CreateAsync(userId, request, cancellationToken);
        return Created($"/api/orders/{order.OrderId}", order);
    }

    [HttpGet("my")]
    [Authorize(Roles = AppRoles.Customer + "," + AppRoles.Admin)]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> Mine(CancellationToken cancellationToken) =>
        Ok(await orderService.GetMineAsync(GetUserId(), cancellationToken));

    [HttpGet]
    [Authorize(Roles = AppRoles.Staff)]
    public async Task<ActionResult<IReadOnlyList<StaffOrderResponse>>> ListOperational(
        [FromQuery] string? status,
        [FromQuery] string? orderType,
        [FromQuery] string? search,
        [FromQuery] string? sort,
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default) =>
        Ok(await orderService.GetOperationalOrdersAsync(
            new OrderQueryFilter(status, orderType, search, sort, limit),
            cancellationToken));

    [HttpGet("summary")]
    [Authorize(Roles = AppRoles.Staff)]
    public async Task<ActionResult<OrderOperationalSummaryResponse>> Summary(CancellationToken cancellationToken) =>
        Ok(await orderService.GetOperationalSummaryAsync(User.IsInRole(AppRoles.Admin), cancellationToken));

    [AllowAnonymous]
    [HttpGet("{orderId:guid}")]
    public async Task<ActionResult<OrderResponse>> Get(Guid orderId, CancellationToken cancellationToken)
    {
        var isAuthenticated = User.Identity?.IsAuthenticated == true;
        var guestToken = GetGuestToken();
        if (!isAuthenticated && string.IsNullOrWhiteSpace(guestToken))
        {
            return Unauthorized();
        }

        var userId = isAuthenticated ? GetUserId() : (Guid?)null;
        var canReadAny = isAuthenticated && (
            User.IsInRole(AppRoles.Admin)
            || User.IsInRole(AppRoles.KitchenStaff)
            || User.IsInRole(AppRoles.CanteenStaff));
        return Ok(await orderService.GetAsync(userId, guestToken, orderId, canReadAny, cancellationToken));
    }

    [HttpPut("{orderId:guid}/status")]
    [Authorize(Roles = AppRoles.Staff)]
    public async Task<ActionResult<StaffOrderResponse>> UpdateStatus(
        Guid orderId,
        UpdateOrderStatusRequest request,
        CancellationToken cancellationToken) =>
        Ok(await orderService.UpdateStatusAsync(orderId, GetRole(), request, cancellationToken));

    [HttpPatch("{orderId:guid}/payment-status")]
    [Authorize(Roles = AppRoles.CanteenStaff + "," + AppRoles.Admin)]
    public async Task<ActionResult<StaffOrderResponse>> UpdatePaymentStatus(
        Guid orderId,
        UpdatePaymentStatusRequest request,
        CancellationToken cancellationToken) =>
        Ok(await orderService.UpdatePaymentStatusAsync(orderId, GetRole(), request, cancellationToken));

    [AllowAnonymous]
    [HttpPost("{orderId:guid}/cancel")]
    public async Task<ActionResult<OrderResponse>> Cancel(Guid orderId, CancellationToken cancellationToken)
    {
        var isAuthenticated = User.Identity?.IsAuthenticated == true;
        var guestToken = GetGuestToken();
        if (!isAuthenticated && string.IsNullOrWhiteSpace(guestToken))
        {
            return Unauthorized();
        }

        if (isAuthenticated && !User.IsInRole(AppRoles.Customer) && !User.IsInRole(AppRoles.Admin))
        {
            return Forbid();
        }

        var userId = isAuthenticated ? GetUserId() : (Guid?)null;
        return Ok(await orderService.CancelAsync(userId, guestToken, orderId, isAuthenticated && User.IsInRole(AppRoles.Admin), cancellationToken));
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId)
            ? userId
            : throw new ApiException(StatusCodes.Status401Unauthorized, "The access token is missing a valid user identifier.");
    }

    private string GetRole() =>
        User.FindFirstValue(ClaimTypes.Role)
            ?? throw new ApiException(StatusCodes.Status401Unauthorized, "The access token is missing a valid role.");

    private string? GetGuestToken() =>
        Request.Headers.TryGetValue(GuestTokenHeader, out var values) ? values.ToString().Trim() : null;
}
