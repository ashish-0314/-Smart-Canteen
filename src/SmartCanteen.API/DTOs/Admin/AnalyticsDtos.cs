namespace SmartCanteen.API.DTOs.Admin;

public sealed record DailySalesPoint(
    string Date,
    int OrderCount,
    decimal Revenue,
    decimal PaidRevenue);

public sealed record OrderTypeStat(
    string OrderType,
    int Count,
    decimal Revenue);

public sealed record OrderStatusStat(
    string Status,
    int Count);

public sealed record PopularItemStat(
    int FoodItemId,
    string FoodItemName,
    int TotalQuantity,
    decimal TotalRevenue,
    int OrderCount);

public sealed record RecentOrderStat(
    Guid OrderId,
    string OrderNumber,
    string CustomerName,
    string OrderType,
    string? TableNumber,
    string OrderStatus,
    string PaymentStatus,
    decimal TotalAmount,
    DateTimeOffset CreatedAt);

public sealed record AdminAnalyticsResponse(
    int Days,
    int TotalCustomers,
    int TotalStaff,
    int TotalOrders,
    int PendingOrders,
    int ActiveOrders,
    int CompletedOrders,
    int CancelledOrders,
    decimal TotalRevenue,
    decimal PaidRevenue,
    decimal AverageOrderValue,
    IReadOnlyList<DailySalesPoint> DailySales,
    IReadOnlyList<OrderTypeStat> OrderTypeBreakdown,
    IReadOnlyList<OrderStatusStat> OrderStatusBreakdown,
    IReadOnlyList<PopularItemStat> PopularItems,
    IReadOnlyList<RecentOrderStat> RecentOrders);
