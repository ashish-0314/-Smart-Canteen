using System.Data;
using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Data;
using SmartCanteen.API.DTOs.Orders;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Models;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Services;

public sealed class OrderService(
    ApplicationDbContext dbContext,
    ITableTokenService tableTokenService,
    IQueueService queueService,
    IOrderRealtimeNotifier realtimeNotifier,
    INotificationService notificationService,
    TimeProvider timeProvider) : IOrderService
{
    public async Task<OrderResponse> CreateAsync(
        Guid? userId,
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

        CanteenTable? resolvedTable = null;
        string? rawGuestAccessToken = null;
        byte[]? guestAccessTokenHash = null;
        string? guestName = null;

        if (orderType == OrderTypes.DineIn)
        {
            if (string.IsNullOrWhiteSpace(request.TableSessionToken))
            {
                throw new ApiException(
                    StatusCodes.Status400BadRequest,
                    "A valid table QR session is required for dine-in orders.",
                    "Scan the QR code placed on your table before ordering.");
            }

            var tableClaim = tableTokenService.ValidateTableSessionToken(request.TableSessionToken);
            resolvedTable = await dbContext.CanteenTables
                .AsNoTracking()
                .SingleOrDefaultAsync(table => table.TableId == tableClaim.TableId, cancellationToken);

            if (resolvedTable is null
                || !resolvedTable.IsActive
                || resolvedTable.QrRotatedAt.ToUnixTimeMilliseconds() != tableClaim.RotatedAtUnixMs)
            {
                throw new ApiException(
                    StatusCodes.Status401Unauthorized,
                    "Your table QR session is no longer active.",
                    "Scan the table QR code again to start a fresh dine-in session.");
            }

            if (userId is null)
            {
                rawGuestAccessToken = tableTokenService.GenerateOpaqueToken();
                guestAccessTokenHash = tableTokenService.HashToken(rawGuestAccessToken);
                guestName = NormalizeOptional(request.GuestName) ?? "Guest";
            }
        }
        else if (userId is null)
        {
            throw new ApiException(
                StatusCodes.Status401Unauthorized,
                "Please log in to place a takeaway or pre-order.");
        }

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

        var strategy = dbContext.Database.CreateExecutionStrategy();
        var order = await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

            var newOrder = new Order
            {
                OrderNumber = $"SC-{now:yyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                UserId = userId,
                TableId = resolvedTable?.TableId,
                TableNumber = resolvedTable?.TableNumber,
                GuestName = guestName,
                GuestAccessTokenHash = guestAccessTokenHash,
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
                Items = orderItems.Select(item => new OrderItem
                {
                    FoodItemId = item.FoodItemId,
                    FoodItemName = item.FoodItemName,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    Subtotal = item.Subtotal,
                    PreparationTimeMinutes = item.PreparationTimeMinutes,
                    Customization = item.Customization
                }).ToList()
            };

            dbContext.Orders.Add(newOrder);
            if (orderType != OrderTypes.DineIn)
            {
                newOrder.QueueEntry = await queueService.CreateEntryInTransactionAsync(newOrder, cancellationToken);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return newOrder;
        });

        if (order.UserId.HasValue)
        {
            var tokenPart = order.QueueEntry is not null ? $" Queue token: {order.QueueEntry.QueueToken}." : string.Empty;
            var tablePart = order.TableNumber is not null ? $" (Table {order.TableNumber})" : string.Empty;
            await notificationService.CreateForOrderAsync(
                order.UserId,
                order.OrderId,
                $"Order {order.OrderNumber}{tablePart} placed and sent to the kitchen.{tokenPart}",
                cancellationToken);
        }

        await realtimeNotifier.NotifyOrderCreatedAsync(order, cancellationToken);
        return Map(order, rawGuestAccessToken);
    }

    public async Task<IReadOnlyList<OrderResponse>> GetMineAsync(Guid userId, CancellationToken cancellationToken) =>
        (await dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Include(order => order.QueueEntry)
            .Where(order => order.UserId == userId)
            .OrderByDescending(order => order.CreatedAt)
            .Take(100)
            .ToListAsync(cancellationToken))
        .Select(order => Map(order, null))
        .ToList();

    public async Task<OrderResponse> GetAsync(
        Guid? userId,
        string? guestAccessToken,
        Guid orderId,
        bool canReadAny,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders
            .AsNoTracking()
            .Include(candidate => candidate.Items)
            .Include(candidate => candidate.QueueEntry)
            .SingleOrDefaultAsync(candidate => candidate.OrderId == orderId, cancellationToken);

        if (order is null || !HasOrderAccess(order, userId, guestAccessToken, canReadAny))
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Order was not found.");
        }

        return Map(order, null);
    }

    public async Task<OrderResponse> CancelAsync(
        Guid? userId,
        string? guestAccessToken,
        Guid orderId,
        bool canManageAny,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders
            .Include(candidate => candidate.Items)
            .Include(candidate => candidate.QueueEntry)
            .SingleOrDefaultAsync(candidate => candidate.OrderId == orderId, cancellationToken);

        if (order is null || !HasOrderAccess(order, userId, guestAccessToken, canManageAny))
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Order was not found.");
        }

        if (order.OrderStatus != OrderStatuses.Pending)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                "This order can no longer be cancelled.",
                "Only pending orders may be cancelled.");
        }

        var now = timeProvider.GetUtcNow();
        order.OrderStatus = OrderStatuses.Cancelled;
        order.UpdatedAt = now;
        var queueChanged = false;
        if (order.QueueEntry is not null)
        {
            order.QueueEntry.QueueStatus = QueueStatuses.Cancelled;
            order.QueueEntry.UpdatedAt = now;
            queueChanged = true;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await notificationService.CreateForOrderAsync(
            order.UserId,
            order.OrderId,
            $"Order {order.OrderNumber} has been cancelled.",
            cancellationToken);
        await realtimeNotifier.NotifyOrderStatusChangedAsync(order, queueChanged, cancellationToken);
        return Map(order, null);
    }

    public async Task<IReadOnlyList<StaffOrderResponse>> GetOperationalOrdersAsync(
        OrderQueryFilter filter,
        CancellationToken cancellationToken)
    {
        IQueryable<Order> query = dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Include(order => order.User)
            .Include(order => order.QueueEntry);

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
            else if (rawStatus.Equals("completed", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(order =>
                    order.OrderStatus == OrderStatuses.Collected
                    || order.OrderStatus == OrderStatuses.Served);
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
                || (order.TableNumber != null && order.TableNumber.Contains(term))
                || (order.QueueEntry != null && order.QueueEntry.QueueToken.Contains(term))
                || (order.GuestName != null && order.GuestName.Contains(term))
                || (order.User != null && (order.User.FullName.Contains(term) || order.User.Email.Contains(term))));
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
                && (order.OrderStatus == OrderStatuses.Collected
                    || order.OrderStatus == OrderStatuses.Served
                    || order.OrderStatus == OrderStatuses.Cancelled))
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
            todayCompletedCounts.GetValueOrDefault(OrderStatuses.Served),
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
            .Include(candidate => candidate.QueueEntry)
            .SingleOrDefaultAsync(candidate => candidate.OrderId == orderId, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Order was not found.");

        ValidateStatusTransition(order.OrderType, order.OrderStatus, targetStatus, actorRole);

        var now = timeProvider.GetUtcNow();
        order.OrderStatus = targetStatus;
        order.UpdatedAt = now;

        var queueChanged = false;
        if (order.QueueEntry is not null)
        {
            var nextQueueStatus = targetStatus switch
            {
                OrderStatuses.Preparing => QueueStatuses.InProgress,
                OrderStatuses.Ready => QueueStatuses.Ready,
                OrderStatuses.Collected => QueueStatuses.Completed,
                OrderStatuses.Cancelled => QueueStatuses.Cancelled,
                _ => order.QueueEntry.QueueStatus
            };
            if (nextQueueStatus != order.QueueEntry.QueueStatus)
            {
                order.QueueEntry.QueueStatus = nextQueueStatus;
                order.QueueEntry.UpdatedAt = now;
                queueChanged = true;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await notificationService.CreateForOrderAsync(
            order.UserId,
            order.OrderId,
            BuildStatusNotificationMessage(order),
            cancellationToken);
        await realtimeNotifier.NotifyOrderStatusChangedAsync(order, queueChanged, cancellationToken);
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
            .Include(candidate => candidate.QueueEntry)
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
        await realtimeNotifier.NotifyPaymentStatusChangedAsync(order, cancellationToken);
        return MapStaff(order);
    }

    private bool HasOrderAccess(Order order, Guid? userId, string? guestAccessToken, bool canManageAny)
    {
        if (canManageAny) return true;
        if (userId.HasValue && order.UserId == userId.Value) return true;
        if (!string.IsNullOrWhiteSpace(guestAccessToken)
            && order.GuestAccessTokenHash is not null
            && tableTokenService.VerifyTokenHash(guestAccessToken, order.GuestAccessTokenHash))
        {
            return true;
        }

        return false;
    }

    private static void ValidateStatusTransition(
        string orderType,
        string currentStatus,
        string targetStatus,
        string actorRole)
    {
        var isKitchenTransition =
            (currentStatus == OrderStatuses.Pending && targetStatus == OrderStatuses.Accepted)
            || (currentStatus == OrderStatuses.Accepted && targetStatus == OrderStatuses.Preparing)
            || (currentStatus == OrderStatuses.Preparing && targetStatus == OrderStatuses.Ready);

        var isCounterTransition =
            currentStatus == OrderStatuses.Ready
            && ((orderType == OrderTypes.DineIn && targetStatus == OrderStatuses.Served)
                || (orderType != OrderTypes.DineIn && targetStatus == OrderStatuses.Collected));

        var isAdminCancel =
            currentStatus == OrderStatuses.Pending && targetStatus == OrderStatuses.Cancelled;

        if (!isKitchenTransition && !isCounterTransition && !isAdminCancel)
        {
            var nextAllowed = currentStatus switch
            {
                OrderStatuses.Pending => "Accepted or Cancelled",
                OrderStatuses.Accepted => "Preparing",
                OrderStatuses.Preparing => "Ready",
                OrderStatuses.Ready => orderType == OrderTypes.DineIn ? "Served (DineIn)" : "Collected",
                _ => "no further states"
            };
            throw new ApiException(
                StatusCodes.Status409Conflict,
                $"Cannot move {orderType} order from {currentStatus} to {targetStatus}.",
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
                "Only canteen staff or administrators can mark a ready order as served or collected.");
        }

        if (isAdminCancel && actorRole != AppRoles.Admin)
        {
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "Only administrators can cancel orders from the staff board.");
        }
    }

    private static string NormalizeOrderType(string value)
    {
        if (value.Equals(OrderTypes.Takeaway, StringComparison.OrdinalIgnoreCase)) return OrderTypes.Takeaway;
        if (value.Equals(OrderTypes.PreOrder, StringComparison.OrdinalIgnoreCase)) return OrderTypes.PreOrder;
        if (value.Equals(OrderTypes.DineIn, StringComparison.OrdinalIgnoreCase)) return OrderTypes.DineIn;
        throw new ApiException(StatusCodes.Status400BadRequest, "Order type must be Takeaway, PreOrder, or DineIn.");
    }

    private static string NormalizeStatusFilter(string value)
    {
        if (value.Equals(OrderStatuses.Pending, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Pending;
        if (value.Equals(OrderStatuses.Accepted, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Accepted;
        if (value.Equals(OrderStatuses.Preparing, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Preparing;
        if (value.Equals(OrderStatuses.Ready, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Ready;
        if (value.Equals(OrderStatuses.Served, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Served;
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
        if (trimmed.Equals(OrderStatuses.Served, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Served;
        if (trimmed.Equals(OrderStatuses.Collected, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Collected;
        if (trimmed.Equals(OrderStatuses.Cancelled, StringComparison.OrdinalIgnoreCase)) return OrderStatuses.Cancelled;
        throw new ApiException(
            StatusCodes.Status400BadRequest,
            "Target status must be Accepted, Preparing, Ready, Served, Collected, or Cancelled.");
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

    private static DateTimeOffset? ValidatePickupTime(
        string orderType,
        DateTimeOffset? pickupTime,
        DateTimeOffset now)
    {
        if (orderType != OrderTypes.PreOrder)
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

    private static string BuildStatusNotificationMessage(Order order) => order.OrderStatus switch
    {
        OrderStatuses.Accepted => $"Order {order.OrderNumber} has been accepted by the kitchen.",
        OrderStatuses.Preparing => $"Order {order.OrderNumber} is now being prepared.",
        OrderStatuses.Ready => order.OrderType == OrderTypes.DineIn
            ? $"Order {order.OrderNumber} is ready and will be served to Table {order.TableNumber} shortly."
            : $"Order {order.OrderNumber} is ready for pickup!{(order.QueueEntry is not null ? $" Token: {order.QueueEntry.QueueToken}." : string.Empty)}",
        OrderStatuses.Served => $"Order {order.OrderNumber} has been served to Table {order.TableNumber}. Enjoy your meal!",
        OrderStatuses.Collected => $"Order {order.OrderNumber} has been collected. Enjoy your meal!",
        OrderStatuses.Cancelled => $"Order {order.OrderNumber} has been cancelled.",
        _ => $"Order {order.OrderNumber} status updated to {order.OrderStatus}."
    };

    private static OrderResponse Map(Order order, string? guestAccessToken) => new(
        order.OrderId,
        order.OrderNumber,
        order.UserId,
        order.TableId,
        order.TableNumber,
        order.GuestName,
        guestAccessToken,
        order.QueueEntry?.QueueToken,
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
        order.TableId,
        order.TableNumber,
        order.QueueEntry?.QueueToken,
        order.UserId is null,
        order.User?.FullName ?? order.GuestName ?? "Guest",
        order.User?.Email ?? (order.TableNumber is not null ? $"Table {order.TableNumber} guest" : "Guest"),
        order.User?.PhoneNumber,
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
