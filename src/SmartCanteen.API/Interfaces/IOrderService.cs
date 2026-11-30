using SmartCanteen.API.DTOs.Orders;

namespace SmartCanteen.API.Interfaces;

public interface IOrderService
{
    Task<OrderResponse> CreateAsync(Guid userId, CreateOrderRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<OrderResponse>> GetMineAsync(Guid userId, CancellationToken cancellationToken);
    Task<OrderResponse> GetAsync(Guid userId, Guid orderId, bool canReadAny, CancellationToken cancellationToken);
    Task<OrderResponse> CancelAsync(Guid userId, Guid orderId, bool canManageAny, CancellationToken cancellationToken);
}
