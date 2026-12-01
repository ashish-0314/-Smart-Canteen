namespace SmartCanteen.API.DTOs.Notifications;

public sealed record NotificationResponse(
    long NotificationId,
    Guid OrderId,
    string Message,
    bool IsRead,
    DateTimeOffset CreatedAt);

public sealed record NotificationListResponse(
    int UnreadCount,
    IReadOnlyList<NotificationResponse> Items);
