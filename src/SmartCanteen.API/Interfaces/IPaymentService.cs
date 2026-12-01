using SmartCanteen.API.DTOs.Payments;

namespace SmartCanteen.API.Interfaces;

public interface IPaymentService
{
    Task<PaymentIntentResponse> CreatePaymentIntentAsync(
        Guid? userId,
        string? guestAccessToken,
        CreatePaymentRequest request,
        bool isAdmin,
        CancellationToken cancellationToken);

    Task<PaymentResponse> VerifyPaymentAsync(
        Guid? userId,
        string? guestAccessToken,
        VerifyPaymentRequest request,
        bool isAdmin,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PaymentResponse>> GetOrderPaymentsAsync(
        Guid? userId,
        string? guestAccessToken,
        Guid orderId,
        bool canReadAny,
        CancellationToken cancellationToken);
}
