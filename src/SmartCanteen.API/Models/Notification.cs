namespace SmartCanteen.API.Models;

public sealed class Notification
{
    public long NotificationId { get; set; }
    public Guid? UserId { get; set; }
    public Guid OrderId { get; set; }
    public required string Message { get; set; }
    public bool IsRead { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public User? User { get; set; }
    public Order Order { get; set; } = null!;
}
