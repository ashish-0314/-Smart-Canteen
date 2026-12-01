namespace SmartCanteen.API.Models;

public static class QueueStatuses
{
    public const string Waiting = "Waiting";
    public const string InProgress = "InProgress";
    public const string Ready = "Ready";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
}

public sealed class QueueSequence
{
    public int Id { get; set; } = 1;
    public long NextValue { get; set; } = 1;
}

public sealed class QueueEntry
{
    public int QueueEntryId { get; set; }
    public Guid OrderId { get; set; }
    public required string QueueToken { get; set; }
    public long SequenceNumber { get; set; }
    public required string QueueStatus { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Order Order { get; set; } = null!;
}
