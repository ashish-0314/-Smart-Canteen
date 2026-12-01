using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartCanteen.API.DTOs.Payments;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/payments")]
public sealed class PaymentsController(IPaymentService paymentService) : ControllerBase
{
    private const string GuestTokenHeader = "X-Guest-Order-Token";

    [HttpPost("create")]
    [EnableRateLimiting("Payment")]
    public async Task<ActionResult<PaymentIntentResponse>> Create(
        CreatePaymentRequest request,
        CancellationToken cancellationToken)
    {
        var (isAuthenticated, userId, guestToken) = ResolveActor();
        if (!isAuthenticated && string.IsNullOrWhiteSpace(guestToken))
        {
            return Unauthorized();
        }

        var intent = await paymentService.CreatePaymentIntentAsync(
            userId,
            guestToken,
            request,
            isAuthenticated && User.IsInRole(AppRoles.Admin),
            cancellationToken);
        return Created($"/api/payments/order/{request.OrderId}", intent);
    }

    [HttpPost("verify")]
    [EnableRateLimiting("Payment")]
    public async Task<ActionResult<PaymentResponse>> Verify(
        VerifyPaymentRequest request,
        CancellationToken cancellationToken)
    {
        var (isAuthenticated, userId, guestToken) = ResolveActor();
        if (!isAuthenticated && string.IsNullOrWhiteSpace(guestToken))
        {
            return Unauthorized();
        }

        return Ok(await paymentService.VerifyPaymentAsync(
            userId,
            guestToken,
            request,
            isAuthenticated && User.IsInRole(AppRoles.Admin),
            cancellationToken));
    }

    [HttpGet("order/{orderId:guid}")]
    public async Task<ActionResult<IReadOnlyList<PaymentResponse>>> ByOrder(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var (isAuthenticated, userId, guestToken) = ResolveActor();
        if (!isAuthenticated && string.IsNullOrWhiteSpace(guestToken))
        {
            return Unauthorized();
        }

        var canReadAny = isAuthenticated && (
            User.IsInRole(AppRoles.Admin)
            || User.IsInRole(AppRoles.CanteenStaff));
        return Ok(await paymentService.GetOrderPaymentsAsync(
            userId,
            guestToken,
            orderId,
            canReadAny,
            cancellationToken));
    }

    private (bool IsAuthenticated, Guid? UserId, string? GuestToken) ResolveActor()
    {
        var isAuthenticated = User.Identity?.IsAuthenticated == true;
        Guid? userId = null;
        if (isAuthenticated)
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            userId = Guid.TryParse(value, out var parsed)
                ? parsed
                : throw new ApiException(StatusCodes.Status401Unauthorized, "The access token is missing a valid user identifier.");
        }

        var guestToken = Request.Headers.TryGetValue(GuestTokenHeader, out var values)
            ? values.ToString().Trim()
            : null;

        return (isAuthenticated, userId, guestToken);
    }
}
