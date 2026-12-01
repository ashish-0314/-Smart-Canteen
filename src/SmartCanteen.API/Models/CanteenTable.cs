namespace SmartCanteen.API.Models;

public sealed class CanteenTable
{
    public int TableId { get; set; }
    public required string TableNumber { get; set; }
    public required byte[] QrTokenHash { get; set; }
    public int Capacity { get; set; } = 4;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset QrRotatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
