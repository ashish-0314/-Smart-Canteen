using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Data;
using SmartCanteen.API.DTOs.Orders;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Models;

namespace SmartCanteen.API.Services;

public sealed class OrderService(ApplicationDbContext dbContext, TimeProvider timeProvider) : IOrderService
{
    public async Task<OrderResponse> CreateAsync(
        Guid userId,
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Items.Count is < 1 or > 30)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "An order must contain between 1 and 30 items.");
        }

        if (request.Items.Select(item => item.FoodItemId).Distinct().Count() != request.Items.Count)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Each food item may appear only once in an order.");
        }

        var now = timeProvider.GetUtcNow();
        var orderType = NormalizeOrderType(request.OrderType);
        var pickupTime = ValidatePickupTime(orderType, request.PickupTime, now);
        var foodItemIds = request.Items.Select(item => item.FoodItemId).ToArray();
        var foodItems = await dbContext.FoodItems
            .AsNoTracking()
            .Where(item => foodItemIds.Contains(item.FoodItemId) && item.IsActive && item.IsAvailable)
            .ToDictionaryAsync(item => item.FoodItemId, cancellationToken);

        if (foodItems.Count != foodItemIds.Length)
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                "One or more selected food items are unavailable.",
                "Refresh the menu and update your cart before placing the order.");
        }

        var orderItems = request.Items.Select(requestItem =>
        {
            var foodItem = foodItems[requestItem.FoodItemId];
            return new OrderItem
            {
                FoodItemId = foodItem.FoodItemId,
                FoodItemName = foodItem.Name,
                Quantity = requestItem.Quantity,
                UnitPrice = foodItem.Price,
                Subtotal = foodItem.Price * requestItem.Quantity,
                PreparationTimeMinutes = foodItem.PreparationTimeMinutes,
                Customization = NormalizeOptional(requestItem.Customization)
            };
        }).ToList();

        var preparationMinutes = orderItems.Max(item => item.PreparationTimeMinutes);
        var estimatedReadyAt = orderType == OrderTypes.PreOrder
            ? pickupTime!.Value
            : now.AddMinutes(preparationMinutes);

        var order = new Order
        {
            OrderNumber = $"SC-{now:yyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            UserId = userId,
            OrderType = orderType,
            TotalAmount = orderItems.Sum(item => item.Subtotal),
            OrderStatus = OrderStatuses.Pending,
            PaymentStatus = PaymentStatuses.Pending,
            PaymentMethod = PaymentMethods.PayAtCounter,
            PickupTime = pickupTime,
            EstimatedReadyAt = estimatedReadyAt,
            CustomerNote = NormalizeOptional(request.CustomerNote),
            CreatedAt = now,
            UpdatedAt = now,
            Items = orderItems
        };

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(order);
    }

    public async Task<IReadOnlyList<OrderResponse>> GetMineAsync(Guid userId, CancellationToken cancellationToken) =>
        (await dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Where(order => order.UserId == userId)
            .OrderByDescending(order => order.CreatedAt)
            .Take(100)
            .ToListAsync(cancellationToken))
        .Select(Map)
        .ToList();

    public async Task<OrderResponse> GetAsync(
        Guid userId,
        Guid orderId,
        bool canReadAny,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders
            .AsNoTracking()
            .Include(candidate => candidate.Items)
            .SingleOrDefaultAsync(
                candidate => candidate.OrderId == orderId && (canReadAny || candidate.UserId == userId),
                cancellationToken);
        return order is null
            ? throw new ApiException(StatusCodes.Status404NotFound, "Order was not found.")
            : Map(order);
    }

    public async Task<OrderResponse> CancelAsync(
        Guid userId,
        Guid orderId,
        bool canManageAny,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders
            .Include(candidate => candidate.Items)
            .SingleOrDefaultAsync(
                candidate => candidate.OrderId == orderId && (canManageAny || candidate.UserId == userId),
                cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Order was not found.");

        if (order.OrderStatus != OrderStatuses.Pending)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                "This order can no longer be cancelled.",
                "Only pending orders may be cancelled.");
        }

        order.OrderStatus = OrderStatuses.Cancelled;
        order.UpdatedAt = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(order);
    }

    private static string NormalizeOrderType(string value)
    {
        if (value.Equals(OrderTypes.Takeaway, StringComparison.OrdinalIgnoreCase)) return OrderTypes.Takeaway;
        if (value.Equals(OrderTypes.PreOrder, StringComparison.OrdinalIgnoreCase)) return OrderTypes.PreOrder;
        throw new ApiException(StatusCodes.Status400BadRequest, "Order type must be Takeaway or PreOrder.");
    }

    private static DateTimeOffset? ValidatePickupTime(
        string orderType,
        DateTimeOffset? pickupTime,
        DateTimeOffset now)
    {
        if (orderType == OrderTypes.Takeaway)
        {
            return null;
        }

        if (pickupTime is null)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Choose a pickup time for a pre-order.");
        }

        if (pickupTime < now.AddMinutes(15) || pickupTime > now.AddDays(7))
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                "Pickup time is outside the allowed range.",
                "Choose a pickup time between 15 minutes and 7 days from now.");
        }

        return pickupTime;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static OrderResponse Map(Order order) => new(
        order.OrderId,
        order.OrderNumber,
        order.UserId,
        order.OrderType,
        order.TotalAmount,
        order.OrderStatus,
        order.PaymentStatus,
        order.PaymentMethod,
        order.PickupTime,
        order.EstimatedReadyAt,
        order.CustomerNote,
        order.CreatedAt,
        order.UpdatedAt,
        order.Items
            .OrderBy(item => item.OrderItemId)
            .Select(item => new OrderItemResponse(
                item.OrderItemId,
                item.FoodItemId,
                item.FoodItemName,
                item.Quantity,
                item.UnitPrice,
                item.Subtotal,
                item.PreparationTimeMinutes,
                item.Customization))
            .ToList());
}
