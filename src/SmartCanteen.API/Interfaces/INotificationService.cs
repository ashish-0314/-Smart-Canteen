using SmartCanteen.API.DTOs.Notifications;

namespace SmartCanteen.API.Interfaces;

public interface INotificationService
{
    Task CreateForOrderAsync(Guid? userId, Guid orderId, string message, CancellationToken cancellationToken);
    Task<NotificationListResponse> GetMineAsync(Guid userId, CancellationToken cancellationToken);
    Task MarkReadAsync(Guid userId, long notificationId, CancellationToken cancellationToken);
    Task MarkAllReadAsync(Guid userId, CancellationToken cancellationToken);
}
