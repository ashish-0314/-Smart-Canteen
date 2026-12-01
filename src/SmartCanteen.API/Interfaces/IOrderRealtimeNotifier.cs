using SmartCanteen.API.Models;

namespace SmartCanteen.API.Interfaces;

public interface IOrderRealtimeNotifier
{
    Task NotifyOrderCreatedAsync(Order order, CancellationToken cancellationToken);
    Task NotifyOrderStatusChangedAsync(Order order, bool queueChanged, CancellationToken cancellationToken);
    Task NotifyPaymentStatusChangedAsync(Order order, CancellationToken cancellationToken);
}
