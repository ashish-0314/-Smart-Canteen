using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Data;
using SmartCanteen.API.Hubs;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Models;

namespace SmartCanteen.API.Services;

public sealed class OrderRealtimeNotifier(
    IHubContext<OrderHub> hubContext,
    ApplicationDbContext dbContext,
    ILogger<OrderRealtimeNotifier> logger) : IOrderRealtimeNotifier
{
    public async Task NotifyOrderCreatedAsync(Order order, CancellationToken cancellationToken)
    {
        var payload = BuildPayload(order);
        await SafeDispatchAsync(async () =>
        {
            await hubContext.Clients
                .Groups(OrderHub.RoleKitchenGroup, OrderHub.RoleAdminGroup)
                .SendAsync("OrderCreated", payload, cancellationToken);

            await hubContext.Clients
                .Group(OrderHub.RoleAdminGroup)
                .SendAsync("DashboardStatsChanged", new { order.OrderId, order.OrderStatus }, cancellationToken);

            if (order.QueueEntry is not null)
            {
                await BroadcastQueueUpdatedAsync(order.OrderId, cancellationToken);
            }
        });
    }

    public async Task NotifyOrderStatusChangedAsync(
        Order order,
        bool queueChanged,
        CancellationToken cancellationToken)
    {
        var payload = BuildPayload(order);
        await SafeDispatchAsync(async () =>
        {
            var groups = new List<string>
            {
                OrderHub.RoleKitchenGroup,
                OrderHub.RoleStaffGroup,
                OrderHub.RoleAdminGroup,
                OrderHub.OrderGroup(order.OrderId)
            };
            if (order.UserId.HasValue)
            {
                groups.Add(OrderHub.UserGroup(order.UserId.Value));
            }

            await hubContext.Clients
                .Groups(groups)
                .SendAsync("OrderStatusChanged", payload, cancellationToken);

            await hubContext.Clients
                .Group(OrderHub.RoleAdminGroup)
                .SendAsync("DashboardStatsChanged", new { order.OrderId, order.OrderStatus }, cancellationToken);

            if (queueChanged)
            {
                await BroadcastQueueUpdatedAsync(order.OrderId, cancellationToken);
            }
        });
    }

    public async Task NotifyPaymentStatusChangedAsync(Order order, CancellationToken cancellationToken)
    {
        var payload = BuildPayload(order);
        await SafeDispatchAsync(async () =>
        {
            var groups = new List<string>
            {
                OrderHub.RoleStaffGroup,
                OrderHub.RoleAdminGroup,
                OrderHub.OrderGroup(order.OrderId)
            };
            if (order.UserId.HasValue)
            {
                groups.Add(OrderHub.UserGroup(order.UserId.Value));
            }

            await hubContext.Clients
                .Groups(groups)
                .SendAsync("OrderStatusChanged", payload, cancellationToken);

            await hubContext.Clients
                .Group(OrderHub.RoleAdminGroup)
                .SendAsync("DashboardStatsChanged", new { order.OrderId, order.PaymentStatus }, cancellationToken);
        });
    }

    private async Task BroadcastQueueUpdatedAsync(Guid triggerOrderId, CancellationToken cancellationToken)
    {
        var affectedUserIds = await dbContext.QueueEntries
            .AsNoTracking()
            .Where(entry =>
                entry.Order.UserId != null
                && (entry.QueueStatus == QueueStatuses.Waiting
                    || entry.QueueStatus == QueueStatuses.InProgress
                    || entry.QueueStatus == QueueStatuses.Ready))
            .Select(entry => entry.Order.UserId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

        var groups = new List<string>
        {
            OrderHub.RoleKitchenGroup,
            OrderHub.RoleStaffGroup,
            OrderHub.RoleAdminGroup
        };
        groups.AddRange(affectedUserIds.Select(OrderHub.UserGroup));

        await hubContext.Clients
            .Groups(groups)
            .SendAsync("QueueUpdated", new { TriggerOrderId = triggerOrderId }, cancellationToken);
    }

    private static object BuildPayload(Order order) => new
    {
        order.OrderId,
        order.OrderNumber,
        order.OrderType,
        order.OrderStatus,
        order.PaymentStatus,
        order.TableNumber,
        QueueToken = order.QueueEntry?.QueueToken,
        QueueStatus = order.QueueEntry?.QueueStatus,
        order.UpdatedAt
    };

    private async Task SafeDispatchAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Failed to dispatch real-time SignalR order notification.");
        }
    }
}
