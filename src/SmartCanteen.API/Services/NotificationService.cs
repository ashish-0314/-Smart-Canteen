using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Data;
using SmartCanteen.API.DTOs.Notifications;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Hubs;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Models;

namespace SmartCanteen.API.Services;

public sealed class NotificationService(
    ApplicationDbContext dbContext,
    IHubContext<OrderHub> hubContext,
    TimeProvider timeProvider,
    ILogger<NotificationService> logger) : INotificationService
{
    public async Task CreateForOrderAsync(
        Guid? userId,
        Guid orderId,
        string message,
        CancellationToken cancellationToken)
    {
        if (!userId.HasValue || string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        var notification = new Notification
        {
            UserId = userId.Value,
            OrderId = orderId,
            Message = message.Trim(),
            IsRead = false,
            CreatedAt = timeProvider.GetUtcNow()
        };

        dbContext.Notifications.Add(notification);
        await dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            await hubContext.Clients
                .Group(OrderHub.UserGroup(userId.Value))
                .SendAsync("NotificationReceived", Map(notification), cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Failed to push SignalR notification for order {OrderId}.", orderId);
        }
    }

    public async Task<NotificationListResponse> GetMineAsync(Guid userId, CancellationToken cancellationToken)
    {
        var unreadCount = await dbContext.Notifications
            .AsNoTracking()
            .CountAsync(notification => notification.UserId == userId && !notification.IsRead, cancellationToken);

        var items = (await dbContext.Notifications
            .AsNoTracking()
            .Where(notification => notification.UserId == userId)
            .OrderByDescending(notification => notification.CreatedAt)
            .Take(50)
            .ToListAsync(cancellationToken))
            .Select(Map)
            .ToList();

        return new NotificationListResponse(unreadCount, items);
    }

    public async Task MarkReadAsync(Guid userId, long notificationId, CancellationToken cancellationToken)
    {
        var notification = await dbContext.Notifications.SingleOrDefaultAsync(
            candidate => candidate.NotificationId == notificationId && candidate.UserId == userId,
            cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Notification was not found.");

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task MarkAllReadAsync(Guid userId, CancellationToken cancellationToken)
    {
        await dbContext.Notifications
            .Where(notification => notification.UserId == userId && !notification.IsRead)
            .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.IsRead, true), cancellationToken);
    }

    private static NotificationResponse Map(Notification notification) => new(
        notification.NotificationId,
        notification.OrderId,
        notification.Message,
        notification.IsRead,
        notification.CreatedAt);
}
