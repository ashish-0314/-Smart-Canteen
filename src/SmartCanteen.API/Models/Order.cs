namespace SmartCanteen.API.Models;

public sealed class Order
{
    public Guid OrderId { get; set; } = Guid.NewGuid();
    public required string OrderNumber { get; set; }
    public Guid? UserId { get; set; }
    public int? TableId { get; set; }
    public string? TableNumber { get; set; }
    public string? GuestName { get; set; }
    public byte[]? GuestAccessTokenHash { get; set; }
    public required string OrderType { get; set; }
    public decimal TotalAmount { get; set; }
    public required string OrderStatus { get; set; }
    public required string PaymentStatus { get; set; }
    public required string PaymentMethod { get; set; }
    public DateTimeOffset? PickupTime { get; set; }
    public DateTimeOffset EstimatedReadyAt { get; set; }
    public string? CustomerNote { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public User? User { get; set; }
    public CanteenTable? Table { get; set; }
    public QueueEntry? QueueEntry { get; set; }
    public ICollection<OrderItem> Items { get; set; } = [];
}
