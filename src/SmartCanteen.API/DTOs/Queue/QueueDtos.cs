namespace SmartCanteen.API.DTOs.Queue;

public sealed record QueuePositionResponse(
    Guid OrderId,
    string OrderNumber,
    string OrderType,
    string OrderStatus,
    string QueueToken,
    long SequenceNumber,
    string QueueStatus,
    int? Position,
    int? OrdersAhead,
    int? EstimatedWaitMinutes,
    DateTimeOffset EstimatedReadyAt,
    DateTimeOffset CreatedAt,
    string? CustomerName);
