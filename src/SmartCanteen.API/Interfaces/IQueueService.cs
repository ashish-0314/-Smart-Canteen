using SmartCanteen.API.DTOs.Queue;
using SmartCanteen.API.Models;

namespace SmartCanteen.API.Interfaces;

public interface IQueueService
{
    Task<QueueEntry> CreateEntryInTransactionAsync(Order order, CancellationToken cancellationToken);
    Task<IReadOnlyList<QueuePositionResponse>> GetMyQueuePositionsAsync(Guid userId, CancellationToken cancellationToken);
    Task<QueuePositionResponse> GetOrderQueuePositionAsync(Guid userId, Guid orderId, bool canReadAny, CancellationToken cancellationToken);
    Task<IReadOnlyList<QueuePositionResponse>> GetActiveQueueAsync(CancellationToken cancellationToken);
}
