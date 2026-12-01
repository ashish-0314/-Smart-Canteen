using SmartCanteen.API.DTOs.Orders;

namespace SmartCanteen.API.Interfaces;

public interface IOrderService
{
    Task<OrderResponse> CreateAsync(Guid? userId, CreateOrderRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<OrderResponse>> GetMineAsync(Guid userId, CancellationToken cancellationToken);
    Task<OrderResponse> GetAsync(Guid? userId, string? guestAccessToken, Guid orderId, bool canReadAny, CancellationToken cancellationToken);
    Task<OrderResponse> CancelAsync(Guid? userId, string? guestAccessToken, Guid orderId, bool canManageAny, CancellationToken cancellationToken);
    Task<IReadOnlyList<StaffOrderResponse>> GetOperationalOrdersAsync(OrderQueryFilter filter, CancellationToken cancellationToken);
    Task<OrderOperationalSummaryResponse> GetOperationalSummaryAsync(bool includeRevenue, CancellationToken cancellationToken);
    Task<StaffOrderResponse> UpdateStatusAsync(Guid orderId, string actorRole, UpdateOrderStatusRequest request, CancellationToken cancellationToken);
    Task<StaffOrderResponse> UpdatePaymentStatusAsync(Guid orderId, string actorRole, UpdatePaymentStatusRequest request, CancellationToken cancellationToken);
}
