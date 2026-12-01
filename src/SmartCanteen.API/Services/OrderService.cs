using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Data;
using SmartCanteen.API.DTOs.Orders;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Models;
using SmartCanteen.API.Security;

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

    public async Task<IReadOnlyList<StaffOrderResponse>> GetOperationalOrdersAsync(
        OrderQueryFilter filter,
        CancellationToken cancellationToken)
    {
        IQueryable<Order> query = dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Include(order => order.User);

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            var rawStatus = filter.Status.Trim();
            if (rawStatus.Equals("active", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(order =>
                    order.OrderStatus == OrderStatuses.Pending
                    || order.OrderStatus == OrderStatuses.Accepted
                    || order.OrderStatus == OrderStatuses.Preparing
                    || order.OrderStatus == OrderStatuses.Ready);
            }
            else if (rawStatus.Equals("kitchen", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(order =>
                    order.OrderStatus == OrderStatuses.Pending
                    || order.OrderStatus == OrderStatuses.Accepted
                    || order.OrderStatus == OrderStatuses.Preparing);
            }
            else
            {
                var status = NormalizeStatusFilter(rawStatus);
                query = query.Where(order => order.OrderStatus == status);
            }
        }

        if (!string.IsNullOrWhiteSpace(filter.OrderType))
        {
            var orderType = NormalizeOrderType(filter.OrderType.Trim());
            query = query.Where(order => order.OrderType == orderType);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(order =>
                order.OrderNumber.Contains(term)
                || order.User.FullName.Contains(term)
                || order.User.Email.Contains(term));
        }

        var ordered = string.Equals(filter.Sort?.Trim(), "oldest", StringComparison.OrdinalIgnoreCase)
            ? query.OrderBy(order => order.CreatedAt)
            : query.OrderByDescending(order => order.CreatedAt);

        var limit = Math.Clamp(filter.Limit, 1, 200);
        return (await ordered.Take(limit).ToListAsync(cancellationToken))
            .Select(MapStaff)
            .ToList();
    }

    public async Task<OrderOperationalSummaryResponse> GetOperationalSummaryAsync(
        bool includeRevenue,
        CancellationToken cancellationToken)
    {
        var utcToday = new DateTimeOffset(timeProvider.GetUtcNow().UtcDateTime.Date, TimeSpan.Zero);

        var statusCounts = await dbContext.Orders
            .AsNoTracking()
            .GroupBy(order => order.OrderStatus)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(entry => entry.Status, entry => entry.Count, cancellationToken);

        var todayCompletedCounts = await dbContext.Orders
            .AsNoTracking()
            .Where(order =>
                order.UpdatedAt >= utcToday
                && (order.OrderStatus == OrderStatuses.Collected || order.OrderStatus == OrderStatuses.Cancelled))
            .GroupBy(order => order.OrderStatus)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(entry => entry.Status, entry => entry.Count, cancellationToken);

        var pending = statusCounts.GetValueOrDefault(OrderStatuses.Pending);
        var accepted = statusCounts.GetValueOrDefault(OrderStatuses.Accepted);
        var preparing = statusCounts.GetValueOrDefault(OrderStatuses.Preparing);
        var ready = statusCounts.GetValueOrDefault(OrderStatuses.Ready);
        var total = statusCounts.Values.Sum();

        decimal? todayRevenue = null;
        decimal? paidRevenueTotal = null;
        if (includeRevenue)
        {
            todayRevenue = await dbContext.Orders
                .AsNoTracking()
                .Where(order => order.CreatedAt >= utcToday && order.OrderStatus != OrderStatuses.Cancelled)
                .SumAsync(order => (decimal?)order.TotalAmount, cancellationToken) ?? 0m;

            paidRevenueTotal = await dbContext.Orders
                .AsNoTracking()
                .Where(order => order.PaymentStatus == PaymentStatuses.Paid)
                .SumAsync(order => (decimal?)order.TotalAmount, cancellationToken) ?? 0m;
        }

        return new OrderOperationalSummaryResponse(
            pending,
            accepted,
            preparing,
            ready,
            todayCompletedCounts.GetValueOrDefault(OrderStatuses.Collected),
            todayCompletedCounts.GetValueOrDefault(OrderStatuses.Cancelled),
            pending + accepted + preparing + ready,
            total,
            todayRevenue,
            paidRevenueTotal);
    }

    public async Task<StaffOrderResponse> UpdateStatusAsync(
        Guid orderId,
        string actorRole,
        UpdateOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        var targetStatus = NormalizeTargetStatus(request.Status);
        var order = await dbContext.Orders
            .Include(candidate => candidate.Items)
            .Include(candidate => candidate.User)
            .SingleOrDefaultAsync(candidate => candidate.OrderId == orderId, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Order was not found.");

        ValidateStatusTransition(order.OrderStatus, targetStatus, actorRole);

        order.OrderStatus = targetStatus;
        order.UpdatedAt = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapStaff(order);
    }

    public async Task<StaffOrderResponse> UpdatePaymentStatusAsync(
        Guid orderId,
        string actorRole,
        UpdatePaymentStatusRequest request,
        CancellationToken cancellationToken)
    {
        var targetStatus = NormalizeTargetPaymentStatus(request.PaymentStatus);
        var order = await dbContext.Orders
            .Include(candidate => candidate.Items)
            .Include(candidate => candidate.User)
            .SingleOrDefaultAsync(candidate => candidate.OrderId == orderId, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Order was not found.");

        if (targetStatus == PaymentStatuses.Paid)
        {
            if (actorRole is not (AppRoles.CanteenStaff or AppRoles.Admin))
            {
                throw new ApiException(
                    StatusCodes.Status403Forbidden,
                    "You are not authorized to record counter payments.");
            }

            if (order.OrderStatus == OrderStatuses.Cancelled)
            {
                throw new ApiException(
                    StatusCodes.Status409Conflict,
                    "Cancelled orders cannot be marked as paid.");
            }

            if (order.PaymentStatus != PaymentStatuses.Pending)
            {
                throw new ApiException(
                    StatusCodes.Status409Conflict,
                    $"Payment status is already {order.PaymentStatus}.");
            }
        }
        else if (targetStatus == PaymentStatuses.Refunded)
        {
            if (actorRole != AppRoles.Admin)
            {
                throw new ApiException(
                    StatusCodes.Status403Forbidden,
                    "Only administrators can mark a payment as refunded.");
            }

            if (order.PaymentStatus != PaymentStatuses.Paid)
            {
                throw new ApiException(
                    StatusCodes.Status409Conflict,
                    "Only paid orders can be marked as refunded.");
            }
        }

        order.PaymentStatus = targetStatus;
        order.UpdatedAt = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapStaff(order);
    }

    private static void ValidateStatusTransition(string currentStatus, string targetStatus, string actorRole)
    {
        var isKitchenTransition =
            (currentStatus == OrderStatuses.Pending && targetStatus == OrderStatuses.Accepted)
            || (currentStatus == OrderStatuses.Accepted && targetStatus == OrderStatuses.Preparing)
            || (currentStatus == OrderStatuses.Preparing && targetStatus == OrderStatuses.Ready);

        var isCounterTransition =
            currentStatus == OrderStatuses.Ready && targetStatus == OrderStatuses.Collected;

        var isAdminCancel =
            currentStatus == OrderStatuses.Pending && targetStatus == OrderStatuses.Cancelled;

        if (!isKitchenTransition && !isCounterTransition && !isAdminCancel)
        {
            var nextAllowed = currentStatus switch
            {
                OrderStatuses.Pending => "Accepted or Cancelled",
                OrderStatuses.Accepted => "Preparing",
                OrderStatuses.Preparing => "Ready",
                OrderStatuses.Ready => "Collected",
                _ => "no further states"
            };
            throw new ApiException(
                StatusCodes.Status409Conflict,
                $"Cannot move order from {currentStatus} to {targetStatus}.",
                $"Orders in {currentStatus} status allow: {nextAllowed}.");
        }

        if (isKitchenTransition && actorRole is not (AppRoles.KitchenStaff or AppRoles.Admin))
        {
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "Only kitchen staff or administrators can update kitchen preparation status.");
        }

        if (isCounterTransition && actorRole is not (AppRoles.CanteenStaff or AppRoles.Admin))
        {
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "Only canteen staff or administrators can mark a ready order as collected.");
        }

        if (isAdminCancel && actorRole != AppRoles.Admin)
        {
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "Only administrators can cancel orders from the staff board.");
        }
    }

    private static string NormalizeStatusFilter(string value)
    {
        if (value.Equals(OrderStatuses.Pending, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Pending;
        if (value.Equals(OrderStatuses.Accepted, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Accepted;
        if (value.Equals(OrderStatuses.Preparing, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Preparing;
        if (value.Equals(OrderStatuses.Ready, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Ready;
        if (value.Equals(OrderStatuses.Collected, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Collected;
        if (value.Equals(OrderStatuses.Cancelled, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Cancelled;
        throw new ApiException(StatusCodes.Status400BadRequest, "Unsupported order status filter.");
    }

    private static string NormalizeTargetStatus(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.Equals(OrderStatuses.Accepted, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Accepted;
        if (trimmed.Equals(OrderStatuses.Preparing, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Preparing;
        if (trimmed.Equals(OrderStatuses.Ready, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Ready;
        if (trimmed.Equals(OrderStatuses.Collected, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Collected;
        if (trimmed.Equals(OrderStatuses.Cancelled, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Cancelled;
        throw new ApiException(
            StatusCodes.Status400BadRequest,
            "Target status must be Accepted, Preparing, Ready, Collected, or Cancelled.");
    }

    private static string NormalizeTargetPaymentStatus(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.Equals(PaymentStatuses.Paid, StringComparison.OrdinalIgnoreCase)) return PaymentStatuses.Paid;
        if (trimmed.Equals(PaymentStatuses.Refunded, StringComparison.OrdinalIgnoreCase)) return PaymentStatuses.Refunded;
        throw new ApiException(
            StatusCodes.Status400BadRequest,
            "Target payment status must be Paid or Refunded.");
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
        MapItems(order.Items));

    private static StaffOrderResponse MapStaff(Order order) => new(
        order.OrderId,
        order.OrderNumber,
        order.UserId,
        order.User.FullName,
        order.User.Email,
        order.User.PhoneNumber,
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
        MapItems(order.Items));

    private static IReadOnlyList<OrderItemResponse> MapItems(ICollection<OrderItem> items) =>
        items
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
            .ToList();
}
