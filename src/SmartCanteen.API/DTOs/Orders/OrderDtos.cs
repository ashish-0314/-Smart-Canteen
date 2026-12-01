using System.ComponentModel.DataAnnotations;

namespace SmartCanteen.API.DTOs.Orders;

public sealed class CreateOrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int FoodItemId { get; init; }

    [Range(1, 20)]
    public int Quantity { get; init; }

    [StringLength(500)]
    public string? Customization { get; init; }
}

public sealed class CreateOrderRequest
{
    [Required, StringLength(20)]
    public required string OrderType { get; init; }

    public DateTimeOffset? PickupTime { get; init; }

    [StringLength(2048)]
    public string? TableSessionToken { get; init; }

    [StringLength(120)]
    public string? GuestName { get; init; }

    [StringLength(500)]
    public string? CustomerNote { get; init; }

    [Required]
    public required IReadOnlyList<CreateOrderItemRequest> Items { get; init; }
}

public sealed record OrderItemResponse(
    int OrderItemId,
    int FoodItemId,
    string FoodItemName,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal,
    int PreparationTimeMinutes,
    string? Customization);

public sealed record OrderResponse(
    Guid OrderId,
    string OrderNumber,
    Guid? UserId,
    int? TableId,
    string? TableNumber,
    string? GuestName,
    string? GuestAccessToken,
    string? QueueToken,
    string OrderType,
    decimal TotalAmount,
    string OrderStatus,
    string PaymentStatus,
    string PaymentMethod,
    DateTimeOffset? PickupTime,
    DateTimeOffset EstimatedReadyAt,
    string? CustomerNote,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<OrderItemResponse> Items);

public sealed record StaffOrderResponse(
    Guid OrderId,
    string OrderNumber,
    Guid? UserId,
    int? TableId,
    string? TableNumber,
    string? QueueToken,
    bool IsGuestOrder,
    string CustomerName,
    string CustomerEmail,
    string? CustomerPhone,
    string OrderType,
    decimal TotalAmount,
    string OrderStatus,
    string PaymentStatus,
    string PaymentMethod,
    DateTimeOffset? PickupTime,
    DateTimeOffset EstimatedReadyAt,
    string? CustomerNote,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<OrderItemResponse> Items);

public sealed class UpdateOrderStatusRequest
{
    [Required, StringLength(20)]
    public required string Status { get; init; }
}

public sealed class UpdatePaymentStatusRequest
{
    [Required, StringLength(20)]
    public required string PaymentStatus { get; init; }
}

public sealed record OrderQueryFilter(
    string? Status,
    string? OrderType,
    string? Search,
    string? Sort,
    int Limit = 100);

public sealed record OrderOperationalSummaryResponse(
    int PendingCount,
    int AcceptedCount,
    int PreparingCount,
    int ReadyCount,
    int ServedTodayCount,
    int CollectedTodayCount,
    int CancelledTodayCount,
    int ActiveCount,
    int TotalOrdersCount,
    decimal? TodayRevenue,
    decimal? PaidRevenueTotal);
