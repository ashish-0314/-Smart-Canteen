using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Data;
using SmartCanteen.API.DTOs.Payments;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Models;

namespace SmartCanteen.API.Services;

public sealed class PaymentService(
    ApplicationDbContext dbContext,
    IPaymentProvider paymentProvider,
    ITableTokenService tableTokenService,
    IOrderRealtimeNotifier realtimeNotifier,
    INotificationService notificationService,
    TimeProvider timeProvider) : IPaymentService
{
    public async Task<PaymentIntentResponse> CreatePaymentIntentAsync(
        Guid? userId,
        string? guestAccessToken,
        CreatePaymentRequest request,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.OrderId == request.OrderId, cancellationToken);

        if (order is null || !HasOrderAccess(order, userId, guestAccessToken, isAdmin))
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Order was not found.");
        }

        if (order.OrderStatus == OrderStatuses.Cancelled)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                "Cancelled orders cannot be paid.");
        }

        if (order.PaymentStatus == PaymentStatuses.Paid)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                "This order has already been paid.");
        }

        var now = timeProvider.GetUtcNow();
        var paymentId = Guid.NewGuid();
        var gatewayOrder = paymentProvider.CreateGatewayOrder(paymentId, order.TotalAmount);

        var payment = new Payment
        {
            PaymentId = paymentId,
            OrderId = order.OrderId,
            Amount = order.TotalAmount,
            PaymentMethod = PaymentMethods.MockOnline,
            PaymentStatus = PaymentStatuses.Pending,
            Provider = gatewayOrder.ProviderName,
            ProviderOrderId = gatewayOrder.ProviderOrderId,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Payments.Add(payment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new PaymentIntentResponse(
            Map(payment),
            "INR",
            gatewayOrder.ApproveSignature,
            gatewayOrder.FailSignature);
    }

    public async Task<PaymentResponse> VerifyPaymentAsync(
        Guid? userId,
        string? guestAccessToken,
        VerifyPaymentRequest request,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var outcome = NormalizeOutcome(request.Outcome);
        var payment = await dbContext.Payments
            .Include(candidate => candidate.Order)
                .ThenInclude(order => order.QueueEntry)
            .SingleOrDefaultAsync(candidate => candidate.PaymentId == request.PaymentId, cancellationToken);

        if (payment is null || !HasOrderAccess(payment.Order, userId, guestAccessToken, isAdmin))
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Payment was not found.");
        }

        if (payment.Order.OrderStatus == OrderStatuses.Cancelled)
        {
            throw new ApiException(StatusCodes.Status409Conflict, "Cancelled orders cannot be verified for payment.");
        }

        if (payment.PaymentStatus is PaymentStatuses.Paid or PaymentStatuses.Refunded)
        {
            throw new ApiException(StatusCodes.Status409Conflict, $"This payment is already {payment.PaymentStatus}.");
        }

        if (payment.Order.PaymentStatus == PaymentStatuses.Paid && outcome == PaymentStatuses.Paid)
        {
            throw new ApiException(StatusCodes.Status409Conflict, "This order has already been paid.");
        }

        if (!string.Equals(payment.ProviderOrderId, request.ProviderOrderId.Trim(), StringComparison.Ordinal)
            || !paymentProvider.VerifySignature(
                payment.PaymentId,
                payment.ProviderOrderId ?? string.Empty,
                payment.Amount,
                outcome,
                request.Signature))
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                "Payment verification signature is invalid.",
                "Online payments can only be confirmed with a valid signed gateway verification.");
        }

        var now = timeProvider.GetUtcNow();
        payment.PaymentStatus = outcome;
        payment.UpdatedAt = now;

        if (outcome == PaymentStatuses.Paid)
        {
            payment.TransactionReference = paymentProvider.CreateTransactionReference(payment.PaymentId);
            payment.Order.PaymentMethod = PaymentMethods.MockOnline;
            payment.Order.PaymentStatus = PaymentStatuses.Paid;
            payment.Order.UpdatedAt = now;
        }
        else if (payment.Order.PaymentStatus != PaymentStatuses.Paid)
        {
            payment.Order.PaymentStatus = PaymentStatuses.Failed;
            payment.Order.UpdatedAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (payment.Order.UserId.HasValue)
        {
            var note = outcome == PaymentStatuses.Paid
                ? $"Payment of ₹{payment.Amount:F2} confirmed for order {payment.Order.OrderNumber}."
                : $"Online payment failed for order {payment.Order.OrderNumber}. You can retry or pay at the counter.";
            await notificationService.CreateForOrderAsync(payment.Order.UserId, payment.OrderId, note, cancellationToken);
        }

        await realtimeNotifier.NotifyPaymentStatusChangedAsync(payment.Order, cancellationToken);
        return Map(payment);
    }

    public async Task<IReadOnlyList<PaymentResponse>> GetOrderPaymentsAsync(
        Guid? userId,
        string? guestAccessToken,
        Guid orderId,
        bool canReadAny,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.OrderId == orderId, cancellationToken);

        if (order is null || !HasOrderAccess(order, userId, guestAccessToken, canReadAny))
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Order was not found.");
        }

        return (await dbContext.Payments
            .AsNoTracking()
            .Where(payment => payment.OrderId == orderId)
            .OrderByDescending(payment => payment.CreatedAt)
            .Take(20)
            .ToListAsync(cancellationToken))
            .Select(Map)
            .ToList();
    }

    private bool HasOrderAccess(Order order, Guid? userId, string? guestAccessToken, bool canManageAny)
    {
        if (canManageAny) return true;
        if (userId.HasValue && order.UserId == userId.Value) return true;
        return !string.IsNullOrWhiteSpace(guestAccessToken)
            && order.GuestAccessTokenHash is not null
            && tableTokenService.VerifyTokenHash(guestAccessToken, order.GuestAccessTokenHash);
    }

    private static string NormalizeOutcome(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.Equals(PaymentStatuses.Paid, StringComparison.OrdinalIgnoreCase)) return PaymentStatuses.Paid;
        if (trimmed.Equals(PaymentStatuses.Failed, StringComparison.OrdinalIgnoreCase)) return PaymentStatuses.Failed;
        throw new ApiException(StatusCodes.Status400BadRequest, "Payment verification outcome must be Paid or Failed.");
    }

    private static PaymentResponse Map(Payment payment) => new(
        payment.PaymentId,
        payment.OrderId,
        payment.Amount,
        payment.PaymentMethod,
        payment.PaymentStatus,
        payment.Provider,
        payment.ProviderOrderId,
        payment.TransactionReference,
        payment.CreatedAt,
        payment.UpdatedAt);
}
